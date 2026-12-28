// ------------------------------------------------------------------------------------------------
// <copyright file="IncompleteModelReportTestFixture.cs" company="Starion Group S.A.">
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
    /// Suite of tests that verify that a report is made of a model with a class without a name and with empty documentation.
    /// </summary>
    [TestFixture]
    public class IncompleteModelReportTestFixture
    {
        /// <summary>
        /// A class without a name that is in the inheritance diagram and in the association diagram of the class <c>Named</c>, and
        /// elements with empty documentation
        /// </summary>
        private const string Model =
            """
            <?xml version="1.0" encoding="UTF-8"?>
            <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
              <eClassifiers xsi:type="ecore:EClass" name="Named">
                <eAnnotations source="http://www.eclipse.org/emf/2002/GenModel"><details key="documentation" value=""/></eAnnotations>
                <eStructuralFeatures xsi:type="ecore:EReference" name="self" eType="#//Named">
                  <eAnnotations source="http://www.eclipse.org/emf/2002/GenModel"><details key="documentation"/></eAnnotations>
                </eStructuralFeatures>
              </eClassifiers>
              <eClassifiers xsi:type="ecore:EClass" eSuperTypes="#//Named">
                <eStructuralFeatures xsi:type="ecore:EReference" name="toNamed" eType="#//Named"/>
              </eClassifiers>
            </ecore:EPackage>
            """;

        private DirectoryInfo directory = null!;

        private FileInfo modelFile = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
            this.modelFile = new FileInfo(Path.Combine(this.directory.FullName, "incomplete.ecore"));

            File.WriteAllText(this.modelFile.FullName, Model);
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [Test]
        public void Verify_that_the_HTML_report_has_the_diagrams()
        {
            var html = new HtmlReportGenerator().GenerateReport(this.modelFile);

            Assert.Multiple(() =>
            {
                Assert.That(html, Does.Contain("id=\"inheritance-diagram\""));
                Assert.That(html, Does.Contain("id=\"inheritance-tree-incomplete-ecore-Named\""));
                Assert.That(html, Does.Contain("id=\"association-diagram-incomplete-ecore-Named\""));
                Assert.That(html, Does.Contain("No Documentation Provided"));
            });
        }

        [Test]
        public void Verify_that_the_reports_are_made_of_a_class_with_a_super_type_inside_an_annotation()
        {
            File.WriteAllText(
                this.modelFile.FullName,
                """
                <?xml version="1.0" encoding="UTF-8"?>
                <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                    xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
                  <eClassifiers xsi:type="ecore:EClass" name="Listed" eSuperTypes="#//%d%/Hidden">
                    <eStructuralFeatures xsi:type="ecore:EReference" name="toHidden" eType="#//%d%/Hidden"/>
                  </eClassifiers>
                  <eAnnotations source="d"><contents xsi:type="ecore:EClass" name="Hidden"/></eAnnotations>
                </ecore:EPackage>
                """);

            var excel = new FileInfo(Path.Combine(this.directory.FullName, "report.xlsx"));
            var inspection = new FileInfo(Path.Combine(this.directory.FullName, "inspection.txt"));

            new XlReportGenerator().GenerateReport(this.modelFile, excel);
            new ModelInspector().GenerateReport(this.modelFile, inspection);

            Assert.Multiple(() =>
            {
                Assert.That(new HtmlReportGenerator().GenerateReport(this.modelFile), Does.Contain("toHidden"));
                Assert.That(new MarkdownReportGenerator().GenerateReport(this.modelFile), Does.Contain("toHidden"));
                Assert.That(excel.Length, Is.GreaterThan(0));
                Assert.That(File.ReadAllText(inspection.FullName), Does.Contain("reference type: 0:1"));
            });
        }

        [Test]
        public void Verify_that_the_other_reports_are_made()
        {
            var excel = new FileInfo(Path.Combine(this.directory.FullName, "report.xlsx"));
            var inspection = new FileInfo(Path.Combine(this.directory.FullName, "inspection.txt"));

            new XlReportGenerator().GenerateReport(this.modelFile, excel);
            new ModelInspector().GenerateReport(this.modelFile, inspection);

            Assert.Multiple(() =>
            {
                Assert.That(excel, Does.Exist);
                Assert.That(new MarkdownReportGenerator().GenerateReport(this.modelFile), Does.Contain("No Documentation Provided"));
                Assert.That(File.ReadAllText(inspection.FullName), Does.Contain("reference type: 0:1"));
            });
        }
    }
}
