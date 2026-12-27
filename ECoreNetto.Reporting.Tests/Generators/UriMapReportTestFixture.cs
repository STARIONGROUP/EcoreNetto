// ------------------------------------------------------------------------------------------------
// <copyright file="UriMapReportTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Reporting.Tests.Generators
{
    using System;
    using System.IO;

    using ECoreNetto.Reporting.Generators;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify that the report generators use their <see cref="IReportGenerator.UriMap"/>.
    /// </summary>
    [TestFixture]
    public class UriMapReportTestFixture
    {
        private DirectoryInfo directory = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [TestCase(typeof(HtmlReportGenerator), "report.html")]
        [TestCase(typeof(MarkdownReportGenerator), "report.md")]
        [TestCase(typeof(XlReportGenerator), "report.xlsx")]
        [TestCase(typeof(ModelInspector), "report.txt")]
        public void Verify_that_all_reports_can_be_generated_of_a_model_with_a_mapped_address(Type generatorType, string outputName)
        {
            this.WriteFile("base/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/>");
            var input = new FileInfo(this.WriteFile("main/main.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"platform:/plugin/org.a/base.ecore#//Base\"/>"));
            var output = new FileInfo(Path.Combine(this.directory.FullName, outputName));

            var generator = (IReportGenerator)Activator.CreateInstance(generatorType, new object?[] { null })!;

            Assert.That(() => generator.GenerateReport(input, output), Throws.InvalidOperationException);

            generator.UriMap.Add(new Uri("platform:/plugin/org.a/"), this.Location("base"));

            foreach (var generate in new Action[]
                     {
                         () => generator.GenerateReport(input, output),
                         () => generator.GenerateCombinedReport(input, output),
                         () => generator.GenerateCombinedReport(input.Directory!, output),
                     })
            {
                output.Delete();
                generate();
                output.Refresh();

                Assert.That(output.Exists, Is.True);
            }
        }

        [Test]
        public void Verify_that_a_combined_report_contains_the_mapped_file()
        {
            this.WriteFile("base/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/>");
            var input = new FileInfo(this.WriteFile("main/main.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"platform:/plugin/org.a/base.ecore#//Base\"/>"));

            var generator = new HtmlReportGenerator();
            generator.UriMap.Add(new Uri("platform:/plugin/org.a/"), this.Location("base"));

            Assert.That(generator.GenerateCombinedReport(input), Does.Contain("id=\"base-ecore-Base\""));
        }

        /// <summary>
        /// Queries the <see cref="Uri"/> of a file or folder of the test.
        /// </summary>
        /// <param name="path">
        /// The path, relative to the folder of the test.
        /// </param>
        /// <returns>
        /// The <see cref="Uri"/>.
        /// </returns>
        private Uri Location(string path)
        {
            return new Uri(Path.Combine(this.directory.FullName, path));
        }

        /// <summary>
        /// Writes a file with the supplied content in the root package.
        /// </summary>
        /// <param name="path">
        /// The path of the file, relative to the folder of the test.
        /// </param>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The full path of the file.
        /// </returns>
        private string WriteFile(string path, string content)
        {
            var file = new FileInfo(Path.Combine(this.directory.FullName, path));
            file.Directory!.Create();

            File.WriteAllText(
                file.FullName,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?><ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" " +
                $"name=\"p\" nsURI=\"p\" nsPrefix=\"p\">{content}</ecore:EPackage>");

            return file.FullName;
        }
    }
}
