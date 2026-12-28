// ------------------------------------------------------------------------------------------------
// <copyright file="CSharpTypeNameTestFixture.cs" company="Starion Group S.A.">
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
    using System.Threading.Tasks;

    using ECoreNetto.Extensions;
    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the mapping to C# types in <see cref="ClassifierExtensions"/> and <see cref="TypedElementExtensions"/>
    /// </summary>
    [TestFixture]
    public class CSharpTypeNameTestFixture
    {
        private const string XmlTypeAddress = "http://www.eclipse.org/emf/2003/XMLType#//";

        private DirectoryInfo directory = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
        }

        [TearDown]
        public void TearDown()
        {
            // the mappings are static, so they are shared with the other tests
            ClassifierExtensions.ResetCSharpTypeMappingsToDefault();

            this.directory.Delete(true);
        }

        [TestCase("EString", "string")]
        [TestCase("EBoolean", "bool")]
        [TestCase("EBooleanObject", "bool")]
        [TestCase("EByte", "sbyte")]
        [TestCase("EByteObject", "sbyte")]
        [TestCase("EByteArray", "byte[]")]
        [TestCase("EChar", "char")]
        [TestCase("ECharacterObject", "char")]
        [TestCase("EShort", "short")]
        [TestCase("EShortObject", "short")]
        [TestCase("EInt", "int")]
        [TestCase("EIntegerObject", "int")]
        [TestCase("ELong", "long")]
        [TestCase("ELongObject", "long")]
        [TestCase("EFloat", "float")]
        [TestCase("EFloatObject", "float")]
        [TestCase("EDouble", "double")]
        [TestCase("EDoubleObject", "double")]
        [TestCase("EBigInteger", "BigInteger")]
        [TestCase("EBigDecimal", "decimal")]
        [TestCase("EDate", "DateTime")]
        [TestCase("EJavaClass", "Type")]
        [TestCase("EJavaObject", "object")]
        [TestCase("EDiagnosticChain", "object")]
        [TestCase("EEList", "object")]
        [TestCase("EEnumerator", "object")]
        [TestCase("EFeatureMap", "object")]
        [TestCase("EFeatureMapEntry", "object")]
        [TestCase("EInvocationTargetException", "object")]
        [TestCase("EMap", "object")]
        [TestCase("EResource", "object")]
        [TestCase("EResourceSet", "object")]
        [TestCase("ETreeIterator", "object")]
        public void Verify_that_a_built_in_Ecore_type_has_a_CSharp_type(string name, string expected)
        {
            var attribute = this.LoadFeature($"<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"f\" eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//{name}\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(attribute.EType!.Name, Is.EqualTo(name));
                Assert.That(attribute.EType!.QueryCSharpTypeName(), Is.EqualTo(expected));
                Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo(expected));
            });
        }

        [TestCase("AnySimpleType", "object")]
        [TestCase("AnyURI", "string")]
        [TestCase("ENTITY", "string")]
        [TestCase("ID", "string")]
        [TestCase("IDREF", "string")]
        [TestCase("Language", "string")]
        [TestCase("Name", "string")]
        [TestCase("NCName", "string")]
        [TestCase("NMTOKEN", "string")]
        [TestCase("NormalizedString", "string")]
        [TestCase("String", "string")]
        [TestCase("Token", "string")]
        [TestCase("Base64Binary", "byte[]")]
        [TestCase("HexBinary", "byte[]")]
        [TestCase("Boolean", "bool")]
        [TestCase("BooleanObject", "bool")]
        [TestCase("Byte", "sbyte")]
        [TestCase("ByteObject", "sbyte")]
        [TestCase("Short", "short")]
        [TestCase("ShortObject", "short")]
        [TestCase("UnsignedByte", "short")]
        [TestCase("UnsignedByteObject", "short")]
        [TestCase("Int", "int")]
        [TestCase("IntObject", "int")]
        [TestCase("UnsignedShort", "int")]
        [TestCase("UnsignedShortObject", "int")]
        [TestCase("Long", "long")]
        [TestCase("LongObject", "long")]
        [TestCase("UnsignedInt", "long")]
        [TestCase("UnsignedIntObject", "long")]
        [TestCase("Float", "float")]
        [TestCase("FloatObject", "float")]
        [TestCase("Double", "double")]
        [TestCase("DoubleObject", "double")]
        [TestCase("Decimal", "decimal")]
        [TestCase("Integer", "BigInteger")]
        [TestCase("NegativeInteger", "BigInteger")]
        [TestCase("NonNegativeInteger", "BigInteger")]
        [TestCase("NonPositiveInteger", "BigInteger")]
        [TestCase("PositiveInteger", "BigInteger")]
        [TestCase("UnsignedLong", "BigInteger")]
        [TestCase("DateTime", "DateTime")]
        [TestCase("GDay", "GDay")]
        [TestCase("NMTOKENS", "NMTOKENS")]
        [TestCase("QName", "QName")]
        public void Verify_that_a_built_in_XML_type_has_the_CSharp_type_of_its_Java_type(string name, string expected)
        {
            var attribute = this.LoadFeature($"<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"f\" eType=\"ecore:EDataType {XmlTypeAddress}{name}\"/>");

            Assert.Multiple(() =>
            {
                Assert.That(attribute.EType!.Name, Is.EqualTo(name));
                Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo(expected));
            });
        }

        [TestCase("java.lang.String", "string")]
        [TestCase("boolean", "bool")]
        [TestCase("java.lang.Boolean", "bool")]
        [TestCase("byte", "sbyte")]
        [TestCase("java.lang.Byte", "sbyte")]
        [TestCase("byte[]", "byte[]")]
        [TestCase("char", "char")]
        [TestCase("java.lang.Character", "char")]
        [TestCase("short", "short")]
        [TestCase("java.lang.Short", "short")]
        [TestCase("int", "int")]
        [TestCase("java.lang.Integer", "int")]
        [TestCase("long", "long")]
        [TestCase("java.lang.Long", "long")]
        [TestCase("float", "float")]
        [TestCase("java.lang.Float", "float")]
        [TestCase("double", "double")]
        [TestCase("java.lang.Double", "double")]
        [TestCase("java.math.BigInteger", "BigInteger")]
        [TestCase("java.math.BigDecimal", "decimal")]
        [TestCase("java.util.Date", "DateTime")]
        [TestCase("java.lang.Class", "Type")]
        [TestCase("java.lang.Object", "object")]
        public void Verify_that_a_data_type_of_a_model_has_the_CSharp_type_of_its_Java_type(string instanceClassName, string expected)
        {
            var dataType = this.LoadDataType($"name=\"Mine\" instanceClassName=\"{instanceClassName}\"");

            Assert.Multiple(() =>
            {
                Assert.That(dataType.QueryCSharpTypeName(), Is.EqualTo(expected));
                Assert.That(dataType.InstanceClassName, Is.EqualTo(instanceClassName));
                Assert.That(dataType.InstanceTypeName, Is.EqualTo(instanceClassName));
            });
        }

        [TestCase("name=\"URI\" instanceClassName=\"org.eclipse.emf.common.util.URI\"", "URI")]
        [TestCase("name=\"Names\" instanceTypeName=\"java.util.List&lt;java.lang.String>\"", "Names")]
        [TestCase("name=\"Plain\"", "Plain")]
        [TestCase("name=\"byte\"", "byte")]
        [TestCase("name=\"Integer\"", "Integer")]
        [TestCase("name=\"Integer\" instanceClassName=\"int\"", "int")]
        [TestCase("instanceClassName=\"int\"", "int")]
        [TestCase("", "")]
        public void Verify_that_a_data_type_without_a_mapping_has_its_own_name(string attributes, string expected)
        {
            Assert.That(this.LoadDataType(attributes).QueryCSharpTypeName(), Is.EqualTo(expected));
        }

        [Test]
        public void Verify_that_a_type_inside_an_annotation_is_not_a_built_in_XML_type()
        {
            var package = this.Load("<eAnnotations source=\"d\"><contents xsi:type=\"ecore:EDataType\" name=\"Integer\"/></eAnnotations>");

            Assert.That(((EDataType)package.EAnnotations.Single().Contents.Single()).QueryCSharpTypeName(), Is.EqualTo("Integer"));
        }

        [Test]
        public void Verify_that_classes_and_enumerations_have_their_own_name()
        {
            var package = this.Load("<eClassifiers xsi:type=\"ecore:EClass\" name=\"Person\"/><eClassifiers xsi:type=\"ecore:EEnum\" name=\"Unit\"/>");

            Assert.That(package.EClassifiers.Select(x => x.QueryCSharpTypeName()), Is.EqualTo(new[] { "Person", "Unit" }));
        }

        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"EMap\"/>", "EMap")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EClass\" name=\"Any\" instanceClassName=\"java.lang.Object\"/>", "Any")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EEnum\" name=\"EResource\"/>", "EResource")]
        [TestCase("<eClassifiers xsi:type=\"ecore:EEnum\" name=\"Unit\" instanceTypeName=\"En\"/>", "Unit")]
        public void Verify_that_only_an_own_mapping_applies_to_a_class_or_an_enumeration(string markup, string name)
        {
            var classifier = this.Load(markup).EClassifiers.Single();

            Assert.That(classifier.QueryCSharpTypeName(), Is.EqualTo(name));

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings((name, "Mapped"));

            Assert.That(classifier.QueryCSharpTypeName(), Is.EqualTo("Mapped"));
        }

        [TestCase("java.lang.Class&lt;T>", "java.lang.Class<T>", "Type")]
        [TestCase("java.lang.String", "java.lang.String", "string")]
        [TestCase("T", "T", "object")]
        public void Verify_that_a_data_type_with_only_an_instance_type_name_has_the_CSharp_type_of_its_Java_class(string markup, string instanceTypeName, string expected)
        {
            var dataType = this.LoadDataType($"name=\"Mine\" instanceTypeName=\"{markup}\"");

            Assert.Multiple(() =>
            {
                Assert.That(dataType.QueryCSharpTypeName(), Is.EqualTo(expected));
                Assert.That(dataType.InstanceTypeName, Is.EqualTo(instanceTypeName));
            });
        }

        [Test]
        public void Verify_that_a_mapping_of_a_Java_type_with_type_arguments_goes_before_the_mapping_of_its_class()
        {
            var texts = this.LoadDataType("name=\"Texts\" instanceTypeName=\"java.util.List&lt;java.lang.String>\"");
            var numbers = this.LoadDataType("name=\"Numbers\" instanceTypeName=\"java.util.List&lt;java.lang.Integer>\"");

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("java.util.List<java.lang.String>", "List<string>"), ("java.util.List", "IList"));

            Assert.Multiple(() =>
            {
                Assert.That(texts.QueryCSharpTypeName(), Is.EqualTo("List<string>"));
                Assert.That(numbers.QueryCSharpTypeName(), Is.EqualTo("IList"));
            });
        }

        [Test]
        public void Verify_that_a_built_in_Ecore_type_is_mapped_by_its_name_and_not_by_its_Java_type()
        {
            var attribute = this.LoadFeature("<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"f\" eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EDate\"/>");

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("java.util.Date", "DateTimeOffset"));

            Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo("DateTime"));

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("EDate", "DateOnly"));

            Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo("DateOnly"));

            ClassifierExtensions.ResetCSharpTypeMappingsToDefault();

            Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo("DateTime"));
        }

        [Test]
        public void Verify_that_an_element_with_a_wildcard_type_has_a_CSharp_type()
        {
            var package = this.Load(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">" +
                "<eOperations name=\"o\"><eGenericType/><eParameters name=\"p\"><eGenericType/></eParameters></eOperations>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"r\"><eGenericType/></eStructuralFeatures></eClassifiers>");

            var eClass = (EClass)package.EClassifiers.Single();
            var operation = eClass.EOperations.Single();
            var reference = eClass.EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(reference.EGenericType, Is.Not.Null);
                Assert.That(reference.QueryCSharpTypeName(), Is.EqualTo("object"));
                Assert.That(operation.EParameters.Single().QueryCSharpTypeName(), Is.EqualTo("object"));
                Assert.That(operation.QueryCSharpTypeName(), Is.EqualTo("void"));
            });
        }

        [Test]
        public void Verify_that_an_element_without_a_type_or_with_a_type_parameter_has_a_CSharp_type()
        {
            var package = this.Load(
                "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\"><eTypeParameters name=\"T\"/>" +
                "<eOperations name=\"nothing\"><eParameters name=\"p\"/></eOperations>" +
                "<eOperations name=\"generic\"><eGenericType eTypeParameter=\"#//C/T\"/></eOperations>" +
                "<eOperations name=\"text\" eType=\"ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"untyped\"/>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"generic\"><eGenericType eTypeParameter=\"#//C/T\"/></eStructuralFeatures>" +
                "<eStructuralFeatures xsi:type=\"ecore:EReference\" name=\"self\" upperBound=\"-1\" eType=\"#//C\"/></eClassifiers>");

            var eClass = (EClass)package.EClassifiers.Single();

            Assert.Multiple(() =>
            {
                Assert.That(eClass.EOperations.Select(x => x.QueryCSharpTypeName()), Is.EqualTo(new[] { "void", "T", "string" }));
                Assert.That(eClass.EOperations[0].EParameters.Single().QueryCSharpTypeName(), Is.EqualTo("object"));
                Assert.That(eClass.EStructuralFeatures.Select(x => x.QueryCSharpTypeName()), Is.EqualTo(new[] { "object", "T", "C" }));
            });
        }

        [Test]
        public void Verify_that_mappings_can_be_added_replaced_and_reset()
        {
            var uri = this.LoadDataType("name=\"URI\" instanceClassName=\"org.eclipse.emf.common.util.URI\"");
            var date = this.LoadDataType("name=\"Birthday\" instanceClassName=\"java.util.Date\"");
            var text = this.LoadDataType("name=\"MyText\" instanceClassName=\"java.lang.String\"");

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("org.eclipse.emf.common.util.URI", "Uri"), ("java.util.Date", "DateOnly"));
            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("MyText", "Text"), ("java.util.Date", "DateTimeOffset"));
            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings();

            Assert.Multiple(() =>
            {
                Assert.That(uri.QueryCSharpTypeName(), Is.EqualTo("Uri"));
                Assert.That(date.QueryCSharpTypeName(), Is.EqualTo("DateTimeOffset"));

                // the name of the type goes before the name of the Java type
                Assert.That(text.QueryCSharpTypeName(), Is.EqualTo("Text"));
            });

            ClassifierExtensions.ResetCSharpTypeMappingsToDefault();

            Assert.That(new[] { uri, date, text }.Select(x => x.QueryCSharpTypeName()), Is.EqualTo(new[] { "URI", "DateTime", "string" }));
        }

        [Test]
        public void Verify_that_a_mapping_of_a_built_in_XML_type_can_be_replaced()
        {
            var attribute = this.LoadFeature($"<eStructuralFeatures xsi:type=\"ecore:EAttribute\" name=\"f\" eType=\"ecore:EDataType {XmlTypeAddress}Integer\"/>");

            ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("Integer", "long"));

            Assert.That(attribute.QueryCSharpTypeName(), Is.EqualTo("long"));
        }

        [Test]
        public void Verify_that_invalid_arguments_throw_and_that_no_mapping_is_added()
        {
            var plain = this.LoadDataType("name=\"Plain\"");

            Assert.Multiple(() =>
            {
                Assert.That(() => ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(null!), Throws.ArgumentNullException);
                Assert.That(() => ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("Plain", "Changed"), (null!, "x")), Throws.ArgumentException);
                Assert.That(() => ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(("Plain", "Changed"), ("x", string.Empty)), Throws.ArgumentException);
                Assert.That(() => ((EClassifier)null!).QueryCSharpTypeName(), Throws.ArgumentNullException);
                Assert.That(() => ((ETypedElement)null!).QueryCSharpTypeName(), Throws.ArgumentNullException);
                Assert.That(plain.QueryCSharpTypeName(), Is.EqualTo("Plain"));
            });
        }

        [Test]
        public void Verify_that_mappings_can_be_added_by_several_threads()
        {
            var text = this.LoadDataType("name=\"MyText\" instanceClassName=\"java.lang.String\"");

            Parallel.For(0, 200, index =>
            {
                ClassifierExtensions.AddOrOverwriteCSharpTypeMappings(($"Type{index}", $"Mapped{index}"));

                Assert.That(text.QueryCSharpTypeName(), Is.EqualTo("string"));
            });

            var package = this.Load(string.Concat(Enumerable.Range(0, 200).Select(x => $"<eClassifiers xsi:type=\"ecore:EDataType\" name=\"Type{x}\"/>")));

            Assert.That(package.EClassifiers.Select(x => x.QueryCSharpTypeName()), Is.EqualTo(Enumerable.Range(0, 200).Select(x => $"Mapped{x}")));
        }

        /// <summary>
        /// Loads a model with one class that has one feature.
        /// </summary>
        /// <param name="feature">
        /// The markup of the feature.
        /// </param>
        /// <returns>
        /// The <see cref="EStructuralFeature"/>.
        /// </returns>
        private EStructuralFeature LoadFeature(string feature)
        {
            var package = this.Load($"<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\">{feature}</eClassifiers>");

            return ((EClass)package.EClassifiers.Single()).EStructuralFeatures.Single();
        }

        /// <summary>
        /// Loads a model with one data type.
        /// </summary>
        /// <param name="attributes">
        /// The markup of the attributes of the data type.
        /// </param>
        /// <returns>
        /// The <see cref="EClassifier"/>.
        /// </returns>
        private EClassifier LoadDataType(string attributes)
        {
            return this.Load($"<eClassifiers xsi:type=\"ecore:EDataType\" {attributes}/>").EClassifiers.Single();
        }

        /// <summary>
        /// Loads a model.
        /// </summary>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The root <see cref="EPackage"/>.
        /// </returns>
        private EPackage Load(string content)
        {
            var path = Path.Combine(this.directory.FullName, $"{Guid.NewGuid():N}.ecore");

            File.WriteAllText(
                path,
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                $"xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"p\" nsURI=\"p\" nsPrefix=\"p\">{content}</ecore:EPackage>");

            return new ResourceSet().CreateResource(new Uri(path)).Load(null);
        }
    }
}
