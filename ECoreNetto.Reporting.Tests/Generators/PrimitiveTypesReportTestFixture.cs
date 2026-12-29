// ------------------------------------------------------------------------------------------------
// <copyright file="PrimitiveTypesReportTestFixture.cs" company="Starion Group S.A.">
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

    using ECoreNetto.Extensions;
    using ECoreNetto.Reporting.Generators;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify that the HTML and the Markdown report show all data types, with the C# type of the primitive types
    /// </summary>
    [TestFixture]
    public class PrimitiveTypesReportTestFixture
    {
        private FileInfo modelFile = null!;

        [SetUp]
        public void SetUp()
        {
            this.modelFile = new FileInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}.ecore"));

            File.WriteAllText(
                this.modelFile.FullName,
                """
                <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                    xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
                  <eClassifiers xsi:type="ecore:EDataType" name="Birthday" instanceClassName="java.util.Date"/>
                  <eClassifiers xsi:type="ecore:EDataType" name="Names" instanceTypeName="java.util.List&lt;java.lang.String>">
                    <eAnnotations source="http://www.eclipse.org/emf/2002/GenModel">
                      <details key="documentation" value="A list of names"/>
                    </eAnnotations>
                  </eClassifiers>
                  <eClassifiers xsi:type="ecore:EDataType" name="Plain"/>
                </ecore:EPackage>
                """);
        }

        [TearDown]
        public void TearDown()
        {
            // the mappings are static, so they are shared with the other tests
            ClassifierExtensions.ResetCSharpTypeMappingsToDefault();

            this.modelFile.Delete();
        }

        [Test]
        public void Verify_that_the_HTML_report_has_the_CSharp_type()
        {
            var html = new HtmlReportGenerator().GenerateReport(this.modelFile);

            Assert.Multiple(() =>
            {
                Assert.That(html, Does.Contain("Birthday [Primitive Type]"));
                Assert.That(html, Does.Contain("<tr><td>C# Type</td><td>DateTime</td></tr>"));
                Assert.That(html, Does.Contain("<tr><td>Instance Class Name</td><td>java.util.Date</td></tr>"));
                Assert.That(html, Does.Contain("Plain [Data Type]"));
            });
        }

        [Test]
        public void Verify_that_the_Markdown_report_has_the_primitive_types()
        {
            var markdown = new MarkdownReportGenerator().GenerateReport(this.modelFile);

            var primitiveTypes = markdown.IndexOf("## Primitive Types", StringComparison.Ordinal);
            var dataTypes = markdown.IndexOf("## Data Types", StringComparison.Ordinal);

            Assert.Multiple(() =>
            {
                Assert.That(primitiveTypes, Is.GreaterThan(0));
                Assert.That(dataTypes, Is.GreaterThan(primitiveTypes));
                Assert.That(markdown.IndexOf("**Name:** Birthday", StringComparison.Ordinal), Is.InRange(primitiveTypes, dataTypes));
                Assert.That(markdown, Does.Contain("**C# Type:** DateTime"));
                Assert.That(markdown, Does.Contain("**Instance Class Name:** java.util.Date"));
                Assert.That(markdown.IndexOf("**Name:** Plain", StringComparison.Ordinal), Is.GreaterThan(dataTypes));
            });
        }

        [Test]
        public void Verify_that_the_Markdown_report_has_the_definition_of_a_primitive_type()
        {
            var markdown = new MarkdownReportGenerator().GenerateReport(this.modelFile).Replace("\r\n", "\n");

            var start = markdown.IndexOf("**Name:** Names", StringComparison.Ordinal);
            var end = markdown.IndexOf("## Data Types", StringComparison.Ordinal);

            Assert.That(start, Is.InRange(0, end));

            var names = markdown.Substring(start, end - start);

            Assert.Multiple(() =>
            {
                Assert.That(names, Does.Contain("**C# Type:** Names"));
                Assert.That(names, Does.Contain("**Instance Class Name:** java.util.List  \n"));
                Assert.That(names, Does.Contain("**Definition:** A list of names"));
            });
        }

        [Test]
        public void Verify_that_the_reports_use_an_own_mapping()
        {
            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("Birthday", "Lazy<DateOnly>"));

            Assert.Multiple(() =>
            {
                Assert.That(new HtmlReportGenerator().GenerateReport(this.modelFile), Does.Contain("<td>C# Type</td><td>Lazy&lt;DateOnly&gt;</td>"));
                Assert.That(new MarkdownReportGenerator().GenerateReport(this.modelFile), Does.Contain("**C# Type:** Lazy&lt;DateOnly&gt;"));
            });
        }
    }
}
