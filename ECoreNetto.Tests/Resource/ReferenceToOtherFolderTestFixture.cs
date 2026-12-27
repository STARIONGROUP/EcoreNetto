// ------------------------------------------------------------------------------------------------
// <copyright file="ReferenceToOtherFolderTestFixture.cs" company="Starion Group S.A.">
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
    /// Suite of tests that verify that references to elements of files in other folders are resolved.
    /// </summary>
    [TestFixture]
    public class ReferenceToOtherFolderTestFixture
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

        [TestCase("a/main.ecore", "base.ecore", "../base.ecore")]
        [TestCase("main.ecore", "a/base.ecore", "a/base.ecore")]
        [TestCase("b/main.ecore", "a/base.ecore", "../a/base.ecore")]
        [TestCase("b/main.ecore", "b/base.ecore", "./base.ecore")]
        [TestCase("b/main.ecore", "a folder/base.ecore", "../a%20folder/base.ecore")]
        public void Verify_that_all_kinds_of_references_to_another_folder_are_resolved(string mainPath, string basePath, string reference)
        {
            this.WriteFile(
                basePath,
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\">" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"key\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"back\"/></eClassifiers>" +
                "<eClassifiers xsi:type=\"ecore:EDataType\" name=\"Problem\"/>");

            var package = this.Load(
                mainPath,
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{reference}#//Base\">" +
                $"<eOperations name=\"run\" eExceptions=\"{reference}#//Problem\"/>" +
                $"<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"typed\" eType=\"ecore:EClass {reference}#//Base\" " +
                $"eOpposite=\"{reference}#//Base/back\" eKeys=\"{reference}#//Base/key\"/>" +
                $"<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"positional\" eType=\"ecore:EClass {reference}#//@eClassifiers.0\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"generic\">" +
                $"<eGenericType eClassifier=\"ecore:EClass {reference}#//Base\"/></eStructuralFeatures></eClassifiers>");

            var c = Class(package, "C");
            var baseClass = c.ESuperTypes.Single();
            var typed = c.EStructuralFeatures.OfType<EReference>().Single(x => x.Name == "typed");

            Assert.Multiple(() =>
            {
                Assert.That(baseClass.EResource.URI, Is.EqualTo(new Uri(Path.Combine(this.directory.FullName, basePath))));
                Assert.That(baseClass.Identifier, Is.EqualTo("base.ecore#//Base"));
                Assert.That(c.EStructuralFeatures.Select(x => x.EType), Is.All.SameAs(baseClass));
                Assert.That(typed.EOpposite, Is.SameAs(baseClass.EStructuralFeatures.Single(x => x.Name == "back")));
                Assert.That(typed.EKeys.Single(), Is.SameAs(baseClass.EStructuralFeatures.Single(x => x.Name == "key")));
                Assert.That(c.EOperations.Single().EExceptions.Single().Name, Is.EqualTo("Problem"));
                Assert.That(package.EResource.ResourceSet!.Resources, Has.Count.EqualTo(2));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_files_with_the_same_name_are_not_mixed_up()
        {
            this.WriteFile("a/base.ecore", ClassMarkup("Base"));
            this.WriteFile("b/base.ecore", ClassMarkup("Base", "../a/base.ecore#//Base") + ClassMarkup("OnlyInB"));

            var package = this.Load("b/main.ecore", ClassMarkup("C", "base.ecore#//Base ../a/base.ecore#//Base"));
            var superTypes = Class(package, "C").ESuperTypes;

            Assert.Multiple(() =>
            {
                Assert.That(superTypes[0], Is.Not.SameAs(superTypes[1]));
                Assert.That(superTypes[0].ESuperTypes.Single(), Is.SameAs(superTypes[1]));
                Assert.That(superTypes[0].EResource.URI.LocalPath, Does.EndWith(Path.Combine("b", "base.ecore")));
                Assert.That(superTypes[1].EResource.URI.LocalPath, Does.EndWith(Path.Combine("a", "base.ecore")));

                // the element is only searched in the file that the reference points at
                Assert.That(superTypes[0].EResource.GetEObject("../a/base.ecore#//OnlyInB"), Is.Null);
                Assert.That(superTypes[1].EResource.GetEObject("../b/base.ecore#//OnlyInB"), Is.Not.Null);
            });
        }

        [Test]
        public void Verify_that_a_file_with_a_space_in_its_name_is_loaded_once()
        {
            this.WriteFile("a folder/base file.ecore", ClassMarkup("Base") + ClassMarkup("Other"));

            var package = this.Load("a folder/main.ecore", ClassMarkup("C", "base%20file.ecore#//Base ../a%20folder/base%20file.ecore#//Other"));
            var superTypes = Class(package, "C").ESuperTypes;

            Assert.Multiple(() =>
            {
                Assert.That(superTypes.Select(x => x.Identifier), Is.EqualTo(new[] { "base file.ecore#//Base", "base file.ecore#//Other" }));
                Assert.That(package.EResource.ResourceSet!.Resources, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public void Verify_that_files_in_different_folders_can_refer_to_each_other()
        {
            this.WriteFile("b/other.ecore", ClassMarkup("B", "../a/main.ecore#//Base"));

            var package = this.Load("a/main.ecore", ClassMarkup("C", "../b/other.ecore#//B") + ClassMarkup("Base"));

            Assert.That(Class(package, "C").ESuperTypes.Single().ESuperTypes.Single(), Is.SameAs(Class(package, "Base")));
        }

        [Test]
        public void Verify_that_a_reference_to_an_element_that_does_not_exist_throws_an_exception_and_records_an_error()
        {
            this.WriteFile("a/base.ecore", ClassMarkup("Base"));
            var resource = this.CreateResource("b/main.ecore", ClassMarkup("C", "../a/base.ecore#//Missing"));

            Assert.That(
                () => resource.Load(null),
                Throws.InvalidOperationException.With.Message.StartsWith(
                    "The reference '../a/base.ecore#//Missing' could not be resolved to a 'EClass'; it resolved to 'null (unresolved)'. The reference '../a/base.ecore#//Missing' could not be resolved in resource '"));

            Assert.That(resource.Errors.Single().Message, Does.StartWith("The reference '../a/base.ecore#//Missing' could not be resolved in resource").And.Contain("/a/base.ecore"));
        }

        [Test]
        [Platform("Win")]
        public void Verify_that_a_file_is_loaded_once_when_the_casing_of_a_reference_differs()
        {
            this.WriteFile("a/Main.ecore", ClassMarkup("C", "../b/other.ecore#//B") + ClassMarkup("Base"));
            this.WriteFile("b/other.ecore", ClassMarkup("B", "../A/Main.ecore#//Base ../a/MAIN.ecore#//@eClassifiers.1"));

            var uri = new Uri(Path.Combine(this.directory.FullName, "a", "main.ecore"));
            var resourceSet = new ResourceSet();
            var package = resourceSet.CreateResource(uri).Load(null);
            var otherCasing = new Uri(Path.Combine(this.directory.FullName, "A", "MAIN.ecore"));

            Assert.Multiple(() =>
            {
                Assert.That(Class(package, "C").ESuperTypes.Single().ESuperTypes, Is.EqualTo(Enumerable.Repeat(Class(package, "Base"), 2)));
                Assert.That(resourceSet.CreateResource(otherCasing), Is.SameAs(package.EResource));
                Assert.That(resourceSet.Resource(otherCasing, true), Is.SameAs(package.EResource));
                Assert.That(resourceSet.Resources, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public void Verify_that_an_unresolved_annotation_reference_is_recorded_on_the_file_that_has_the_reference()
        {
            this.WriteFile("a/base.ecore", ClassMarkup("Base"));

            var package = this.Load(
                "b/main.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">" +
                "<eAnnotations source=\"s\" references=\"../a/base.ecore#//Base ../a/base.ecore#//Missing\"/></eClassifiers>");

            var referenced = (EClass)Class(package, "C").EAnnotations.Single().References.Single();

            Assert.Multiple(() =>
            {
                Assert.That(referenced.Name, Is.EqualTo("Base"));
                Assert.That(package.EResource.Errors.Single().Message, Does.Contain("../a/base.ecore#//Missing"));
                Assert.That(referenced.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_a_file_can_refer_to_itself_with_a_folder()
        {
            var package = this.Load("b/main.ecore", ClassMarkup("C", "../b/main.ecore#//Base ./main.ecore#//Other") + ClassMarkup("Base") + ClassMarkup("Other"));

            Assert.Multiple(() =>
            {
                Assert.That(Class(package, "C").ESuperTypes, Is.EqualTo(new[] { Class(package, "Base"), Class(package, "Other") }));
                Assert.That(package.EResource.ResourceSet!.Resources, Has.Count.EqualTo(1));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_opposites_in_different_folders_refer_to_each_other()
        {
            const string Markup =
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"{0}\"><eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"{1}\" " +
                "eType=\"ecore:EClass {2}\" eOpposite=\"{2}/{3}\"/></eClassifiers>";

            this.WriteFile("b/other.ecore", string.Format(Markup, "B", "toC", "../a/main.ecore#//C", "toB"));

            var package = this.Load("a/main.ecore", string.Format(Markup, "C", "toB", "../b/other.ecore#//B", "toC"));
            var toB = Class(package, "C").EStructuralFeatures.OfType<EReference>().Single();

            Assert.Multiple(() =>
            {
                Assert.That(toB.EOpposite!.Name, Is.EqualTo("toC"));
                Assert.That(toB.EOpposite.EOpposite, Is.SameAs(toB));
            });
        }

        [Test]
        public void Verify_that_an_escaped_percent_sign_is_resolved_and_that_a_resource_without_a_uri_is_ignored()
        {
            this.WriteFile("a/x%20y.ecore", ClassMarkup("Base"));

            var resource = this.CreateResource("b/main.ecore", ClassMarkup("C", "../a/x%2520y.ecore#//Base"));
            resource.ResourceSet!.Resources.Insert(0, new Resource());

            var baseClass = Class(resource.Load(null), "C").ESuperTypes.Single();

            Assert.Multiple(() =>
            {
                Assert.That(baseClass.Identifier, Is.EqualTo("x%20y.ecore#//Base"));
                Assert.That(resource.ResourceSet.Resource(baseClass.EResource.URI, true), Is.SameAs(baseClass.EResource));
            });
        }

        /// <summary>
        /// Creates the markup of a class.
        /// </summary>
        /// <param name="name">
        /// The name of the class.
        /// </param>
        /// <param name="superTypes">
        /// The references to the super types.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string ClassMarkup(string name, string? superTypes = null)
        {
            return $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"{name}\"{(superTypes == null ? string.Empty : $" eSuperTypes=\"{superTypes}\"")}/>";
        }

        /// <summary>
        /// Queries a class from a package.
        /// </summary>
        /// <param name="package">
        /// The <see cref="EPackage"/>.
        /// </param>
        /// <param name="name">
        /// The name of the class.
        /// </param>
        /// <returns>
        /// The <see cref="EClass"/>.
        /// </returns>
        private static EClass Class(EPackage package, string name)
        {
            return package.EClassifiers.OfType<EClass>().Single(x => x.Name == name);
        }

        /// <summary>
        /// Writes a file and loads it.
        /// </summary>
        /// <param name="path">
        /// The path of the file, relative to the folder of the test.
        /// </param>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The root <see cref="EPackage"/>.
        /// </returns>
        private EPackage Load(string path, string content)
        {
            return this.CreateResource(path, content).Load(null);
        }

        /// <summary>
        /// Writes a file and creates a resource for it in a new <see cref="ResourceSet"/>.
        /// </summary>
        /// <param name="path">
        /// The path of the file, relative to the folder of the test.
        /// </param>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>, that is not loaded.
        /// </returns>
        private Resource CreateResource(string path, string content)
        {
            return new ResourceSet().CreateResource(new Uri(this.WriteFile(path, content)));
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
