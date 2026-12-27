// ------------------------------------------------------------------------------------------------
// <copyright file="FilesWithTheSameNameReportTestFixture.cs" company="Starion Group S.A.">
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
    using System.Linq;
    using System.Text.RegularExpressions;

    using ECoreNetto.Reporting.Generators;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify the combined HTML report of files that have the same name and are in different folders.
    /// </summary>
    [TestFixture]
    public class FilesWithTheSameNameReportTestFixture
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

        [Test]
        public void Verify_that_the_links_and_diagrams_of_classes_with_the_same_identifier_are_not_mixed_up()
        {
            this.WriteFile("a/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/>");

            this.WriteFile(
                "b/base.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" eSuperTypes=\"../a/base.ecore#//Base\">" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"ecore:EClass ../a/base.ecore#//Base\"/></eClassifiers>");

            var path = this.WriteFile("c/main.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"../a/base.ecore#//Base ../b/base.ecore#//Base\"/>");

            var html = new HtmlReportGenerator().GenerateCombinedReport(new FileInfo(path));

            var anchors = Regex.Matches(html, "id=\"((?:main|base)-ecore-[^\"]*)\"").Select(x => x.Groups[1].Value).ToList();
            var links = Regex.Matches(html, "href=\"#([^\"]*-ecore-[^\"]*)\"").Select(x => x.Groups[1].Value).Distinct().ToList();

            Assert.Multiple(() =>
            {
                Assert.That(anchors, Is.EquivalentTo(new[] { "main-ecore-C", "base-ecore-Base", "base-ecore-Base_2" }));
                Assert.That(links, Is.EquivalentTo(anchors));

                foreach (var anchor in new[] { "base-ecore-Base", "base-ecore-Base_2" })
                {
                    var section = html.Split("<H3 id=").Single(x => x.StartsWith($"\"{anchor}\""));
                    var diagrams = Regex.Matches(section, "id=\"((?:inheritance-tree|association-diagram)-[^\"]*)\"").Select(x => x.Groups[1].Value);

                    Assert.That(diagrams, Is.EquivalentTo(new[] { $"inheritance-tree-{anchor}", $"association-diagram-{anchor}" }));
                }

                var typeLink = Regex.Match(html, "id=\"EStructuralFeature-base-ecore-Base-r_2\".*?href=\"#([^\"]*)\"", RegexOptions.Singleline);
                Assert.That(typeLink.Groups[1].Value, Is.EqualTo("base-ecore-Base"));
            });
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
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                "xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"p\" nsURI=\"http://p\" nsPrefix=\"p\">\r\n" +
                content +
                "</ecore:EPackage>");

            return file.FullName;
        }
    }
}
