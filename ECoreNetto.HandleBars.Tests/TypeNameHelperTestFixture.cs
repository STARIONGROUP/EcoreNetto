// ------------------------------------------------------------------------------------------------
// <copyright file="TypeNameHelperTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.HandleBars.Tests
{
    using System.IO;
    using System.Linq;

    using ECoreNetto;
    using ECoreNetto.Extensions;

    using HandlebarsDotNet;
    using HandlebarsDotNet.Helpers;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="TypeNameHelper"/> class
    /// </summary>
    [TestFixture]
    public class TypeNameHelperTestFixture
    {
        private IHandlebars handlebarsContext = null!;

        private EClass person = null!;

        [SetUp]
        public void SetUp()
        {
            this.handlebarsContext = Handlebars.Create();
            HandlebarsHelpers.Register(this.handlebarsContext);
            this.handlebarsContext.RegisterTypeNameHelper();

            var root = ModelLoader.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, "Data", "report-features.ecore"));
            this.person = root.EClassifiers.OfType<EClass>().Single(x => x.Name == "Person");
        }

        [TearDown]
        public void TearDown()
        {
            // the mappings are static, so they are shared with the other tests
            ClassifierExtensions.ResetCSharpTypeMappingsToDefault();
        }

        [Test]
        public void Verify_that_the_CSharp_type_of_a_classifier_and_a_typed_element_is_written()
        {
            var action = this.handlebarsContext.Compile("{{CSharp.TypeName this}}");

            var greeting = this.person.EOperations.Single(x => x.Name == "greet").EParameters.Single(x => x.Name == "greeting");

            Assert.Multiple(() =>
            {
                Assert.That(action(this.person), Is.EqualTo("Person"));
                Assert.That(action(greeting), Is.EqualTo("string"));
                Assert.That(action(greeting.EType!), Is.EqualTo("string"));
            });
        }

        [Test]
        public void Verify_that_the_template_decides_whether_the_name_is_escaped()
        {
            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("Person", "List<int>"));

            Assert.Multiple(() =>
            {
                Assert.That(this.handlebarsContext.Compile("{{CSharp.TypeName this}}")(this.person), Is.EqualTo("List&lt;int&gt;"));
                Assert.That(this.handlebarsContext.Compile("{{{CSharp.TypeName this}}}")(this.person), Is.EqualTo("List<int>"));
            });
        }

        [Test]
        public void Verify_that_invalid_arguments_throw()
        {
            Assert.Multiple(() =>
            {
                Assert.That(() => this.handlebarsContext.Compile("{{CSharp.TypeName}}")(this.person), Throws.InstanceOf<HandlebarsException>());
                Assert.That(() => this.handlebarsContext.Compile("{{CSharp.TypeName this this}}")(this.person), Throws.InstanceOf<HandlebarsException>());
                Assert.That(() => this.handlebarsContext.Compile("{{CSharp.TypeName this}}")(this.person.EPackage!), Throws.InstanceOf<HandlebarsException>());
            });
        }
    }
}
