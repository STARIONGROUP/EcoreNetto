// ------------------------------------------------------------------------------------------------
// <copyright file="IdentifierKeyTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.Utils
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Xml;

    using ECoreNetto.Resource;
    using ECoreNetto.Utils;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="IdentifierKey"/> class and for the identifiers of loaded elements.
    /// </summary>
    [TestFixture]
    public class IdentifierKeyTestFixture
    {
        private static IdentifierKey Root => "file.ecore#/";

        [Test]
        public void Verify_that_the_text_is_composed_of_the_segments()
        {
            var classKey = Root.Append("package").Append("Class");

            Assert.Multiple(() =>
            {
                Assert.That(Root.ToString(), Is.EqualTo("file.ecore#/"));
                Assert.That(classKey.ToString(), Is.EqualTo("file.ecore#//package/Class"));
                Assert.That(classKey.WithSuffix(".1").Append("x").ToString(), Is.EqualTo("file.ecore#//package/Class.1/x"));
                Assert.That(classKey.Append("run").WithPrefix("EOperation::").Append("p").ToString(), Is.EqualTo("EOperation::file.ecore#//package/Class/run/p"));
                Assert.That(Root.Append(null).ToString(), Is.EqualTo("file.ecore#//"));
                Assert.That(((IdentifierKey)string.Empty).ToString(), Is.Empty);
                Assert.That(((IdentifierKey)string.Empty).WithPrefix("p").ToString(), Is.EqualTo("p"));
            });
        }

        [Test]
        public void Verify_that_keys_with_the_same_text_are_equal()
        {
            var key = Root.Append("a").Append("b").WithPrefix("EOperation::");

            var sameKeys = new IdentifierKey[]
            {
                key,
                Root.Append("a").Append("b").WithPrefix("EOperation::"),
                Root.Append("a/b").WithPrefix("EOperation::"),
                Root.Append("a").Append("b").WithPrefix("::").WithPrefix("EOperation"),
                "EOperation::file.ecore#//a/b",
            };

            Assert.Multiple(() =>
            {
                foreach (var sameKey in sameKeys)
                {
                    Assert.That(key.Equals(sameKey), Is.True);
                    Assert.That(sameKey.Equals((object)key), Is.True);
                    Assert.That(sameKey.GetHashCode(), Is.EqualTo(key.GetHashCode()));
                }
            });
        }

        [Test]
        public void Verify_that_keys_with_a_different_text_are_not_equal()
        {
            var parent = Root.Append("a");
            var key = parent.Append("b");

            Assert.Multiple(() =>
            {
                Assert.That(key.Equals(parent.Append("c")), Is.False);
                Assert.That(key.Equals(parent), Is.False);
                Assert.That(key.Equals(key.WithPrefix("EOperation::")), Is.False);
                Assert.That(key.WithPrefix("x").Equals(key.WithPrefix("y")), Is.False);
                Assert.That(key.Equals((object)"file.ecore#//a/b"), Is.False);
                Assert.That(key.Equals((IdentifierKey?)null), Is.False);
            });
        }

        [Test]
        public void Verify_that_the_identifiers_of_loaded_elements_are_as_expected()
        {
            // the second package 's' gets a suffix. Its classes have that suffix in their identifier, its sub packages do not
            var resource = Load(
                "<eSubpackages name=\"s\"><eSubpackages name=\"t\"/></eSubpackages>" +
                "<eSubpackages name=\"s\"><eSubpackages name=\"t\"/>" +
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\"><eTypeParameters name=\"T\"/>" +
                "<eOperations name=\"run\"><eParameters name=\"p\"/></eOperations>" +
                "<eOperations name=\"run\"><eTypeParameters name=\"U\"/><eParameters name=\"p\"/></eOperations>" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"x\"/></eClassifiers>" +
                "<eClassifiers xsi:type=\"ecore:EEnum\" name=\"E\"><eLiterals name=\"l\"/></eClassifiers></eSubpackages>");

            var identifiers = resource.AllContents().Select(x => x.Identifier).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(identifiers, Is.EqualTo(new[]
                {
                    "ids.ecore#/", "ids.ecore#//s", "ids.ecore#//s/t", "ids.ecore#//s.1", "ids.ecore#//s/t.1", "ids.ecore#//s.1/C", "ids.ecore#//s.1/C/T",
                    "EOperation::ids.ecore#//s.1/C/run", "EOperation::ids.ecore#//s.1/C/run/p",
                    "EOperation::ids.ecore#//s.1/C/run.1", "EOperation::ids.ecore#//s.1/C/run.1/U", "EOperation::ids.ecore#//s.1/C/run.1/p",
                    "EStructuralFeature::ids.ecore#//s.1/C/x", "ids.ecore#//s.1/E", "ids.ecore#//s.1/E/l",
                }));

                Assert.That(resource.AllContents().All(x => ReferenceEquals(resource.GetEObject(x.Identifier), x)), Is.True);
            });
        }

        [Test]
        public void Verify_that_an_element_that_is_read_into_a_container_that_is_not_read_has_the_expected_identifier()
        {
            var resource = new Resource { URI = new Uri(Path.Combine(TestContext.CurrentContext.TestDirectory, "memory.ecore")) };
            var root = new EPackage(resource) { Name = "root" };
            var package = new EPackage(resource) { Name = "a" };
            var subPackage = new EPackage(resource);
            var customElement = new CustomElement(resource);

            root.ESubPackages.Add(package);
            package.ESubPackages.Add(subPackage);

            var document = new XmlDocument();
            document.LoadXml("<element name=\"b\"/>");

            subPackage.ReadXml(document.DocumentElement!);
            customElement.ReadXml(document.DocumentElement!);

            Assert.Multiple(() =>
            {
                Assert.That(package.Identifier, Is.EqualTo("memory.ecore#//a"));
                Assert.That(subPackage.Identifier, Is.EqualTo("memory.ecore#//a/b"));
                Assert.That(resource.GetEObject("memory.ecore#//a/b"), Is.SameAs(subPackage));
                Assert.That(customElement.Identifier, Is.EqualTo("custom/b"));
                Assert.That(resource.GetEObject("custom/b"), Is.SameAs(customElement));
            });
        }

        [Test]
        public void Verify_that_keys_with_the_same_hash_code_and_a_different_text_are_not_equal()
        {
            var random = new Random(1);
            var keys = new Dictionary<int, IdentifierKey>();

            // about 20 pairs with the same hash code are expected in this number of names
            for (var count = 0; count < 300000; count++)
            {
                var key = Root.Append(new string(Enumerable.Range(0, 12).Select(x => (char)('a' + random.Next(26))).ToArray()));

                if (keys.TryGetValue(key.GetHashCode(), out var otherKey) && otherKey.ToString() != key.ToString())
                {
                    Assert.That(key.Equals(otherKey), Is.False);
                    Assert.That(new HashSet<IdentifierKey> { key, otherKey }, Has.Count.EqualTo(2));

                    return;
                }

                keys[key.GetHashCode()] = key;
            }

            Assert.Fail("No keys with the same hash code were found");
        }

        [Test]
        public void Verify_that_more_than_two_elements_with_the_same_name_have_the_expected_identifiers()
        {
            var resource = Load(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">" +
                "<eOperations name=\"run\"/><eOperations name=\"run.1\"/><eOperations name=\"run\"/><eOperations name=\"run\"/></eClassifiers>");

            var expectedIdentifiers = new[] { "run", "run.1", "run.2", "run.3" }.Select(x => $"EOperation::ids.ecore#//C/{x}").ToList();

            Assert.That(resource.AllContents().OfType<EOperation>().Select(x => x.Identifier), Is.EqualTo(expectedIdentifiers));

            resource.UnLoad();
            resource.Load(null);

            Assert.That(resource.AllContents().OfType<EOperation>().Select(x => x.Identifier), Is.EqualTo(expectedIdentifiers));
        }

        [Test]
        public void Verify_that_nested_packages_with_the_same_path_share_the_key_of_that_path()
        {
            const int Levels = 20;
            var chain = string.Concat(Enumerable.Repeat("<eSubpackages name=\"d\">", Levels)) + string.Concat(Enumerable.Repeat("</eSubpackages>", Levels));

            var packages = Load(chain + chain + chain).AllContents().OfType<EPackage>().Skip(1).ToList();

            Assert.Multiple(() =>
            {
                for (var level = 0; level < Levels; level++)
                {
                    var path = "ids.ecore#/" + string.Concat(Enumerable.Repeat("/d", level + 1));

                    Assert.That(packages[level].Identifier, Is.EqualTo(path));
                    Assert.That(packages[level + Levels].Identifier, Is.EqualTo($"{path}.1"));
                    Assert.That(packages[level + (2 * Levels)].Identifier, Is.EqualTo($"{path}.2"));

                    Assert.That(packages[level + Levels].BuildIdentifierKey(), Is.SameAs(packages[level].QueryIdentifierKey()));
                    Assert.That(packages[level + (2 * Levels)].BuildIdentifierKey(), Is.SameAs(packages[level].QueryIdentifierKey()));
                }
            });
        }

        [TestCase("", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"{0}\"/>", "")]
        [TestCase("", "<eSubpackages name=\"{0}\"/>", "")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">", "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"{0}\"/>", "</eClassifiers>")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">", "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"{0}\"/>", "</eClassifiers>")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">", "<eTypeParameters name=\"{0}\"/>", "</eClassifiers>")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">", "<eOperations name=\"run\"><eParameters name=\"{0}\"/></eOperations>", "</eClassifiers>")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EEnum\" name=\"E\">", "<eLiterals name=\"{0}\"/>", "</eClassifiers>")]
        public void Verify_that_a_long_path_is_not_stored_for_each_element(string openingTag, string element, string closingTag)
        {
            // together, the identifiers have at least 30 million characters
            var path = WriteFile(
                $"<eSubpackages name=\"{new string('n', 100000)}\">{openingTag}" +
                string.Concat(Enumerable.Range(0, 300).Select(x => string.Format(element, $"x{x}"))) +
                $"{closingTag}</eSubpackages>");

            var allocatedBytesBefore = GC.GetAllocatedBytesForCurrentThread();
            var resource = Load(new Uri(path));
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBytesBefore;

            Assert.Multiple(() =>
            {
                Assert.That(allocatedBytes, Is.LessThan(20_000_000));
                Assert.That(resource.AllContents().Last().Identifier, Has.Length.GreaterThan(100000).And.EndsWith("/x299"));
            });
        }

        /// <summary>
        /// Loads a file with the supplied content in the root package.
        /// </summary>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The loaded <see cref="Resource"/>.
        /// </returns>
        private static Resource Load(string content)
        {
            return Load(new Uri(WriteFile(content)));
        }

        /// <summary>
        /// Loads a file.
        /// </summary>
        /// <param name="uri">
        /// The <see cref="Uri"/> of the file.
        /// </param>
        /// <returns>
        /// The loaded <see cref="Resource"/>.
        /// </returns>
        private static Resource Load(Uri uri)
        {
            var resource = new ResourceSet().CreateResource(uri);
            resource.Load(null);

            return resource;
        }

        /// <summary>
        /// Writes a file with the supplied content in the root package.
        /// </summary>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The path of the file.
        /// </returns>
        private static string WriteFile(string content)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "ids.ecore");

            File.WriteAllText(
                path,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                "xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"root\" nsURI=\"http://root\" nsPrefix=\"root\">\r\n" +
                content +
                "</ecore:EPackage>");

            return path;
        }

        /// <summary>
        /// An <see cref="ENamedElement"/> that only implements <see cref="ENamedElement.BuildIdentifier"/>.
        /// </summary>
        private class CustomElement : ENamedElement
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="CustomElement"/> class.
            /// </summary>
            /// <param name="resource">
            /// The <see cref="Resource"/>.
            /// </param>
            public CustomElement(Resource resource) : base(resource)
            {
            }

            /// <summary>
            /// Builds the identifier.
            /// </summary>
            /// <returns>
            /// The identifier.
            /// </returns>
            protected override string BuildIdentifier()
            {
                return $"custom/{this.Name}";
            }
        }
    }
}
