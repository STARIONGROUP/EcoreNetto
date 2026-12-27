// ------------------------------------------------------------------------------------------------
// <copyright file="CircularSuperTypesReportTestFixture.cs" company="Starion Group S.A.">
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

    using ECoreNetto.Reporting.Generators;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify the reports can be generated for a model with circular super types.
    /// </summary>
    [TestFixture]
    public class CircularSuperTypesReportTestFixture
    {
        private FileInfo modelFileInfo = null!;

        [SetUp]
        public void SetUp()
        {
            this.modelFileInfo = new FileInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "circular-super-types.ecore"));

            // First and Second are each other's super type, Own is its own super type
            File.WriteAllText(
                this.modelFileInfo.FullName,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                "xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"circular\" nsURI=\"http://circular\" nsPrefix=\"circular\">\r\n" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"First\" eSuperTypes=\"#//Second\"/>\r\n" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Second\" eSuperTypes=\"#//First\">\r\n" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"inheritedAttribute\" " +
                "eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>\r\n" +
                "</eClassifiers>\r\n" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Own\" eSuperTypes=\"#//Own\"/>\r\n" +
                "</ecore:EPackage>");
        }

        [TearDown]
        public void TearDown()
        {
            this.modelFileInfo.Delete();
        }

        [Test]
        public void Verify_that_the_html_report_is_generated()
        {
            var html = new HtmlReportGenerator().GenerateReport(this.modelFileInfo);

            Assert.Multiple(() =>
            {
                Assert.That(html, Does.Contain("inheritedAttribute"));
                Assert.That(html, Does.Contain("inheritance-tree-"));
            });
        }

        [Test]
        public void Verify_that_the_markdown_report_is_generated()
        {
            var markdown = new MarkdownReportGenerator().GenerateReport(this.modelFileInfo);

            Assert.That(markdown, Does.Contain("inheritedAttribute"));
        }

        [Test]
        public void Verify_that_a_class_is_inspected_with_its_inherited_features()
        {
            var package = new ResourceSet().CreateResource(new Uri(this.modelFileInfo.FullName)).Load(null);

            var report = new ModelInspector().Inspect(package, "First");

            Assert.That(report, Does.Contain("inheritedAttribute:EString"));
        }
    }
}
