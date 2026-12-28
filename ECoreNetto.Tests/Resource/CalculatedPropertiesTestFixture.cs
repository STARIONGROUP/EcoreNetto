// ------------------------------------------------------------------------------------------------
// <copyright file="CalculatedPropertiesTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.Resource
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify the values that are calculated and not saved in an .ecore file: <see cref="ETypedElement.Many"/>,
    /// <see cref="ETypedElement.Required"/>, <see cref="EReference.IsContainer"/>, and the names of the Java class and the Java type of an <see cref="EClassifier"/>
    /// </summary>
    [TestFixture]
    public class CalculatedPropertiesTestFixture
    {
        /// <summary>
        /// The folder with the files of one test
        /// </summary>
        private string folder = null!;

        [SetUp]
        public void SetUp()
        {
            this.folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "calculated-properties", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(this.folder);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(this.folder, true);
        }

        [TestCase("", false, false)]
        [TestCase("lowerBound=\"0\" upperBound=\"1\"", false, false)]
        [TestCase("lowerBound=\"1\" upperBound=\"1\"", false, true)]
        [TestCase("lowerBound=\"0\" upperBound=\"-1\"", true, false)]
        [TestCase("lowerBound=\"1\" upperBound=\"-1\"", true, true)]
        [TestCase("lowerBound=\"0\" upperBound=\"5\"", true, false)]
        [TestCase("lowerBound=\"2\" upperBound=\"2\"", true, true)]
        [TestCase("lowerBound=\"0\" upperBound=\"0\"", false, false)]
        [TestCase("lowerBound=\"0\" upperBound=\"-2\"", false, false)]
        [TestCase("lowerBound=\"0\" upperBound=\"1\" many=\"true\" required=\"true\"", false, false)]
        [TestCase("lowerBound=\"1\" upperBound=\"-1\" many=\"false\" required=\"false\"", true, true)]
        [TestCase("lowerBound=\"1\" upperBound=\"-1\" many=\"unknown\" required=\"unknown\"", true, true)]
        public void Verify_that_Many_and_Required_are_calculated_from_the_bounds(string attributes, bool expectedMany, bool expectedRequired)
        {
            var root = this.Load(
                "bounds.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eOperations name="operation" eType="#//A" {attributes}>
                    <eParameters name="parameter" eType="#//A" {attributes}/>
                  </eOperations>
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="attribute" eType="ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString" {attributes}/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="reference" eType="#//A" {attributes}/>
                </eClassifiers>
                """);

            var eClass = root.EClassifiers.OfType<EClass>().Single();
            var operation = eClass.EOperations.Single();

            var typedElements = new List<ETypedElement> { operation, operation.EParameters.Single() };
            typedElements.AddRange(eClass.EStructuralFeatures);

            Assert.That(typedElements.Select(x => x.Name), Is.EqualTo(new[] { "operation", "parameter", "attribute", "reference" }));

            Assert.Multiple(() =>
            {
                foreach (var typedElement in typedElements)
                {
                    Assert.That(typedElement.Many, Is.EqualTo(expectedMany), $"Many of {typedElement.Name}");
                    Assert.That(typedElement.Required, Is.EqualTo(expectedRequired), $"Required of {typedElement.Name}");
                }
            });
        }

        [TestCase("ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EFeatureMapEntry", true)]
        [TestCase("#//ClassNameEntry", true)]
        [TestCase("#//TypeNameEntry", true)]
        [TestCase("#//EFeatureMapEntry", false)]
        [TestCase("#//Other", false)]
        [TestCase("ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EFeatureMap", false)]
        public void Verify_that_Many_is_true_for_an_attribute_with_the_type_of_a_feature_map_entry(string type, bool expectedMany)
        {
            // EMF looks at the class of the type, so the name of the type doesn't matter
            var root = this.Load(
                "feature-map.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="attribute" eType="{type}"/>
                </eClassifiers>
                <eClassifiers xsi:type="ecore:EDataType" name="ClassNameEntry" instanceClassName="org.eclipse.emf.ecore.util.FeatureMap$Entry"/>
                <eClassifiers xsi:type="ecore:EDataType" name="TypeNameEntry" instanceTypeName="org.eclipse.emf.ecore.util.FeatureMap$Entry"/>
                <eClassifiers xsi:type="ecore:EDataType" name="EFeatureMapEntry"/>
                <eClassifiers xsi:type="ecore:EDataType" name="Other" instanceClassName="java.lang.String"/>
                """);

            var attribute = root.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(attribute.EType, Is.Not.Null);
                Assert.That(attribute.UpperBound, Is.EqualTo(1));
                Assert.That(attribute.Many, Is.EqualTo(expectedMany));
                Assert.That(attribute.Required, Is.False);
            });
        }

        [TestCase("instanceClassName=\"java.lang.String\" instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry\"", true)]
        [TestCase("instanceClassName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry\" instanceTypeName=\"java.lang.String\"", false)]
        [TestCase("instanceTypeName=\"java.lang.String\" instanceClassName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry\"", true)]
        [TestCase("instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry\" instanceClassName=\"java.lang.String\"", false)]
        [TestCase("instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry&lt;T>\"", true)]
        [TestCase("instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry&lt;java.util.List&lt;T>>\"", true)]
        [TestCase("instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry&lt;\"", true)]
        [TestCase("instanceTypeName=\"org.eclipse.emf.ecore.util.FeatureMap$Entry&lt;T>[]\"", false)]
        [TestCase("instanceTypeName=\"java.util.List&lt;org.eclipse.emf.ecore.util.FeatureMap$Entry>\"", false)]
        public void Verify_that_the_last_instance_name_without_type_arguments_decides_whether_a_type_is_a_feature_map_entry(string names, bool expectedMany)
        {
            var root = this.Load(
                "instance-names.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="attribute" eType="#//Type"/>
                </eClassifiers>
                <eClassifiers xsi:type="ecore:EDataType" name="Type" {names}/>
                """);

            var attribute = root.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.Single();

            Assert.Multiple(() =>
            {
                Assert.That(attribute.EType?.Name, Is.EqualTo("Type"));
                Assert.That(attribute.UpperBound, Is.EqualTo(1));
                Assert.That(attribute.Many, Is.EqualTo(expectedMany));
            });
        }

        [TestCase("", null, null)]
        [TestCase("instanceClassName=\"java.lang.String\"", "java.lang.String", "java.lang.String")]
        [TestCase("instanceTypeName=\"java.lang.String\"", "java.lang.String", "java.lang.String")]
        [TestCase("instanceTypeName=\"java.util.List&lt;T>\"", "java.util.List", "java.util.List<T>")]
        [TestCase("instanceTypeName=\"java.util.Map&lt;K, java.util.List&lt;V>>[]\"", "java.util.Map[]", "java.util.Map<K, java.util.List<V>>[]")]
        [TestCase("instanceTypeName=\"java.util.List&lt;T\"", "java.util.List", "java.util.List<T")]
        [TestCase("instanceTypeName=\"java.lang.String[]\"", "java.lang.String[]", "java.lang.String[]")]
        [TestCase("instanceTypeName=\"int\"", "int", "int")]
        [TestCase("instanceTypeName=\"int[][]\"", "int[][]", "int[][]")]
        [TestCase("instanceTypeName=\"T\"", "java.lang.Object", "T")]
        [TestCase("instanceTypeName=\"T[]\"", "java.lang.Object[]", "T[]")]
        [TestCase("instanceTypeName=\"T&lt;X>[]\"", "java.lang.Object[]", "T<X>[]")]
        [TestCase("instanceTypeName=\"T&lt;java.lang.String>\"", "T", "T<java.lang.String>")]
        [TestCase("instanceTypeName=\"\"", "java.lang.Object", "")]
        [TestCase("instanceClassName=\"java.util.Map\" instanceTypeName=\"java.util.List&lt;T>\"", "java.util.List", "java.util.List<T>")]
        [TestCase("instanceTypeName=\"java.util.List&lt;T>\" instanceClassName=\"java.util.Map\"", "java.util.Map", "java.util.Map")]
        public void Verify_that_InstanceClassName_and_InstanceTypeName_set_each_other(string names, string? expectedClassName, string? expectedTypeName)
        {
            var root = this.Load(
                "names.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EDataType" name="DataType" {names}/>
                <eClassifiers xsi:type="ecore:EClass" name="Class" {names}/>
                <eClassifiers xsi:type="ecore:EEnum" name="Enum" {names}/>
                """);

            Assert.That(root.EClassifiers, Has.Count.EqualTo(3));

            Assert.Multiple(() =>
            {
                foreach (var classifier in root.EClassifiers)
                {
                    Assert.That(classifier.InstanceClassName, Is.EqualTo(expectedClassName), $"InstanceClassName of {classifier.Name}");
                    Assert.That(classifier.InstanceTypeName, Is.EqualTo(expectedTypeName), $"InstanceTypeName of {classifier.Name}");
                }
            });
        }

        [Test]
        public void Verify_that_Many_of_an_operation_and_a_parameter_ignores_the_type_of_a_feature_map_entry()
        {
            // in EMF, only the attribute looks at the class of its type
            var root = this.Load(
                "feature-map-operation.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eOperations name="operation" eType="ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EFeatureMapEntry">
                    <eParameters name="parameter" eType="ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EFeatureMapEntry"/>
                  </eOperations>
                </eClassifiers>
                """);

            var operation = root.EClassifiers.OfType<EClass>().Single().EOperations.Single();
            var typedElements = new ETypedElement[] { operation, operation.EParameters.Single() };

            Assert.Multiple(() =>
            {
                foreach (var typedElement in typedElements)
                {
                    Assert.That(typedElement.EType?.Name, Is.EqualTo("EFeatureMapEntry"), $"EType of {typedElement.Name}");
                    Assert.That(typedElement.UpperBound, Is.EqualTo(1), $"UpperBound of {typedElement.Name}");
                    Assert.That(typedElement.Many, Is.False, $"Many of {typedElement.Name}");
                }
            });
        }

        [Test]
        public void Verify_that_Many_of_an_attribute_without_a_type_is_calculated_from_the_bounds()
        {
            var root = this.Load(
                "without-type.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="single"/>
                  <eStructuralFeatures xsi:type="ecore:EAttribute" name="many" upperBound="-1"/>
                </eClassifiers>
                """);

            Assert.That(root.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.Select(x => x.Many), Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void Verify_that_IsContainer_is_true_when_the_opposite_is_a_containment_reference()
        {
            // the containment reference is declared after its opposite in the first pair, and before it in the second pair
            var root = this.Load(
                "same-file.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="parent" eType="#//B" eOpposite="#//B/children"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="parts" eType="#//B" containment="true" eOpposite="#//B/whole"/>
                </eClassifiers>
                <eClassifiers xsi:type="ecore:EClass" name="B">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="children" eType="#//A" containment="true" eOpposite="#//A/parent"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="whole" eType="#//A" eOpposite="#//A/parts"/>
                </eClassifiers>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(Reference(root, "A", "parent").IsContainer, Is.True);
                Assert.That(Reference(root, "B", "whole").IsContainer, Is.True);
                Assert.That(Reference(root, "A", "parts").IsContainer, Is.False);
                Assert.That(Reference(root, "B", "children").IsContainer, Is.False);
            });
        }

        [Test]
        public void Verify_that_IsContainer_is_false_without_a_containment_reference_as_opposite()
        {
            var root = this.Load(
                "no-container.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="withoutOpposite" eType="#//A" container="true"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="containment" eType="#//A" containment="true"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="left" eType="#//A" eOpposite="#//A/right" container="true"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="right" eType="#//A" eOpposite="#//A/left" container="unknown"/>
                </eClassifiers>
                """);

            var references = root.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.OfType<EReference>().ToList();

            Assert.That(references, Has.Count.EqualTo(4));

            Assert.Multiple(() =>
            {
                foreach (var reference in references)
                {
                    Assert.That(reference.IsContainer, Is.False, reference.Name);
                }
            });
        }

        [Test]
        public void Verify_that_IsContainer_ignores_the_attribute_container()
        {
            var root = this.Load(
                "container-attribute.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="parent" eType="#//A" container="false" eOpposite="#//A/children"/>
                  <eStructuralFeatures xsi:type="ecore:EReference" name="children" eType="#//A" container="true" containment="true" eOpposite="#//A/parent"/>
                </eClassifiers>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(Reference(root, "A", "parent").IsContainer, Is.True);
                Assert.That(Reference(root, "A", "children").IsContainer, Is.False);
            });
        }

        [TestCase("parent.ecore")]
        [TestCase("child.ecore")]
        public void Verify_that_IsContainer_is_calculated_for_an_opposite_in_another_file(string fileToLoad)
        {
            this.WriteModel(
                "parent.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="Parent">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="children" eType="child.ecore#//Child" containment="true" eOpposite="child.ecore#//Child/parent"/>
                </eClassifiers>
                """);

            this.WriteModel(
                "child.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="Child">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="parent" eType="parent.ecore#//Parent" eOpposite="parent.ecore#//Parent/children"/>
                </eClassifiers>
                """);

            var root = this.LoadFile(fileToLoad);

            var reference = root.EClassifiers.OfType<EClass>().Single().EStructuralFeatures.OfType<EReference>().Single();
            var opposite = reference.EOpposite!;

            Assert.That(opposite.EResource, Is.Not.SameAs(reference.EResource));

            Assert.Multiple(() =>
            {
                Assert.That(reference.IsContainer, Is.EqualTo(reference.Name == "parent"));
                Assert.That(opposite.IsContainer, Is.EqualTo(opposite.Name == "parent"));
            });
        }

        /// <summary>
        /// Queries a reference of a class
        /// </summary>
        /// <param name="root">
        /// The package that has the class
        /// </param>
        /// <param name="className">
        /// The name of the class
        /// </param>
        /// <param name="referenceName">
        /// The name of the reference
        /// </param>
        /// <returns>
        /// The <see cref="EReference"/>
        /// </returns>
        private static EReference Reference(EPackage root, string className, string referenceName)
        {
            return root.EClassifiers.OfType<EClass>().Single(x => x.Name == className)
                .EStructuralFeatures.OfType<EReference>().Single(x => x.Name == referenceName);
        }

        /// <summary>
        /// Writes a package to a file and loads that file
        /// </summary>
        /// <param name="fileName">
        /// The name of the file
        /// </param>
        /// <param name="classifiers">
        /// The XML of the classifiers of the package
        /// </param>
        /// <returns>
        /// The loaded <see cref="EPackage"/>
        /// </returns>
        private EPackage Load(string fileName, string classifiers)
        {
            this.WriteModel(fileName, classifiers);

            return this.LoadFile(fileName);
        }

        /// <summary>
        /// Loads a file from the folder of the test
        /// </summary>
        /// <param name="fileName">
        /// The name of the file
        /// </param>
        /// <returns>
        /// The loaded <see cref="EPackage"/>
        /// </returns>
        private EPackage LoadFile(string fileName)
        {
            return new ResourceSet().CreateResource(new Uri(Path.Combine(this.folder, fileName))).Load(null);
        }

        /// <summary>
        /// Writes a package to a file in the folder of the test
        /// </summary>
        /// <param name="fileName">
        /// The name of the file
        /// </param>
        /// <param name="classifiers">
        /// The XML of the classifiers of the package
        /// </param>
        private void WriteModel(string fileName, string classifiers)
        {
            File.WriteAllText(
                Path.Combine(this.folder, fileName),
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <ecore:EPackage xmi:version="2.0" xmlns:xmi="http://www.omg.org/XMI" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                    xmlns:ecore="http://www.eclipse.org/emf/2002/Ecore" name="p" nsURI="http://p" nsPrefix="p">
                {classifiers}
                </ecore:EPackage>
                """);
        }
    }
}
