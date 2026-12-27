// ------------------------------------------------------------------------------------------------
// <copyright file="QueryPackagesTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions.Tests
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.ExceptionServices;
    using System.Threading;

    using ECoreNetto.Extensions;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for <see cref="PackageExtensions.QueryPackages"/> with nested packages.
    /// </summary>
    [TestFixture]
    public class QueryPackagesTestFixture
    {
        private string path = null!;

        [SetUp]
        public void SetUp()
        {
            this.path = Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}.ecore");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(this.path);
        }

        [Test]
        public void Verify_that_packages_are_returned_depth_first_in_the_order_of_the_sub_packages()
        {
            var package = this.CreateResource(
                "<eSubpackages name=\"a\"><eSubpackages name=\"a1\"/><eSubpackages name=\"a2\"/></eSubpackages>" +
                "<eSubpackages name=\"b\"><eSubpackages name=\"b1\"/></eSubpackages>").Load(null);

            Assert.That(package.QueryPackages().Select(x => x.Name), Is.EqualTo(new[] { "root", "a", "a1", "a2", "b", "b1" }));
        }

        [Test]
        public void Verify_that_many_levels_of_packages_are_returned_on_a_thread_with_a_small_stack()
        {
            var resource = this.CreateResource(Nest("<eSubpackages name=\"s\"", 5000));
            var package = RunOnThread(64 * 1024, () => resource.Load(null));

            Assert.That(RunOnThread(256, () => package.QueryPackages().Count), Is.EqualTo(5001));
        }

        /// <summary>
        /// Creates the markup of elements that are nested in each other.
        /// </summary>
        /// <param name="openingTag">
        /// The opening tag of each element.
        /// </param>
        /// <param name="levels">
        /// The number of levels.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string Nest(string openingTag, int levels)
        {
            var elementName = openingTag.Substring(1).Split(' ')[0];

            return
                string.Concat(Enumerable.Repeat($"{openingTag}>", levels)) +
                string.Concat(Enumerable.Repeat($"</{elementName}>", levels));
        }

        /// <summary>
        /// Creates a resource for a file with the supplied content in the root package.
        /// </summary>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>, that is not loaded yet.
        /// </returns>
        private Resource CreateResource(string content)
        {
            File.WriteAllText(
                this.path,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                "xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"root\" nsURI=\"http://root\" nsPrefix=\"root\">\r\n" +
                content +
                "</ecore:EPackage>");

            return new ResourceSet().CreateResource(new Uri(this.path));
        }

        /// <summary>
        /// Runs a function on a new thread with the supplied stack size.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the result.
        /// </typeparam>
        /// <param name="stackSizeInKilobytes">
        /// The stack size.
        /// </param>
        /// <param name="function">
        /// The function to run.
        /// </param>
        /// <returns>
        /// The result of the function. An exception that it throws is thrown to the caller.
        /// </returns>
        private static T RunOnThread<T>(int stackSizeInKilobytes, Func<T> function)
        {
            T result = default!;
            ExceptionDispatchInfo? exception = null;

            var thread = new Thread(
                () =>
                {
                    try
                    {
                        result = function();
                    }
                    catch (Exception caughtException)
                    {
                        exception = ExceptionDispatchInfo.Capture(caughtException);
                    }
                },
                stackSizeInKilobytes * 1024);

            thread.Start();
            thread.Join();

            exception?.Throw();

            return result;
        }
    }
}
