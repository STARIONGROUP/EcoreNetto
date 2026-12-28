// ------------------------------------------------------------------------------------------------
// <copyright file="UriMapTestFixture.cs" company="Starion Group S.A.">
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
    /// Suite of tests that verify that addresses are resolved with the <see cref="ResourceSet.UriMap"/>.
    /// </summary>
    [TestFixture]
    public class UriMapTestFixture
    {
        private const string BaseAddress = "platform:/plugin/org.a/model/base.ecore";

        private const string Base = "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/>";

        private ResourceSet resourceSet = null!;

        private DirectoryInfo directory = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
            this.resourceSet = new ResourceSet();
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [TestCase("platform:/plugin/org.a/model/base.ecore", "files/model/base.ecore")]
        [TestCase("platform:/plugin/org.a/model/", "files/model/")]
        [TestCase("platform:/plugin/org.a/model", "files/model")]
        [TestCase("platform:/plugin/org.a/", "files")]
        [TestCase("platform:/plugin/org.a", "files/")]
        public void Verify_that_a_file_or_folder_can_be_mapped(string address, string location)
        {
            var basePath = this.WriteFile("files/model/base.ecore", Base);
            this.Map(address, location);

            var superType = this.LoadSuperType($"{BaseAddress}#//Base");

            Assert.Multiple(() =>
            {
                Assert.That(superType.Name, Is.EqualTo("Base"));
                Assert.That(superType.Identifier, Is.EqualTo("base.ecore#//Base"));
                Assert.That(superType.EResource.URI.LocalPath, Is.EqualTo(basePath));
                Assert.That(this.resourceSet.Resources.SelectMany(x => x.Errors), Is.Empty);
            });
        }

        [TestCase("http://www.example.org/base/1")]
        [TestCase("http://www.example.org/base/7.0.0")]
        [TestCase("platform:/resource/org.a/base.ecore")]
        public void Verify_that_every_kind_of_address_can_be_mapped_to_a_file(string address)
        {
            this.WriteFile("base.ecore", Base);
            this.Map(address, "base.ecore");

            Assert.That(this.LoadSuperType($"{address}#//Base").Identifier, Is.EqualTo("base.ecore#//Base"));
        }

        [Test]
        public void Verify_that_a_feature_and_an_element_inside_an_annotation_are_found_in_a_mapped_file()
        {
            this.WriteFile(
                "base.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"T\">" +
                "<eAnnotations source=\"d\"><contents xsi:type=\"ecore:EReference\" name=\"in\"/></eAnnotations>" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"f\"/></eClassifiers>");
            this.Map(BaseAddress, "base.ecore");

            var package = this.CreateMain($"<eAnnotations source=\"s\" references=\"{BaseAddress}#//T/f {BaseAddress}#//T/%d%/in\"/>").Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().References.Cast<ENamedElement>().Select(x => x.Name), Is.EqualTo(new[] { "f", "in" }));
                Assert.That(this.resourceSet.Resources.SelectMany(x => x.Errors), Is.Empty);
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Verify_that_the_longest_matching_address_is_used(bool longestFirst)
        {
            this.WriteFile("plugins/org.a/model/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" abstract=\"true\"/>");
            this.WriteFile("plugins/org.ab/model/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Other\"/>");
            this.WriteFile("a/model/base.ecore", Base);

            foreach (var entry in new[] { ("platform:/plugin/org.a", "a"), ("platform:/plugin", "plugins") }.OrderBy(x => x.Item2 == "a" != longestFirst))
            {
                this.Map(entry.Item1, entry.Item2);
            }

            Assert.Multiple(() =>
            {
                Assert.That(this.LoadSuperType($"{BaseAddress}#//Base").Abstract, Is.False);
                Assert.That(this.LoadSuperType("platform:/plugin/org.ab/model/base.ecore#//Other", "second.ecore").Name, Is.EqualTo("Other"));
            });
        }

        [TestCase("platform:/plugin/org.a/model/base.ecore")]
        [TestCase("platform:/plugin/ORG/model/base.ecore")]
        [TestCase("http://www.example.org/base/1")]
        public void Verify_that_an_address_without_a_mapping_is_named_in_the_error(string address)
        {
            this.WriteFile("org/model/base.ecore", Base);
            this.Map("platform:/plugin/org", "org");

            var resource = this.CreateMain($"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{address}#//Base\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains($"'{address}', and no mapping"));
                Assert.That(resource.Errors.Select(x => x.Message), Has.Some.Contains($"'{address}', and no mapping"));
            });
        }

        [Test]
        public void Verify_that_an_address_without_a_mapping_in_an_annotation_is_an_error_and_does_not_stop_the_load()
        {
            var resource = this.CreateMain($"<eAnnotations source=\"s\" references=\"http://www.example.org/base#//Base\"/>{Base}");

            var package = resource.Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().References, Is.Empty);
                Assert.That(resource.Errors.Single().Message, Does.Contain("'http://www.example.org/base', and no mapping"));
            });
        }

        [Test]
        public void Verify_that_a_mapped_file_that_does_not_exist_is_named_in_the_error()
        {
            this.Map("platform:/plugin/org.a", "a");

            var resource = this.CreateMain($"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{BaseAddress}#//Base\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException);
                Assert.That(resource.Errors.Select(x => x.Message), Has.Some.Contains($"'{this.Location("a/model/base.ecore").LocalPath}' which could not be found"));
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Verify_that_the_built_in_ecore_types_are_found_by_their_address(bool isMapped)
        {
            const string EcoreAddress = "platform:/plugin/org.eclipse.emf.ecore/model/Ecore.ecore";

            if (isMapped)
            {
                this.WriteFile("Ecore.ecore", "<eClassifiers xsi:type=\"ecore:EDataType\" name=\"EString\"/>");
                this.Map(EcoreAddress, "Ecore.ecore");
            }

            var package = this.CreateMain(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">" +
                $"<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"a\" eType=\"ecore:EDataType {EcoreAddress}#//EString\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"b\" eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>" +
                $"<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"c\" eType=\"ecore:EClass {EcoreAddress}#//EObject\"/></eClassifiers>").Load(null);

            var types = package.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.Select(x => x.EType).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(types[0], Is.Not.Null.And.SameAs(types[1]));
                Assert.That(types[2]!.Name, Is.EqualTo("EObject"));
                Assert.That(this.resourceSet.Resources, Has.Count.EqualTo(1));
            });
        }

        [TestCase("EObject", false, true)]
        [TestCase("EObject", true, false)]
        [TestCase("Unknown", false, false)]
        public void Verify_that_the_built_in_ecore_types_are_found_by_a_relative_path_between_plugins(string name, bool existsOnDisk, bool isBuiltIn)
        {
            if (existsOnDisk)
            {
                this.WriteFile("plugins/org.eclipse.emf.ecore/model/Ecore.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"EObject\"/>");
            }

            this.Map("platform:/plugin/", "plugins");

            var resource = this.CreateMain(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">" +
                $"<eAnnotations source=\"s\" references=\"../../org.eclipse.emf.ecore/model/Ecore.ecore#//{name}\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"ecore:EClass http://www.eclipse.org/emf/2002/Ecore#//EObject\"/></eClassifiers>",
                "plugins/org.a/model/main.ecore");

            var eClass = resource.Load(null).EClassifiers.OfType<EClass>().Single();
            var reference = eClass.EAnnotations.Single().References.SingleOrDefault();

            Assert.Multiple(() =>
            {
                Assert.That(reference == eClass.EStructuralFeatures.Single().EType, Is.EqualTo(isBuiltIn));
                Assert.That(resource.Errors, Has.Count.EqualTo(name == "Unknown" ? 1 : 0));
            });
        }

        [Test]
        public void Verify_that_a_mapped_file_is_loaded_once()
        {
            // main refers to base by address and by relative path, and base refers to main by address
            this.WriteFile("base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"><eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\" eType=\"ecore:EClass platform:/plugin/org.a/main.ecore#//D\"/></eClassifiers>");
            this.Map("platform:/plugin/org.a", string.Empty);

            var package = this.CreateMain(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"platform:/plugin/org.a/base.ecore#//Base\"/>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"D\" eSuperTypes=\"base.ecore#//Base\"/>").Load(null);

            var classes = package.EClassifiers.OfType<EClass>().ToList();
            var superType = classes[0].ESuperTypes.Single();

            Assert.Multiple(() =>
            {
                Assert.That(superType, Is.SameAs(classes[1].ESuperTypes.Single()));
                Assert.That(superType.EStructuralFeatures.Single().EType, Is.SameAs(classes[1]));
                Assert.That(this.resourceSet.Resources, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public void Verify_that_a_relative_path_between_plugins_in_different_folders_is_resolved()
        {
            this.WriteFile("common/org.b/model/base.ecore", Base);
            this.WriteFile("core/org.a/model/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" eSuperTypes=\"../../org.b/model/base.ecore#//Base\"/>");
            this.Map("platform:/plugin/", "core");
            this.Map("platform:/plugin/org.b", "common/org.b");

            var superType = this.LoadSuperType($"{BaseAddress}#//Base");

            Assert.Multiple(() =>
            {
                Assert.That(superType.ESuperTypes.Single().EResource.URI, Is.EqualTo(this.Location("common/org.b/model/base.ecore")));
                Assert.That(this.resourceSet.Resources.SelectMany(x => x.Errors), Is.Empty);
            });
        }

        [Test]
        public void Verify_that_a_relative_path_is_resolved_from_a_mapped_file()
        {
            this.WriteFile("other/b.ecore", Base);
            this.WriteFile("a.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" eSuperTypes=\"b.ecore#//Base\"/>");
            this.Map(BaseAddress, "a.ecore");
            this.Map("platform:/plugin/org.a/model/b.ecore", "other/b.ecore");

            Assert.That(this.LoadSuperType($"{BaseAddress}#//Base").ESuperTypes.Single().Identifier, Is.EqualTo("b.ecore#//Base"));
        }

        [Test]
        public void Verify_that_a_relative_path_to_an_existing_file_does_not_use_the_map()
        {
            this.WriteFile("common/org.b/model/base.ecore", Base);
            this.WriteFile("core/org.b/model/base.ecore", Base);
            this.WriteFile("core/org.a/model/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" eSuperTypes=\"../../org.b/model/base.ecore#//Base\"/>");
            this.Map("platform:/plugin/", "core");
            this.Map("platform:/plugin/org.b", "common/org.b");

            var superType = this.LoadSuperType($"{BaseAddress}#//Base");

            Assert.That(superType.ESuperTypes.Single().EResource.URI, Is.EqualTo(this.Location("core/org.b/model/base.ecore")));
        }

        [Test]
        public void Verify_that_a_relative_path_that_is_found_nowhere_is_reported_with_its_own_path()
        {
            this.Map("platform:/plugin/", string.Empty);

            var resource = this.CreateMain("<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"missing.ecore#//Base\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException);
                Assert.That(resource.Errors.Select(x => x.Message), Has.Some.Contains($"'{this.Location("missing.ecore").LocalPath}' which could not be found"));
            });
        }

        [Test]
        public void Verify_that_escaped_characters_can_be_used_in_an_address_and_a_folder()
        {
            this.WriteFile("a folder/org.a/my model/base é.ecore", Base);
            this.WriteFile("b folder/org.b/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\" eSuperTypes=\"../org.a/my%20model/base%20%C3%A9.ecore#//Base\"/>");
            this.Map("platform:/plugin/", "a folder");
            this.Map("platform:/plugin/org.b/", "b folder/org.b");

            var superType = this.LoadSuperType("platform:/plugin/org.b/base.ecore#//Base");

            Assert.Multiple(() =>
            {
                Assert.That(superType.ESuperTypes.Single().EResource.URI.LocalPath, Is.EqualTo(this.Location("a folder/org.a/my model/base é.ecore").LocalPath));
                Assert.That(this.LoadSuperType("platform:/plugin/org.a/my%20model/base%20%C3%A9.ecore#//Base", "second.ecore"), Is.SameAs(superType.ESuperTypes.Single()));
            });
        }

        [Test]
        public void Verify_that_a_file_can_be_opened_with_its_address()
        {
            this.WriteFile("a/model/base.ecore", Base);
            this.Map("platform:/plugin/org.a", "a");

            var resource = this.resourceSet.Resource(new Uri(BaseAddress), true);

            Assert.Multiple(() =>
            {
                Assert.That(resource!.IsLoaded, Is.True);
                Assert.That(resource!.URI, Is.EqualTo(this.Location("a/model/base.ecore")));
                Assert.That(this.resourceSet.CreateResource(new Uri(BaseAddress)), Is.SameAs(resource));
                Assert.That(this.resourceSet.Resource(resource.URI, false), Is.SameAs(resource));
                Assert.That(this.resourceSet.Resource(new Uri("platform:/plugin/org.b/base.ecore"), true), Is.Null);
            });
        }

        /// <summary>
        /// Adds a mapping to the <see cref="ResourceSet.UriMap"/>.
        /// </summary>
        /// <param name="address">
        /// The address, or the start of an address.
        /// </param>
        /// <param name="location">
        /// The path of the file or folder, relative to the folder of the test.
        /// </param>
        private void Map(string address, string location)
        {
            this.resourceSet.UriMap.Add(new Uri(address), this.Location(location));
        }

        /// <summary>
        /// Loads a file with a class that has one super type.
        /// </summary>
        /// <param name="reference">
        /// The reference to the super type.
        /// </param>
        /// <param name="path">
        /// The path of the file.
        /// </param>
        /// <returns>
        /// The super type.
        /// </returns>
        private EClass LoadSuperType(string reference, string path = "main.ecore")
        {
            var package = this.CreateMain($"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"{reference}\"/>", path).Load(null);

            return package.EClassifiers.OfType<EClass>().Single().ESuperTypes.Single();
        }

        /// <summary>
        /// Writes the file that is loaded by the test, and creates its <see cref="Resource"/>.
        /// </summary>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <param name="path">
        /// The path of the file.
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>.
        /// </returns>
        private Resource CreateMain(string content, string path = "main.ecore")
        {
            return this.resourceSet.CreateResource(new Uri(this.WriteFile(path, content)));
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
