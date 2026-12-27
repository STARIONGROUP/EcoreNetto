// ------------------------------------------------------------------------------------------------
// <copyright file="AnchorsOfFilesWithTheSameNameTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions.Tests
{
    using System;
    using System.IO;
    using System.Linq;

    using ECoreNetto.Extensions;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for <see cref="AnchorExtensions.QueryAnchorId"/> with several files in one <see cref="ResourceSet"/>.
    /// </summary>
    [TestFixture]
    public class AnchorsOfFilesWithTheSameNameTestFixture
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
        public void Verify_that_elements_of_files_with_the_same_name_have_different_anchors()
        {
            const string Content = "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"><eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"x\"/></eClassifiers>";

            var resourceSet = new ResourceSet();

            var classes = new[] { "a/base.ecore", "a/other.ecore", "b/base.ecore", "c/base.ecore" }
                .Select(path => resourceSet.CreateResource(new Uri(this.WriteFile(path, Content))).Load(null).EClassifiers.OfType<EClass>().Single())
                .ToList();

            Assert.Multiple(() =>
            {
                Assert.That(
                    classes.Select(x => x.QueryAnchorId()),
                    Is.EqualTo(new[] { "base-ecore-Base", "other-ecore-Base", "base-ecore-Base_2", "base-ecore-Base_3" }));

                Assert.That(
                    classes.Select(x => x.EStructuralFeatures.Single().QueryAnchorId()),
                    Is.EqualTo(new[]
                    {
                        "EStructuralFeature-base-ecore-Base-x", "EStructuralFeature-other-ecore-Base-x",
                        "EStructuralFeature-base-ecore-Base-x_2", "EStructuralFeature-base-ecore-Base-x_3",
                    }));

                Assert.That(classes[2].Identifier, Is.EqualTo("base.ecore#//Base"));
            });
        }

        [Test]
        public void Verify_that_the_number_of_a_file_does_not_match_the_name_of_a_package_and_that_a_resource_without_a_uri_is_ignored()
        {
            var resourceSet = new ResourceSet();
            resourceSet.Resources.Add(new Resource());

            var first = resourceSet.CreateResource(new Uri(this.WriteFile(
                "a/base.ecore",
                "<eSubpackages name=\"2\"><eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/></eSubpackages>"))).Load(null);

            var second = resourceSet.CreateResource(new Uri(this.WriteFile(
                "b/base.ecore",
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"><eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"x\" " +
                "eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/></eClassifiers>"))).Load(null);

            var secondClass = second.EClassifiers.OfType<EClass>().Single();

            Assert.Multiple(() =>
            {
                Assert.That(first.ESubPackages.Single().EClassifiers.Single().QueryAnchorId(), Is.EqualTo("base-ecore-2-Base"));
                Assert.That(secondClass.QueryAnchorId(), Is.EqualTo("base-ecore-Base_2"));

                // the built-in types do not belong to a file
                Assert.That(secondClass.EStructuralFeatures.Single().EType!.QueryAnchorId(), Is.EqualTo("EString"));
            });
        }

        [Test]
        public void Verify_that_the_anchor_of_an_element_without_a_file_or_resource_set_is_based_on_its_identifier()
        {
            var uri = new Uri(this.WriteFile("base.ecore", string.Empty));

            Assert.Multiple(() =>
            {
                Assert.That(new EPackage(new Resource { URI = uri }).QueryAnchorId(), Is.EqualTo("base-ecore"));
                Assert.That(new EPackage(new Resource()).QueryAnchorId(), Is.EqualTo("ecore"));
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
