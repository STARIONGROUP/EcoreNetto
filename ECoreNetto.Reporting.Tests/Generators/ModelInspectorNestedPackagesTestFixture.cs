// ------------------------------------------------------------------------------------------------
// <copyright file="ModelInspectorNestedPackagesTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tools.Tests.Generators
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.ExceptionServices;
    using System.Threading;

    using ECoreNetto.Reporting.Generators;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="ModelInspector"/> class with nested packages.
    /// </summary>
    [TestFixture]
    public class ModelInspectorNestedPackagesTestFixture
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
        public void Verify_that_nested_packages_are_analyzed_depth_first_when_recursive()
        {
            var package = this.CreateResource(
                "<eSubpackages name=\"a\"><eClassifiers xsi:type=\"ecore:EClass\" name=\"A\"/>" +
                "<eSubpackages name=\"a1\"><eClassifiers xsi:type=\"ecore:EClass\" name=\"A1\"/></eSubpackages></eSubpackages>" +
                "<eSubpackages name=\"b\"><eClassifiers xsi:type=\"ecore:EClass\" name=\"B\"/></eSubpackages>").Load(null);

            var recursiveLines = new ModelInspector().AnalyzeDocumentation(package, true).Split(Environment.NewLine);
            var nonRecursiveReport = new ModelInspector().AnalyzeDocumentation(package, false);

            Assert.Multiple(() =>
            {
                Assert.That(recursiveLines.Where(x => x.Contains('.') && !x.Contains(':')), Is.EqualTo(new[] { "a.A", "a1.A1", "b.B" }));
                Assert.That(recursiveLines.Count(x => x == "Package.Class:Feature"), Is.EqualTo(4));
                Assert.That(nonRecursiveReport, Does.Not.Contain("a.A"));
            });
        }

        [Test]
        public void Verify_that_only_the_package_itself_is_inspected_when_not_recursive()
        {
            const string Attribute =
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"{0}\" upperBound=\"{1}\" " +
                "eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>";

            var package = this.CreateResource(
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"R\">{string.Format(Attribute, "x", 7)}</eClassifiers>" +
                $"<eSubpackages name=\"a\"><eClassifiers xsi:type=\"ecore:EClass\" name=\"A\">{string.Format(Attribute, "y", 8)}</eClassifiers></eSubpackages>").Load(null);

            var inspection = new ModelInspector().Inspect(package, false);
            var documentationLines = new ModelInspector().AnalyzeDocumentation(package, false).Split(Environment.NewLine);

            Assert.Multiple(() =>
            {
                Assert.That(inspection, Does.Contain("R -- VAL EString:0:7"));
                Assert.That(inspection, Does.Not.Contain("EString:0:8"));
                Assert.That(documentationLines, Does.Contain("root.R").And.Contain("root.R:x").And.Not.Contain("a.A"));
                Assert.That(documentationLines.Count(x => x == "Package.Class:Feature"), Is.EqualTo(1));
            });
        }

        [Test]
        public void Verify_that_many_levels_of_packages_are_inspected_on_a_thread_with_a_small_stack()
        {
            const int levels = 5000;

            var attribute =
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"x\" upperBound=\"7\" " +
                "eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>";

            // the class is in the innermost package
            var resource = this.CreateResource(
                string.Concat(Enumerable.Repeat("<eSubpackages name=\"s\">", levels)) +
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"Innermost\">{attribute}</eClassifiers>" +
                string.Concat(Enumerable.Repeat("</eSubpackages>", levels)));

            var package = RunOnThread(64 * 1024, () => resource.Load(null));

            Assert.Multiple(() =>
            {
                Assert.That(RunOnThread(256, () => new ModelInspector().Inspect(package, true)), Does.Contain("Innermost -- VAL EString:0:7"));
                Assert.That(new ModelInspector().Inspect(package, false), Does.Not.Contain("Innermost"));
                Assert.That(RunOnThread(256, () => new ModelInspector().AnalyzeDocumentation(package, true)), Does.Contain("s.Innermost:x"));
            });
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
