// ------------------------------------------------------------------------------------------------
// <copyright file="NamePathReferenceTestFixture.cs" company="Starion Group S.A.">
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
    /// Suite of tests that verify that a reference with a path of names, such as <c>#//Class/feature</c>, is resolved as EMF does.
    /// </summary>
    [TestFixture]
    public class NamePathReferenceTestFixture
    {
        /// <summary>
        /// A class with an operation and a feature with the name <c>same</c>, and other elements that can be referred to
        /// </summary>
        private const string Classifiers =
            """
            <eClassifiers xsi:type="ecore:EClass" name="A">
              <eTypeParameters name="T"/>
              <eStructuralFeatures xsi:type="ecore:EReference" name="same" eType="#//A"/>
              <eStructuralFeatures xsi:type="ecore:EAttribute" name="my feature"/>
              <eStructuralFeatures xsi:type="ecore:EAttribute" name="v1.x"/>
              <eOperations name="same"/>
              <eOperations name="run"><eParameters name="same"/></eOperations>
              <eOperations name="run"><eTypeParameters name="F"/><eParameters name="second"/></eOperations>
            </eClassifiers>
            <eClassifiers xsi:type="ecore:EEnum" name="Color"><eLiterals name="red"/></eClassifiers>
            <eClassifiers xsi:type="ecore:EDataType" name="Data"><eTypeParameters name="D"/></eClassifiers>
            <eSubpackages name="sub"><eClassifiers xsi:type="ecore:EClass" name="B"><eStructuralFeatures xsi:type="ecore:EAttribute" name="inner"/></eClassifiers></eSubpackages>
            <eSubpackages name="Data"><eClassifiers xsi:type="ecore:EClass" name="I"><eOperations name="o"/></eClassifiers></eSubpackages>
            """;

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

        [TestCase("//A", "EClass A")]
        [TestCase("//A/T", "ETypeParameter T")]
        [TestCase("//A/same", "EOperation same")]
        [TestCase("//A/same.0", "EOperation same")]
        [TestCase("//A/same.1", "EReference same")]
        [TestCase("//A/my%20feature", "EAttribute my feature")]
        [TestCase("//A/v1.x", "EAttribute v1.x")]
        [TestCase("//A/run/same", "EParameter same")]
        [TestCase("//A/run.1/F", "ETypeParameter F")]
        [TestCase("//A/run.1/second", "EParameter second")]
        [TestCase("//Color/red", "EEnumLiteral red")]
        [TestCase("//Data/D", "ETypeParameter D")]
        [TestCase("//sub/B/inner", "EAttribute inner")]
        [TestCase("//Data", "EDataType Data")]
        [TestCase("//Data.1", "EPackage Data")]
        [TestCase("//Data.1/I/o", "EOperation o")]
        [TestCase("/", "EPackage p")]
        [TestCase("/0/A/run/same", "EParameter same")]
        [TestCase("//@eClassifiers.0/same.1", "EReference same")]
        [TestCase("//@eClassifiers.1/red", "EEnumLiteral red")]
        [TestCase("//A/@eOperations.2/second", "EParameter second")]
        public void Verify_that_an_annotation_can_refer_to_every_named_element(string path, string expected)
        {
            this.WriteFile("base.ecore", Classifiers);

            var sameFile = this.Load("main.ecore", $"{Classifiers}<eAnnotations source=\"s\" references=\"#{path}\"/>");
            var otherFile = this.Load("other.ecore", $"<eAnnotations source=\"s\" references=\"base.ecore#{path}\"/>");
            var withoutExtension = this.Load("my main", $"{Classifiers}<eAnnotations source=\"s\" references=\"#{path}\"/>");

            Assert.Multiple(() =>
            {
                foreach (var package in new[] { sameFile, otherFile, withoutExtension })
                {
                    var referenced = (ENamedElement)package.EAnnotations.Single().References.Single();

                    Assert.That($"{referenced.GetType().Name} {referenced.Name}", Is.EqualTo(expected));
                    Assert.That(package.EResource.Errors, Is.Empty);
                }

                var referencedInOtherFile = otherFile.EAnnotations.Single().References.Single();

                Assert.That(Path.GetFileName(referencedInOtherFile.EResource.URI.LocalPath), Is.EqualTo("base.ecore"));
            });
        }

        [TestCase("//A/none")]
        [TestCase("//A/same.2")]
        [TestCase("//A/my%20feature/none")]
        [TestCase("//Data/none")]
        [TestCase("//none/same")]
        [TestCase("//Data.2")]
        public void Verify_that_a_path_that_does_not_exist_is_recorded_as_an_error(string path)
        {
            var package = this.Load("main.ecore", $"{Classifiers}<eAnnotations source=\"s\" references=\"#{path}\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().References, Is.Empty);
                Assert.That(package.EResource.Errors.Single().Message, Does.Contain($"'main.ecore#{path}' could not be resolved"));
            });
        }

        [Test]
        public void Verify_that_an_opposite_and_a_key_with_the_name_of_an_operation_are_resolved()
        {
            var package = this.Load(
                "main.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eOperations name="b"/>
                  <eOperations name="id"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="b" eType="#//B" eOpposite="#//B/a"/>
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="id"/>
                </eClassifiers>
                <eClassifiers xsi:type="ecore:EClass" name="B">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="a" eType="#//A" eOpposite="#//A/b.1" eKeys="#//A/id.1"/>
                </eClassifiers>
                """);

            var a = (EClass)package.EClassifiers[0];
            var reference = (EReference)((EClass)package.EClassifiers[1]).EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(reference.EOpposite, Is.SameAs(a.EStructuralFeatures[0]));
                Assert.That(reference.EKeys, Is.EqualTo(new[] { a.EStructuralFeatures[1] }));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_an_opposite_that_is_an_operation_throws_an_exception()
        {
            var resource = this.CreateResource(
                "main.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eOperations name="run"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="a" eType="#//A" eOpposite="#//A/run"/>
                </eClassifiers>
                """);

            Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains("could not be resolved to a 'EReference'; it resolved to 'EOperation'"));
        }

        [TestCase("#//A/none", "my main", "#//A/none")]
        [TestCase("#/0/A/none", "main.ecore", "#/0/A/none")]
        [TestCase("#/1/A", "main.ecore", "#/1/A")]
        [TestCase("#missing-id", "main.ecore", "#missing-id")]
        [TestCase("other#//A", "main.ecore", "other#//A")]
        public void Verify_that_a_reference_without_a_file_with_an_extension_that_does_not_exist_is_recorded_as_an_error(string reference, string fileName, string expected)
        {
            var package = this.Load(fileName, $"{Classifiers}<eAnnotations source=\"s\" references=\"{reference}\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().References, Is.Empty);
                Assert.That(package.EResource.Errors.Single().Message, Does.Contain($"{expected}' could not be resolved in resource '{package.EResource.URI}'"));
            });
        }

        [TestCase("other#//A/same")]
        [TestCase("some-id")]
        public void Verify_that_a_reference_to_something_else_is_not_searched_in_the_file_itself(string reference)
        {
            var package = this.Load("main.ecore", $"{Classifiers}<eAnnotations source=\"s\" references=\"{reference}\"/>");

            Assert.That(package.EAnnotations.Single().References, Is.Empty);
        }

        /// <summary>
        /// Loads a new file.
        /// </summary>
        /// <param name="fileName">
        /// The name of the file.
        /// </param>
        /// <param name="contents">
        /// The XML of the contents of the package.
        /// </param>
        /// <returns>
        /// The root <see cref="EPackage"/>.
        /// </returns>
        private EPackage Load(string fileName, string contents)
        {
            return this.CreateResource(fileName, contents).Load(null);
        }

        /// <summary>
        /// Writes a file and creates the <see cref="Resource"/> for it.
        /// </summary>
        /// <param name="fileName">
        /// The name of the file.
        /// </param>
        /// <param name="contents">
        /// The XML of the contents of the package.
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>.
        /// </returns>
        private Resource CreateResource(string fileName, string contents)
        {
            this.WriteFile(fileName, contents);

            return new ResourceSet().CreateResource(new Uri(Path.Combine(this.directory.FullName, fileName)));
        }

        /// <summary>
        /// Writes a file with one package.
        /// </summary>
        /// <param name="fileName">
        /// The name of the file.
        /// </param>
        /// <param name="contents">
        /// The XML of the contents of the package.
        /// </param>
        private void WriteFile(string fileName, string contents)
        {
            File.WriteAllText(
                Path.Combine(this.directory.FullName, fileName),
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                    xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">{contents}</ecore:EPackage>
                """);
        }
    }
}
