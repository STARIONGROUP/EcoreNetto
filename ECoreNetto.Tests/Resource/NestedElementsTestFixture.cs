// ------------------------------------------------------------------------------------------------
// <copyright file="NestedElementsTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.Resource
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.ExceptionServices;
    using System.Threading;

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify how elements that are nested in each other are loaded.
    /// </summary>
    [TestFixture]
    public class NestedElementsTestFixture
    {
        private const int SmallStackInKilobytes = 512;

        private const int LargeStackInKilobytes = 64 * 1024;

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
        [TestCase("<eSubpackages name=\"s\"")]
        [TestCase("<eAnnotations source=\"s\"")]
        [TestCase("<contents xsi:type=\"ecore:EAnnotation\"")]
        [TestCase("<contents xsi:type=\"ecore:EPackage\" name=\"s\"")]
        [TestCase("<eTypeArguments")]
        public void Verify_that_too_many_levels_throw_an_exception_and_record_an_error(string openingTag)
        {
            var resource = this.CreateResource(CreateContent(openingTag, 5000));

            // the stack trace of the original exception has thousands of identical frames, so it is not passed on
            Assert.That(
                () => RunOnThread(SmallStackInKilobytes, () => resource.Load(null)),
                Throws.InvalidOperationException
                    .With.Message.Contains("nested too deeply")
                    .And.Message.Contains(Path.GetFileName(this.path))
                    .And.InnerException.Null);

            var error = resource.Errors.Single();

            Assert.Multiple(() =>
            {
                Assert.That(error.Message, Does.Contain("nested too deeply"));
                Assert.That(error.Location, Is.EqualTo(resource.URI.AbsoluteUri));
            });
        }

        [Test]
        [TestCase("<eSubpackages name=\"s\"")]
        [TestCase("<eAnnotations source=\"s\"")]
        [TestCase("<contents xsi:type=\"ecore:EAnnotation\"")]
        [TestCase("<contents xsi:type=\"ecore:EPackage\" name=\"s\"")]
        [TestCase("<eTypeArguments")]
        public void Verify_that_the_number_of_levels_is_only_limited_by_the_stack(string openingTag)
        {
            var resource = this.CreateResource(CreateContent(openingTag, 5000));

            Assert.Multiple(() =>
            {
                Assert.That(() => RunOnThread(LargeStackInKilobytes, () => resource.Load(null)), Throws.Nothing);
                Assert.That(resource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_the_properties_of_too_many_levels_of_annotations_can_not_be_set()
        {
            var resource = this.CreateResource(CreateContent("<eAnnotations source=\"s\"", 20000));
            var package = RunOnThread(LargeStackInKilobytes, () => resource.Load(null));

            Assert.That(() => RunOnThread(SmallStackInKilobytes, () => SetProperties(package)), Throws.TypeOf<InsufficientExecutionStackException>());
        }

        [Test]
        public void Verify_that_the_properties_of_too_many_levels_of_type_arguments_can_not_be_set()
        {
            var resource = this.CreateResource(CreateContent("<eTypeArguments", 20000));
            var package = RunOnThread(LargeStackInKilobytes, () => resource.Load(null));
            var genericSuperType = package.EClassifiers.OfType<EClass>().Single(x => x.Name == "A").EGenericSuperTypes.Single();

            Assert.That(() => RunOnThread(SmallStackInKilobytes, () => SetProperties(genericSuperType)), Throws.TypeOf<InsufficientExecutionStackException>());
        }

        /// <summary>
        /// Sets the properties of an <see cref="EObject"/>.
        /// </summary>
        /// <param name="eObject">
        /// The subject <see cref="EObject"/>.
        /// </param>
        /// <returns>
        /// The <paramref name="eObject"/>.
        /// </returns>
        private static EObject SetProperties(EObject eObject)
        {
            eObject.SetProperties();

            return eObject;
        }

        /// <summary>
        /// Creates the content of a package with nested elements. Type arguments are placed in the generic super type of a class.
        /// </summary>
        /// <param name="openingTag">
        /// The opening tag of each nested element.
        /// </param>
        /// <param name="levels">
        /// The number of levels.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string CreateContent(string openingTag, int levels)
        {
            // only an annotation can have contents, so each level has two elements
            var nestedElements = openingTag.StartsWith("<contents", StringComparison.Ordinal)
                ? NestContents(openingTag, levels)
                : Nest(openingTag, levels);

            return openingTag == "<eTypeArguments"
                ? "<eClassifiers xsi:type=\"ecore:EClass\" name=\"B\"/>" +
                  "<eClassifiers xsi:type=\"ecore:EClass\" name=\"A\">" +
                  $"<eGenericSuperTypes eClassifier=\"#//B\">{nestedElements}</eGenericSuperTypes></eClassifiers>"
                : nestedElements;
        }

        /// <summary>
        /// Creates the markup of annotations with contents that are nested in each other.
        /// </summary>
        /// <param name="openingTag">
        /// The opening tag of the contents.
        /// </param>
        /// <param name="levels">
        /// The number of levels.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string NestContents(string openingTag, int levels)
        {
            return
                string.Concat(Enumerable.Repeat($"<eAnnotations source=\"s\">{openingTag}>", levels)) +
                string.Concat(Enumerable.Repeat("</contents></eAnnotations>", levels));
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
