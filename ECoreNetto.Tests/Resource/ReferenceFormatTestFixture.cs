// ------------------------------------------------------------------------------------------------
// <copyright file="ReferenceFormatTestFixture.cs" company="Starion Group S.A.">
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

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify that the different ways to write a reference in an '.ecore' file are supported.
    /// </summary>
    [TestFixture]
    public class ReferenceFormatTestFixture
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
        public void Verify_that_a_type_parameter_of_an_operation_is_resolved()
        {
            var package = this.Load(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"X\"><eTypeParameters name=\"T\"/>" +
                "<eOperations name=\"bar\"><eGenericType eTypeParameter=\"#//X/bar/F\"/><eTypeParameters name=\"F\"/>" +
                "<eParameters name=\"p\"><eGenericType eTypeParameter=\"#//X/T\"/></eParameters></eOperations></eClassifiers>");

            var x = Class(package, "X");
            var bar = x.EOperations.Single();

            Assert.Multiple(() =>
            {
                Assert.That(bar.EGenericType!.ETypeParameter, Is.SameAs(bar.ETypeParameters.Single()));
                Assert.That(bar.EParameters.Single().EGenericType!.ETypeParameter, Is.SameAs(x.ETypeParameters.Single()));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_the_type_parameters_of_overloaded_operations_are_not_mixed_up()
        {
            var package = this.Load(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"X\">" +
                "<eOperations name=\"bar\"><eGenericType eTypeParameter=\"#//X/bar/F\"/><eTypeParameters name=\"F\"/></eOperations>" +
                "<eOperations name=\"bar\"><eGenericType eTypeParameter=\"#//X/bar.1/F\"/><eTypeParameters name=\"F\"/></eOperations></eClassifiers>");

            var operations = Class(package, "X").EOperations;

            Assert.Multiple(() =>
            {
                Assert.That(operations[0].EGenericType!.ETypeParameter, Is.SameAs(operations[0].ETypeParameters.Single()));
                Assert.That(operations[1].EGenericType!.ETypeParameter, Is.SameAs(operations[1].ETypeParameters.Single()));
            });
        }

        [Test]
        public void Verify_that_a_type_parameter_of_an_operation_in_another_file_is_resolved()
        {
            this.WriteFile("a/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"X\"><eOperations name=\"my bar\"><eTypeParameters name=\"F\"/></eOperations></eClassifiers>");

            var package = this.Load(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\"><eOperations name=\"run\">" +
                "<eGenericType eTypeParameter=\"a/base.ecore#//X/my%20bar/F\"/></eOperations></eClassifiers>");

            var typeParameter = Class(package, "C").EOperations.Single().EGenericType!.ETypeParameter!;

            Assert.That(typeParameter.Identifier, Is.EqualTo("EOperation::base.ecore#//X/my bar/F"));
        }

        [Test]
        public void Verify_that_a_type_parameter_that_does_not_exist_throws_an_exception_and_records_an_error()
        {
            var resource = this.CreateResource(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"X\"><eOperations name=\"bar\"><eGenericType eTypeParameter=\"#//X/bar/F\"/></eOperations></eClassifiers>");

            Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains("'main.ecore#//X/bar/F' could not be resolved to a 'ETypeParameter'"));
            Assert.That(resource.Errors.Single().Message, Does.Contain("main.ecore#//X/bar/F"));
        }

        [TestCase("main.ecore", "")]
        [TestCase("main.ecore", "a%20folder/other.ecore")]
        [TestCase("my%20main.ecore", "")]
        public void Verify_that_references_to_names_with_escaped_characters_are_resolved(string mainPath, string file)
        {
            const string Classes =
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"EClass 2\"><eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"my key\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"the back\"/></eClassifiers>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"100% é\"/>";

            this.WriteFile("a folder/other.ecore", Classes);

            var package = this.Load(
                mainPath,
                (file.Length == 0 ? Classes : string.Empty) +
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{file}#//EClass%202 {file}#//100%25%20%C3%A9\">" +
                $"<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"{(file.Length == 0 ? string.Empty : "ecore:EClass ")}{file}#//EClass%202\" " +
                $"eOpposite=\"{file}#//EClass%202/the%20back\" eKeys=\"{file}#//EClass%202/my%20key\"/></eClassifiers>");

            var c = Class(package, "C");
            var reference = (EReference)c.EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(c.ESuperTypes.Select(x => x.Name), Is.EqualTo(new[] { "EClass 2", "100% é" }));
                Assert.That(reference.EType, Is.SameAs(c.ESuperTypes[0]));
                Assert.That(reference.EOpposite!.Name, Is.EqualTo("the back"));
                Assert.That(reference.EKeys.Single().Name, Is.EqualTo("my key"));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [TestCase("my main.ecore")]
        [TestCase("my%20main.ecore")]
        [TestCase("my main%20#1.ecore")]
        [TestCase("my main")]
        public void Verify_that_a_file_with_special_characters_in_its_name_can_refer_to_its_own_elements(string fileName)
        {
            var package = this.Load(
                fileName,
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"A\"><eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"key\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"back\" eType=\"#//C\" eOpposite=\"#//C/r\"/></eClassifiers>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"B\"/><eClassifiers xsi:type=\"ecore:EDataType\" name=\"Problem\"/>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"#//A #//B\"><eAnnotations source=\"s\" references=\"#//A #//B\"/>" +
                "<eOperations name=\"run\" eExceptions=\"#//Problem\"><eGenericType eTypeParameter=\"#//C/run/F\"/><eTypeParameters name=\"F\"/></eOperations>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"#//A\" eOpposite=\"#//A/back\" eKeys=\"#//A/key\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"g\"><eGenericType eClassifier=\"#//B\"/></eStructuralFeatures></eClassifiers>",
                escaped: false);

            var a = Class(package, "A");
            var b = Class(package, "B");
            var c = Class(package, "C");
            var reference = (EReference)c.EStructuralFeatures[0];

            Assert.Multiple(() =>
            {
                Assert.That(c.Identifier, Is.EqualTo($"{fileName}#//C"));
                Assert.That(c.ESuperTypes, Is.EqualTo(new[] { a, b }));
                Assert.That(c.EAnnotations.Single().References, Is.EqualTo(new[] { a, b }));
                Assert.That(c.EOperations.Single().EExceptions.Single().Name, Is.EqualTo("Problem"));
                Assert.That(c.EOperations.Single().EGenericType!.ETypeParameter!.Name, Is.EqualTo("F"));
                Assert.That(reference.EType, Is.SameAs(a));
                Assert.That(reference.EOpposite!.EOpposite, Is.SameAs(reference));
                Assert.That(reference.EKeys.Single().Name, Is.EqualTo("key"));
                Assert.That(c.EStructuralFeatures[1].EType, Is.SameAs(b));
                Assert.That(package.EResource.Errors, Is.Empty);
                Assert.That(package.EResource.ResourceSet!.Resources, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void Verify_that_extra_spaces_and_the_type_in_front_of_a_reference_are_ignored()
        {
            const string EInt = "ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EInt";

            this.WriteFile("base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"><eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"back\"/></eClassifiers>");

            var package = this.Load(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"A\"><eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"key\"/></eClassifiers>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\" #//A  ecore:EClass base.ecore#//Base \">" +
                "<eAnnotations source=\"s\" references=\" #//A  ecore:EClass base.ecore#//Base \"/>" +
                $"<eOperations name=\"run\" eExceptions=\"{EInt}  {EInt} \"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\" ecore:EClass base.ecore#//Base \" " +
                "eOpposite=\" ecore:EReference base.ecore#//Base/back \" eKeys=\" ecore:EAttribute #//A/key \"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"g\"><eGenericType eClassifier=\"ecore:EClass base.ecore#//Base \"/></eStructuralFeatures></eClassifiers>");

            var c = Class(package, "C");
            var reference = (EReference)c.EStructuralFeatures[0];

            Assert.Multiple(() =>
            {
                Assert.That(c.ESuperTypes.Select(x => x.Name), Is.EqualTo(new[] { "A", "Base" }));
                Assert.That(c.EAnnotations.Single().References, Is.EqualTo(c.ESuperTypes));
                Assert.That(c.EOperations.Single().EExceptions.Select(x => x.Name), Is.EqualTo(new[] { "EInt", "EInt" }));
                Assert.That(c.EStructuralFeatures.Select(x => x.EType), Is.All.SameAs(c.ESuperTypes[1]));
                Assert.That(reference.EOpposite!.Name, Is.EqualTo("back"));
                Assert.That(reference.EKeys.Single().Name, Is.EqualTo("key"));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_an_opposite_with_a_space_that_is_not_escaped_is_resolved()
        {
            var package = this.Load(
                "main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"My Class\"><eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"one\" eOpposite=\"#//My Class/two\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"two\"/></eClassifiers>");

            var features = Class(package, "My Class").EStructuralFeatures;

            Assert.That(((EReference)features[0]).EOpposite, Is.SameAs(features[1]));
        }

        [TestCase("_a", "_b")]
        [TestCase("x:a", "x:b")]
        public void Verify_that_references_to_xmi_ids_are_not_seen_as_a_type(string firstId, string secondId)
        {
            var package = this.Load(
                "main.ecore",
                $"<eClassifiers xsi:type=\"ecore:EClass\" xmi:id=\"{firstId}\" name=\"A\"/><eClassifiers xsi:type=\"ecore:EClass\" xmi:id=\"{secondId}\" name=\"B\"/>" +
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{firstId} {secondId}\"/>");

            Assert.That(Class(package, "C").ESuperTypes.Select(x => x.Name), Is.EqualTo(new[] { "A", "B" }));
        }

        [TestCase("")]
        [TestCase(" ")]
        public void Verify_that_an_attribute_without_a_reference_is_ignored(string value)
        {
            var package = this.Load(
                "main.ecore",
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{value}\"><eAnnotations source=\"s\" references=\"{value}\"/>" +
                $"<eOperations name=\"run\" eExceptions=\"{value}\"><eGenericType eClassifier=\"{value}\" eTypeParameter=\"{value}\"/></eOperations>" +
                $"<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"{value}\" eOpposite=\"{value}\" eKeys=\"{value}\"/></eClassifiers>");

            var c = Class(package, "C");
            var operation = c.EOperations.Single();
            var reference = (EReference)c.EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(c.ESuperTypes, Is.Empty);
                Assert.That(c.EAnnotations.Single().References, Is.Empty);
                Assert.That(operation.EExceptions, Is.Empty);
                Assert.That(operation.EGenericType!.EClassifier, Is.Null);
                Assert.That(operation.EGenericType.ETypeParameter, Is.Null);
                Assert.That(reference.EType, Is.Null);
                Assert.That(reference.EOpposite, Is.Null);
                Assert.That(reference.EKeys, Is.Empty);
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [TestCase("eSuperTypes=\"ecore:EClass\"", "ecore:EClass")]
        [TestCase("eSuperTypes=\"#//EClass%203\"", "main.ecore#//EClass%203")]
        public void Verify_that_a_reference_that_can_not_be_resolved_throws_an_exception(string attribute, string reference)
        {
            var resource = this.CreateResource("main.ecore", $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" {attribute}/>");

            Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains($"'{reference}' could not be resolved"));
        }

        private static EClass Class(EPackage package, string name)
        {
            return package.EClassifiers.OfType<EClass>().Single(x => x.Name == name);
        }

        private EPackage Load(string path, string body, bool escaped = true)
        {
            return this.CreateResource(path, body, escaped).Load(null);
        }

        private Resource CreateResource(string path, string body, bool escaped = true)
        {
            var fullPath = this.WriteFile(path, body, escaped);
            var uri = new UriBuilder { Scheme = Uri.UriSchemeFile, Host = string.Empty, Path = string.Join("/", fullPath.Replace('\\', '/').Split('/').Select(EscapeSegment)) }.Uri;

            return new ResourceSet().CreateResource(uri);
        }

        private static string EscapeSegment(string segment)
        {
            return segment.EndsWith(':') ? segment : Uri.EscapeDataString(segment);
        }

        private string WriteFile(string path, string body, bool escaped = true)
        {
            var fullPath = Path.Combine(this.directory.FullName, escaped ? Uri.UnescapeDataString(path) : path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            File.WriteAllText(
                fullPath,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?><ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" " +
                $"name=\"p\" nsURI=\"p\" nsPrefix=\"p\">{body}</ecore:EPackage>");

            return fullPath;
        }
    }
}
