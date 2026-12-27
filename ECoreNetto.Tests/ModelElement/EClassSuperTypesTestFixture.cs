// ------------------------------------------------------------------------------------------------
// <copyright file="EClassSuperTypesTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.ModelElement
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify the features that an <see cref="EClass"/> has through its super types.
    /// </summary>
    [TestFixture]
    public class EClassSuperTypesTestFixture
    {
        [Test]
        public void Verify_that_features_are_returned_depth_first_in_the_order_of_the_super_types()
        {
            // D is inherited through both B and C
            var classes = Load(Class("A", "B", "C"), Class("B", "D"), Class("C", "D", "E"), Class("D"), Class("E"));

            Assert.That(classes["A"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "d", "c", "e" }));
        }

        [Test]
        public void Verify_that_a_direct_super_type_that_is_also_inherited_keeps_its_first_depth_first_position()
        {
            // D is a direct super type of A, but is reached through B first
            var classes = Load(Class("A", "B", "C", "D"), Class("B", "D"), Class("C"), Class("D"));

            Assert.That(classes["A"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "d", "c" }));
        }

        [Test]
        public void Verify_that_a_class_that_is_its_own_super_type_returns_its_features_once()
        {
            var classes = Load(Class("A", "A"));

            Assert.Multiple(() =>
            {
                Assert.That(classes["A"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a" }));
                Assert.That(classes["A"].AllEStructuralFeaturesOrderByName.Select(x => x.Name), Is.EqualTo(new[] { "a" }));
                Assert.That(classes["A"].InterfaceAndOwnStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a" }));
            });
        }

        [Test]
        public void Verify_that_circular_super_types_return_each_feature_once()
        {
            var classes = Load(Class("A", "B"), Class("B", "C"), Class("C", "A"));

            Assert.Multiple(() =>
            {
                Assert.That(classes["A"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "c" }));
                Assert.That(classes["B"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "b", "c", "a" }));
                Assert.That(classes["C"].AllEStructuralFeaturesOrderByName.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "c" }));
            });
        }

        [Test]
        public void Verify_that_a_class_that_inherits_from_circular_super_types_returns_each_feature_once()
        {
            // A itself is not part of the circle
            var classes = Load(Class("A", "B"), Class("B", "C"), Class("C", "B"));

            Assert.That(classes["A"].AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void Verify_that_super_types_that_are_circular_across_two_files_return_each_feature_once()
        {
            var directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));

            try
            {
                var firstPath = Path.Combine(directory.FullName, "first.ecore");

                File.WriteAllText(firstPath, Package("first", Class("A", "B").Replace("#//B", "second.ecore#//B")));
                File.WriteAllText(Path.Combine(directory.FullName, "second.ecore"), Package("second", Class("B", "A").Replace("#//A", "first.ecore#//A")));

                var resource = new ResourceSet().CreateResource(new Uri(firstPath));
                var a = resource.Load(null).EClassifiers.OfType<EClass>().Single();
                var b = a.ESuperTypes.Single();

                Assert.Multiple(() =>
                {
                    Assert.That(resource.Errors, Is.Empty);
                    Assert.That(b.EResource, Is.Not.SameAs(resource));
                    Assert.That(b.ESuperTypes.Single(), Is.SameAs(a));
                    Assert.That(a.AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b" }));
                    Assert.That(b.AllEStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "b", "a" }));
                });
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Test]
        public void Verify_that_circular_interfaces_return_each_feature_once()
        {
            var classes = Load(
                Class("A", "B", "C"),
                Class("B", "A").Replace("name=\"B\"", "name=\"B\" interface=\"true\""),
                Class("C"));

            Assert.Multiple(() =>
            {
                Assert.That(classes["B"].Interface, Is.True);

                // A is a super type of the interface B, so C is reached through B
                Assert.That(classes["A"].InterfaceAndOwnStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "a", "b", "c" }));

                // A is no interface
                Assert.That(classes["B"].InterfaceAndOwnStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "b" }));
            });
        }

        [Test]
        public void Verify_that_a_very_long_chain_of_super_types_returns_all_features()
        {
            const int length = 10000;

            var markup = Enumerable.Range(0, length)
                .Select(x => x == length - 1 ? Class($"C{x}") : Class($"C{x}", $"C{x + 1}"))
                .ToArray();

            var classes = Load(markup);

            Assert.That(classes["C0"].AllEStructuralFeatures.Count(), Is.EqualTo(length));
        }

        /// <summary>
        /// Loads a model that consists of the supplied classes.
        /// </summary>
        /// <param name="classes">
        /// The markup of the classes.
        /// </param>
        /// <returns>
        /// The loaded classes, by name.
        /// </returns>
        private static Dictionary<string, EClass> Load(params string[] classes)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}.ecore");

            try
            {
                File.WriteAllText(path, Package("p", classes));

                return new ResourceSet().CreateResource(new Uri(path)).Load(null)
                    .EClassifiers.OfType<EClass>().ToDictionary(x => x.Name);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Creates the markup of a package.
        /// </summary>
        /// <param name="name">
        /// The name of the package.
        /// </param>
        /// <param name="classes">
        /// The markup of the classes.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string Package(string name, params string[] classes)
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                $"xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"{name}\" nsURI=\"http://{name}\" nsPrefix=\"{name}\">\r\n" +
                string.Concat(classes) +
                "</ecore:EPackage>";
        }

        /// <summary>
        /// Creates the markup of a class with one attribute, that is named after the class in lower case.
        /// </summary>
        /// <param name="name">
        /// The name of the class.
        /// </param>
        /// <param name="superTypes">
        /// The names of the super types.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string Class(string name, params string[] superTypes)
        {
            var superTypesAttribute = superTypes.Length == 0
                ? string.Empty
                : $" eSuperTypes=\"{string.Join(" ", superTypes.Select(x => $"#//{x}"))}\"";

            return
                $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"{name}\"{superTypesAttribute}>" +
                $"<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"{name.ToLowerInvariant()}\" " +
                "eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>" +
                "</eClassifiers>\r\n";
        }
    }
}
