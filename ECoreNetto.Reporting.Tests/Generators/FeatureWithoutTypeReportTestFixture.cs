// ------------------------------------------------------------------------------------------------
// <copyright file="FeatureWithoutTypeReportTestFixture.cs" company="Starion Group S.A.">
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

    using ClosedXML.Excel;

    using ECoreNetto.Reporting.Generators;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify the reports of a model with features that have no type, or that have a type parameter as type.
    /// </summary>
    [TestFixture]
    public class FeatureWithoutTypeReportTestFixture
    {
        /// <summary>
        /// A class with features without a type, with a type parameter as type, and with a type
        /// </summary>
        private const string Model =
            """
            <?xml version="1.0" encoding="UTF-8"?>
            <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
              <eClassifiers xsi:type="ecore:EClass" name="Box">
                <eTypeParameters name="T"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="a1"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="a2"><eGenericType eTypeParameter="#//Box/T"/></eStructuralFeatures>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="a3" eType="ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="d1" derived="true"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="d2" derived="true"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="d3" derived="true"><eGenericType eTypeParameter="#//Box/T"/></eStructuralFeatures>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="d4" derived="true" eType="#//Color"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="e1" eType="#//Color"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="r1"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="r2" containment="true"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="r3"><eGenericType eTypeParameter="#//Box/T"/></eStructuralFeatures>
                <eStructuralFeatures xsi:type="ecore:EReference" name="r4" eType="#//Box"/>
              </eClassifiers>
              <eClassifiers xsi:type="ecore:EEnum" name="Color"/>
            </ecore:EPackage>
            """;

        private DirectoryInfo directory = null!;

        private FileInfo modelFile = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
            this.modelFile = new FileInfo(Path.Combine(this.directory.FullName, "box.ecore"));

            File.WriteAllText(this.modelFile.FullName, Model);
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [Test]
        public void Verify_that_a_package_is_inspected()
        {
            var report = new ModelInspector().Inspect(this.LoadModel());

            var valueTypes = report.Split(Environment.NewLine).Where(x => x.StartsWith("value type:"));

            Assert.That(valueTypes, Is.EquivalentTo(new[] { "value type: (no type):0:1", "value type: T:0:1", "value type: EString:0:1" }));
        }

        [Test]
        public void Verify_that_attributes_without_a_type_are_grouped_in_the_inspection_of_a_package()
        {
            this.WriteModel(
                """
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="first"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="second"/>
                <eStructuralFeatures xsi:type="ecore:EAttribute" name="many" upperBound="-1"/>
                """);

            var report = new ModelInspector().Inspect(this.LoadModel());

            var valueTypes = report.Split(Environment.NewLine).Where(x => x.StartsWith("value type:"));

            Assert.That(valueTypes, Is.EquivalentTo(new[] { "value type: (no type):0:1", "value type: (no type):0:-1" }));
        }

        [Test]
        public void Verify_that_references_without_a_type_are_in_the_inspection_of_a_package()
        {
            this.WriteModel(
                """
                <eStructuralFeatures xsi:type="ecore:EReference" name="reference"/>
                <eStructuralFeatures xsi:type="ecore:EReference" name="containment" containment="true"/>
                """);

            var report = new ModelInspector().Inspect(this.LoadModel());

            var referenceTypes = report.Split(Environment.NewLine).Where(x => x.StartsWith("reference type:"));

            Assert.That(referenceTypes, Is.EquivalentTo(new[] { "reference type: 0:1", "reference type: 0:1:containment" }));
        }

        [Test]
        public void Verify_that_a_class_is_inspected()
        {
            var report = new ModelInspector().Inspect(this.LoadModel(), "Box");

            Assert.That(report.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries), Is.EqualTo(new[]
            {
                "p.Box:",
                "----------------------------------",
                "a1:(no type) [0..1] - VALUETYPE",
                "a2:T [0..1] - VALUETYPE",
                "a3:EString [0..1] - VALUETYPE",
                "e1:Color [0..1] - ENUM TYPE",
                "r1:(no type) [0..1] - REFERENCE TYPE",
                "r2:(no type) [0..1] - CONTAINED REFERENCE TYPE",
                "r3:T [0..1] - REFERENCE TYPE",
                "r4:Box [0..1] - REFERENCE TYPE",
                "-DERIVED--------------------------",
                "d1:(no type) [0..1] - VALUETYPE",
                "d2:(no type) [0..1] - REFERENCE TYPE",
                "d3:T [0..1] - REFERENCE TYPE",
                "d4:Color [0..1] - ENUM TYPE",
            }));
        }

        [Test]
        public void Verify_that_the_Excel_report_has_the_features()
        {
            var output = new FileInfo(Path.Combine(this.directory.FullName, "report.xlsx"));

            new XlReportGenerator().GenerateReport(this.modelFile, output);

            using var workbook = new XLWorkbook(output.FullName);

            var types = workbook.Worksheet("EClass").RowsUsed().Skip(2).Select(x => $"{x.Cell(2).GetString()}:{x.Cell(3).GetString()}");

            Assert.That(types, Is.EqualTo(new[] { "a1:", "a2:T", "a3:EString", "e1:Color", "r1:", "r2:", "r3:T", "r4:Box" }));
        }

        [Test]
        public void Verify_that_the_Markdown_and_HTML_reports_show_the_name_of_a_type_parameter()
        {
            var markdown = new MarkdownReportGenerator().GenerateReport(this.modelFile);
            var html = new HtmlReportGenerator().GenerateReport(this.modelFile);

            Assert.Multiple(() =>
            {
                Assert.That(markdown, Does.Contain("a1 |  [0..1]"));
                Assert.That(markdown, Does.Contain("a2 | T [0..1]"));
                Assert.That(markdown, Does.Contain("r3 | T [0..1]"));
                Assert.That(html, Does.Match(@">a1</td>\s*<td>Attribute</td>\s*<td>\s*\[0\.\.1\]"));
                Assert.That(html, Does.Match(@">a2</td>\s*<td>Attribute</td>\s*<td>\s*T \[0\.\.1\]"));
                Assert.That(html, Does.Match(@">r3</td>\s*<td>Reference</td>\s*<td>\s*T \[0\.\.1\]"));
            });
        }

        /// <summary>
        /// Writes a model with one class that has the provided features.
        /// </summary>
        /// <param name="features">
        /// The XML of the features.
        /// </param>
        private void WriteModel(string features)
        {
            File.WriteAllText(
                this.modelFile.FullName,
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                    xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
                  <eClassifiers xsi:type="ecore:EClass" name="Box">{features}</eClassifiers>
                </ecore:EPackage>
                """);
        }

        /// <summary>
        /// Loads the model.
        /// </summary>
        /// <returns>
        /// The loaded <see cref="EPackage"/>.
        /// </returns>
        private EPackage LoadModel()
        {
            return new ResourceSet().CreateResource(new Uri(this.modelFile.FullName)).Load(null);
        }
    }
}
