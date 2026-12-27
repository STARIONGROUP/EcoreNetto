// ------------------------------------------------------------------------------------------------
// <copyright file="QueryTypeHierarchyTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using ECoreNetto.Extensions;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for <see cref="ClassExtensions.QueryTypeHierarchy"/>.
    /// </summary>
    [TestFixture]
    public class QueryTypeHierarchyTestFixture
    {
        [Test]
        public void Verify_that_super_types_are_returned_once_depth_first_in_the_order_of_the_super_types()
        {
            // D is inherited through both B and C
            var classes = Load(Class("A", "B", "C"), Class("B", "D"), Class("C", "D", "E"), Class("D"), Class("E"));

            Assert.That(classes["A"].QueryTypeHierarchy().Select(x => x.Name), Is.EqualTo(new[] { "B", "D", "C", "E" }));
        }

        [Test]
        public void Verify_that_a_direct_super_type_that_is_also_inherited_keeps_its_first_depth_first_position()
        {
            // D is a direct super type of A, but is reached through B first
            var classes = Load(Class("A", "B", "C", "D"), Class("B", "D"), Class("C"), Class("D"));

            Assert.That(classes["A"].QueryTypeHierarchy().Select(x => x.Name), Is.EqualTo(new[] { "B", "D", "C" }));
        }

        [Test]
        public void Verify_that_a_class_that_is_its_own_super_type_is_not_returned()
        {
            var classes = Load(Class("A", "A"));

            Assert.That(classes["A"].QueryTypeHierarchy(), Is.Empty);
        }

        [Test]
        public void Verify_that_circular_super_types_are_returned_once_without_the_class_itself()
        {
            var classes = Load(Class("A", "B"), Class("B", "C"), Class("C", "A"));

            Assert.Multiple(() =>
            {
                Assert.That(classes["A"].QueryTypeHierarchy().Select(x => x.Name), Is.EqualTo(new[] { "B", "C" }));
                Assert.That(classes["B"].QueryTypeHierarchy().Select(x => x.Name), Is.EqualTo(new[] { "C", "A" }));
            });
        }

        [Test]
        public void Verify_that_circular_super_types_that_do_not_include_the_class_itself_are_returned_once()
        {
            var classes = Load(Class("A", "B"), Class("B", "C"), Class("C", "B"));

            Assert.That(classes["A"].QueryTypeHierarchy().Select(x => x.Name), Is.EqualTo(new[] { "B", "C" }));
        }

        [Test]
        public void Verify_that_a_very_long_chain_of_super_types_is_returned()
        {
            const int length = 10000;

            var markup = Enumerable.Range(0, length)
                .Select(x => x == length - 1 ? Class($"C{x}") : Class($"C{x}", $"C{x + 1}"))
                .ToArray();

            var classes = Load(markup);

            Assert.That(classes["C0"].QueryTypeHierarchy().Count(), Is.EqualTo(length - 1));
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
                File.WriteAllText(
                    path,
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                    "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                    "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                    "xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"p\" nsURI=\"http://p\" nsPrefix=\"p\">\r\n" +
                    string.Concat(classes) +
                    "</ecore:EPackage>");

                return new ResourceSet().CreateResource(new Uri(path)).Load(null)
                    .EClassifiers.OfType<EClass>().ToDictionary(x => x.Name);
            }
            finally
            {
                File.Delete(path);
            }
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
