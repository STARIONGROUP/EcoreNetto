// ------------------------------------------------------------------------------------------------
// <copyright file="EAnnotationContentsTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.ModelElement
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Xml;

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="EAnnotation.Contents"/>, and for references to an annotation and to the elements inside it.
    /// </summary>
    [TestFixture]
    public class EAnnotationContentsTestFixture
    {
        /// <summary>
        /// A class with annotations that contain elements of each type
        /// </summary>
        private const string Classifiers =
            """
            <eClassifiers xsi:type="ecore:EClass" name="A">
              <eAnnotations source="duplicates">
                <details key="first" value="1"/>
                <details key="second" value="#//A"/>
                <contents xsi:type="ecore:EReference" name="link" eType="#//A" eOpposite="#//B/%duplicates%/back"/>
                <contents xsi:type="ecore:EAttribute" name="text" eType="ecore:EDataType http://www.eclipse.org/emf/2002/Ecore#//EString"/>
                <contents xsi:type="ecore:EOperation" name="run"><eTypeParameters name="F"/><eParameters name="input"/></contents>
                <contents xsi:type="ecore:EOperation" name="run"><eParameters name="other"/></contents>
                <contents xsi:type="ecore:EClass" name="Inner" eSuperTypes="#//A"><eStructuralFeatures xsi:type="ecore:EReference" name="self" eType="#//A/%duplicates%/Inner"/></contents>
                <contents xsi:type="ecore:EDataType" name="Data"/>
                <contents xsi:type="ecore:EEnum" name="Color"><eLiterals name="red" value="3"/></contents>
                <contents xsi:type="ecore:EEnumLiteral" name="loose" value="7"/>
                <contents xsi:type="ecore:EParameter" name="parameter" eType="#//A"/>
                <contents xsi:type="ecore:ETypeParameter" name="T"/>
                <contents xsi:type="ecore:EPackage" name="inside" nsURI="http://inside"><eClassifiers xsi:type="ecore:EClass" name="Deep"/><eSubpackages name="sub"><eClassifiers xsi:type="ecore:EClass" name="Deeper"/></eSubpackages></contents>
                <contents xsi:type="ecore:EAnnotation" source="nested" references="#//A"><contents xsi:type="ecore:EClass" name="Nested"/></contents>
                <contents xsi:type="ecore:EGenericType" eClassifier="#//A"/>
                <contents xsi:type="ecore:EStringToStringMapEntry" key="k" value="v"/>
                <contents xsi:type="ecore:EDataType"/>
              </eAnnotations>
              <eAnnotations source="duplicates"><contents xsi:type="ecore:EDataType" name="Data"/></eAnnotations>
              <eAnnotations><contents xsi:type="ecore:EClass" name="NoSource"/></eAnnotations>
              <eAnnotations source="http://example.org/my source"><eAnnotations source="own"/></eAnnotations>
              <eStructuralFeatures xsi:type="ecore:EAttribute" name="feature"><eAnnotations source="duplicates"><contents xsi:type="ecore:EAttribute" name="copy"/></eAnnotations></eStructuralFeatures>
            </eClassifiers>
            <eClassifiers xsi:type="ecore:EClass" name="B">
              <eAnnotations source="duplicates"><contents xsi:type="ecore:EReference" name="back" eType="#//A" eOpposite="#//A/%duplicates%/link"/></eAnnotations>
            </eClassifiers>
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

        [Test]
        public void Verify_that_the_contents_of_an_annotation_are_read_with_their_properties()
        {
            var package = this.Load("m.ecore", Classifiers);
            var a = (EClass)package.EClassifiers[0];
            var annotation = a.EAnnotations[0];

            Assert.Multiple(() =>
            {
                Assert.That(
                    annotation.Contents.Select(x => x.GetType().Name),
                    Is.EqualTo(new[]
                    {
                        "EReference", "EAttribute", "EOperation", "EOperation", "EClass", "EDataType", "EEnum", "EEnumLiteral", "EParameter",
                        "ETypeParameter", "EPackage", "EAnnotation", "EGenericType", "EStringToStringMapEntry", "EDataType"
                    }));
                Assert.That(annotation.Contents.Select(x => x.EContainer), Is.All.SameAs(annotation));
                Assert.That(package.EResource.Errors, Is.Empty);
                Assert.That(package.EResource.Warnings, Is.Empty);
            });

            var link = (EReference)annotation.Contents[0];
            var back = (EReference)package.EClassifiers[1].EAnnotations[0].Contents[0];
            var inner = (EClass)annotation.Contents[4];
            var inside = (EPackage)annotation.Contents[10];

            Assert.Multiple(() =>
            {
                Assert.That(link.EType, Is.SameAs(a));
                Assert.That(link.EOpposite, Is.SameAs(back));
                Assert.That(back.EOpposite, Is.SameAs(link));
                Assert.That(((EAttribute)annotation.Contents[1]).EType!.Name, Is.EqualTo("EString"));
                Assert.That(inner.ESuperTypes.Single(), Is.SameAs(a));
                Assert.That(inner.EStructuralFeatures.Single().EType, Is.SameAs(inner));
                Assert.That(((EEnum)annotation.Contents[6]).ELiterals.Single().Value, Is.EqualTo(3));
                Assert.That(((EEnumLiteral)annotation.Contents[7]).Value, Is.EqualTo(7));
                Assert.That(inside.NsUri, Is.EqualTo("http://inside"));
                Assert.That(((EAnnotation)annotation.Contents[11]).References.Single(), Is.SameAs(a));
                Assert.That(((EGenericType)annotation.Contents[12]).EClassifier, Is.SameAs(a));
                Assert.That(((EStringToStringMapEntry)annotation.Contents[13]).Key, Is.EqualTo("k"));
                Assert.That(((EStringToStringMapEntry)annotation.Contents[13]).Value, Is.EqualTo("v"));
            });
        }

        [Test]
        public void Verify_that_the_contents_of_an_annotation_are_not_features_or_classifiers_of_the_model()
        {
            var package = this.Load("m.ecore", Classifiers);
            var a = (EClass)package.EClassifiers[0];
            var contents = a.EAnnotations[0].Contents;

            Assert.Multiple(() =>
            {
                Assert.That(package.EClassifiers.Select(x => x.Name), Is.EqualTo(new[] { "A", "B" }));
                Assert.That(package.ESubPackages, Is.Empty);
                Assert.That(a.EStructuralFeatures.Select(x => x.Name), Is.EqualTo(new[] { "feature" }));
                Assert.That(a.EOperations, Is.Empty);
                Assert.That(package.EResource.AllContents(), Has.Member(contents[0]));

                Assert.That(a.EStructuralFeatures[0].EContainingClass, Is.SameAs(a));
                Assert.That(((EReference)contents[0]).EContainingClass, Is.Null);
                Assert.That(((EOperation)contents[2]).EContainingClass, Is.Null);
                Assert.That(((EClass)contents[4]).EPackage, Is.Null);
                Assert.That(((EClass)contents[4]).EPackageTree, Is.Empty);
                Assert.That(((EEnumLiteral)contents[7]).EEnum, Is.Null);
                Assert.That(((EParameter)contents[8]).EOperation, Is.Null);
                Assert.That(((EPackage)contents[10]).ESuperPackage, Is.Null);
            });
        }

        [Test]
        public void Verify_that_the_details_are_available_as_text_and_that_a_value_is_not_changed()
        {
            var package = this.Load("m.ecore", Classifiers + """<eAnnotations source="d"><details value="no key"/><details key="no value"/></eAnnotations>""");

            Assert.Multiple(() =>
            {
                Assert.That(package.EClassifiers[0].EAnnotations[0].Details["first"], Is.EqualTo("1"));
                Assert.That(package.EClassifiers[0].EAnnotations[0].Details["second"], Is.EqualTo("#//A"));
                Assert.That(package.EAnnotations.Single().Details.Keys, Is.EqualTo(new[] { "no value" }));
                Assert.That(package.EAnnotations.Single().Details["no value"], Is.Empty);
            });
        }

        [TestCase("//A/%duplicates%", "EAnnotation duplicates")]
        [TestCase("//A/%duplicates%.0", "EAnnotation duplicates")]
        [TestCase("//A/%duplicates%/link", "EReference link")]
        [TestCase("//A/%duplicates%/text", "EAttribute text")]
        [TestCase("//A/%duplicates%/run/input", "EParameter input")]
        [TestCase("//A/%duplicates%/run/F", "ETypeParameter F")]
        [TestCase("//A/%duplicates%/run.1/other", "EParameter other")]
        [TestCase("//A/%duplicates%/Inner/self", "EReference self")]
        [TestCase("//A/%duplicates%/Color/red", "EEnumLiteral red")]
        [TestCase("//A/%duplicates%/inside/Deep", "EClass Deep")]
        [TestCase("//A/%duplicates%/inside/sub/Deeper", "EClass Deeper")]
        [TestCase("//A/%duplicates%/%nested%", "EAnnotation nested")]
        [TestCase("//A/%duplicates%/%nested%/Nested", "EClass Nested")]
        [TestCase("//A/%duplicates%/%", "EDataType ")]
        [TestCase("//A/%duplicates%.1/Data", "EDataType Data")]
        [TestCase("//A/%duplicates%/@contents.0", "EReference link")]
        [TestCase("//A/%duplicates%/@details.1", "EStringToStringMapEntry second")]
        [TestCase("//A/@eAnnotations.0/link", "EReference link")]
        [TestCase("//A/%%%", "EAnnotation ")]
        [TestCase("//A/%%%/NoSource", "EClass NoSource")]
        [TestCase("//A/%http:%2F%2Fexample.org%2Fmy%20source%", "EAnnotation http://example.org/my source")]
        [TestCase("//A/%http:%2F%2Fexample.org%2Fmy%20source%/%own%", "EAnnotation own")]
        [TestCase("//A/feature/%duplicates%/copy", "EAttribute copy")]
        public void Verify_that_a_reference_to_an_annotation_or_to_something_inside_it_is_resolved(string fragment, string expected)
        {
            var package = this.Load("same.ecore", $"""{Classifiers}<eAnnotations source="refs" references="#{fragment}"/>""");

            this.WriteFile("other.ecore", Classifiers);
            var referringPackage = this.Load("referring.ecore", $"""<eAnnotations source="refs" references="other.ecore#{fragment}"/>""");

            Assert.Multiple(() =>
            {
                Assert.That(package.EResource.Errors, Is.Empty);
                Assert.That(Describe(package.EAnnotations.Single().References.Single()), Is.EqualTo(expected));
                Assert.That(referringPackage.EResource.Errors, Is.Empty);
                Assert.That(Describe(referringPackage.EAnnotations.Single().References.Single()), Is.EqualTo(expected));
            });
        }

        [TestCase("//A/%duplicates%.2")]
        [TestCase("//A/%duplicates%.x")]
        [TestCase("//A/%duplicates%/missing")]
        [TestCase("//A/%duplicates%/@contents.99")]
        [TestCase("//A/%duplicates%/@details.2")]
        [TestCase("//A/@contents.0")]
        [TestCase("//A/@details.0")]
        [TestCase("//A/%missing%")]
        [TestCase("//A/%")]
        [TestCase("//A/%duplicates%//link")]
        [TestCase("//A/%duplicates%/@details.0/%x%")]
        public void Verify_that_a_reference_that_does_not_exist_is_recorded_as_an_error(string fragment)
        {
            var package = this.Load("m.ecore", $"""{Classifiers}<eAnnotations source="refs" references="#{fragment}"/>""");

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().References, Is.Empty);
                Assert.That(package.EResource.Errors.Single().Message, Does.Contain(fragment));
            });
        }

        [Test]
        public void Verify_that_the_identifiers_are_unique_and_the_same_after_a_new_load()
        {
            var package = this.Load("m.ecore", Classifiers);
            var contents = package.EClassifiers[0].EAnnotations[0].Contents;
            var resource = package.EResource;
            var identifiers = resource.AllContents().Select(x => x.Identifier).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(identifiers, Is.Unique);
                Assert.That(resource.AllContents().Select(x => resource.GetEObject(resource.GetURIFragment(x))), Is.EqualTo(resource.AllContents()));
                Assert.That(contents[0].Identifier, Is.EqualTo("EStructuralFeature::m.ecore#//A/%duplicates%/link"));
                Assert.That(contents[3].Identifier, Is.EqualTo("EOperation::m.ecore#//A/%duplicates%/run.1"));
                Assert.That(contents[4].Identifier, Is.EqualTo("m.ecore#//A/%duplicates%/Inner"));
                Assert.That(((EPackage)contents[10]).ESubPackages[0].EClassifiers[0].Identifier, Is.EqualTo("m.ecore#//A/%duplicates%/inside/sub/Deeper"));
                Assert.That(package.EClassifiers[0].EAnnotations[1].Contents[0].Identifier, Is.EqualTo("m.ecore#//A/%duplicates%.1/Data"));
                Assert.That(package.EClassifiers[0].EAnnotations[2].Contents[0].Identifier, Is.EqualTo("m.ecore#//A/%%%/NoSource"));
            });

            resource.UnLoad();
            resource.Load(null);

            Assert.That(resource.AllContents().Select(x => x.Identifier), Is.EqualTo(identifiers));
        }

        [Test]
        public void Verify_that_elements_that_are_not_read_from_a_file_have_an_identifier()
        {
            var resource = this.CreateResource("m.ecore", string.Empty);
            var package = new EPackage(resource) { Name = "p" };
            var annotation = new EAnnotation(resource);
            package.EAnnotations.Add(annotation);

            var innerPackage = new EPackage(resource) { Name = "inner" };
            var subPackage = new EPackage(resource) { Name = "sub" };
            innerPackage.ESubPackages.Add(subPackage);
            var attribute = new EAttribute(resource) { Name = "x" };
            var operation = new EOperation(resource) { Name = "x" };
            var parameter = new EParameter(resource) { Name = "in" };
            var typeParameter = new ETypeParameter(resource) { Name = "F" };
            operation.EParameters.Add(parameter);
            operation.ETypeParameters.Add(typeParameter);
            var colors = new EEnum(resource) { Name = "x" };
            var red = new EEnumLiteral(resource) { Name = "red" };
            colors.ELiterals.Add(red);
            annotation.Contents.AddRange(new EObject[] { innerPackage, attribute, operation, colors });

            Assert.Multiple(() =>
            {
                Assert.That(attribute.Identifier, Is.EqualTo("EStructuralFeature::m.ecore#//%%%/x"));
                Assert.That(operation.Identifier, Is.EqualTo("EOperation::m.ecore#//%%%/x.1"));
                Assert.That(parameter.Identifier, Is.EqualTo("EOperation::m.ecore#//%%%/x.1/in"));
                Assert.That(typeParameter.Identifier, Is.EqualTo("EOperation::m.ecore#//%%%/x.1/F"));
                Assert.That(colors.Identifier, Is.EqualTo("m.ecore#//%%%/x.2"));
                Assert.That(red.Identifier, Is.EqualTo("m.ecore#//%%%/x.2/red"));
                Assert.That(innerPackage.Identifier, Is.EqualTo("m.ecore#//%%%/inner"));
                Assert.That(subPackage.Identifier, Is.EqualTo("m.ecore#//%%%/inner/sub"));
            });
        }

        [Test]
        public void Verify_that_an_element_can_be_moved_out_of_and_into_an_annotation()
        {
            var package = this.Load("m.ecore", Classifiers);
            var a = (EClass)package.EClassifiers[0];
            var annotation = a.EAnnotations[0];
            var link = (EReference)annotation.Contents[0];
            var nested = (EAnnotation)annotation.Contents[11];
            var owner = a.EAnnotations[3];
            var own = owner.EAnnotations.Single();

            a.EStructuralFeatures.Add(link);
            owner.EAnnotations.Add(nested);
            annotation.Contents.Add(own);

            Assert.Multiple(() =>
            {
                Assert.That(annotation.Contents, Has.No.Member(link));
                Assert.That(link.EContainingClass, Is.SameAs(a));
                Assert.That(annotation.Contents, Has.No.Member(nested));
                Assert.That(owner.EAnnotations, Is.EqualTo(new[] { nested }));
                Assert.That(annotation.Contents, Has.Member(own));
                Assert.That(own.EContainer, Is.SameAs(annotation));
            });
        }

        [TestCase("""<contents xsi:type="genmodel:GenClass" name="x"/>""", "genmodel:GenClass")]
        [TestCase("""<contents name="x"/>""", "type ''")]
        [TestCase("""<contents xsi:type="ecore:EClass" href="other.ecore#//X"/>""", "other.ecore#//X")]
        public void Verify_that_contents_that_are_not_supported_are_left_out_with_a_warning(string contents, string expected)
        {
            var package = this.Load("m.ecore", $"""<eAnnotations source="s">{contents}<contents xsi:type="ecore:EClass" name="Next"/></eAnnotations>""");

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations.Single().Contents.Cast<EClass>().Single().Name, Is.EqualTo("Next"));
                Assert.That(package.EResource.Warnings.Single().Message, Does.Contain("m.ecore#//%s%").And.Contain(expected));
                Assert.That(package.EResource.Errors, Is.Empty);
            });
        }

        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="#//Nope"/>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="missing.ecore#//Nope"/>""", "missing.ecore")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="platform:/plugin/org.x/model/x.ecore#//Nope"/>""", "org.x")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="nope"/>""", "nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eOpposite="#//B"/>""", "//B")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eOpposite="#//B/nope"/>""", "//B/nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eKeys="#//B/nope"/>""", "//B/nope")]
        [TestCase("""<contents xsi:type="ecore:EOperation" name="x" eExceptions="#//Nope"/>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x" eSuperTypes="#//Nope"/>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x"><eStructuralFeatures xsi:type="ecore:EReference" name="y" eType="#//Nope"/></contents>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EGenericType" eClassifier="#//Nope"/>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x"><eGenericType eClassifier="#//Nope"/></contents>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EOperation" name="x"><eGenericExceptions eClassifier="#//Nope"/></contents>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:ETypeParameter" name="x"><eBounds eClassifier="#//Nope"/></contents>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x"><eGenericSuperTypes eClassifier="#//B"><eTypeArguments><eUpperBound eClassifier="#//Nope"/></eTypeArguments></eGenericSuperTypes></contents>""", "//Nope")]
        [TestCase("""<contents xsi:type="ecore:EGenericType" eTypeParameter="#//B/T"/>""", "//B/T")]
        public void Verify_that_a_reference_of_the_contents_that_does_not_exist_is_recorded_and_does_not_stop_the_load(string contents, string expected)
        {
            var package = this.Load("m.ecore", $"""{Classifiers}<eAnnotations source="s">{contents}</eAnnotations>""");

            Assert.Multiple(() =>
            {
                Assert.That(package.EClassifiers, Has.Count.EqualTo(2));
                Assert.That(package.EAnnotations.Single().Contents, Has.Count.EqualTo(1));
                Assert.That(package.EResource.Errors.Single().Message, Does.Contain(expected));
            });
        }

        [Test]
        public void Verify_that_a_reference_of_the_contents_that_does_not_exist_is_empty()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="s">
                  <contents xsi:type="ecore:EReference" name="x" eType="#//Nope" eOpposite="#//Nope/a" eKeys="#//Nope/b"/>
                  <contents xsi:type="ecore:EClass" name="y" eSuperTypes="#//Nope"/>
                  <contents xsi:type="ecore:EOperation" name="z" eExceptions="#//Nope"/>
                </eAnnotations>
                """);

            var contents = package.EAnnotations.Single().Contents;
            var reference = (EReference)contents[0];

            Assert.Multiple(() =>
            {
                Assert.That(reference.EType, Is.Null);
                Assert.That(reference.EOpposite, Is.Null);
                Assert.That(reference.EKeys, Is.Empty);
                Assert.That(((EClass)contents[1]).ESuperTypes, Is.Empty);
                Assert.That(((EOperation)contents[2]).EExceptions, Is.Empty);
                Assert.That(package.EResource.Errors.Count(), Is.EqualTo(5));
            });
        }

        [Test]
        public void Verify_that_elements_that_are_left_out_are_counted_in_a_position()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d">
                  <contents xsi:type="genmodel:GenClass"/>
                  <contents xsi:type="ecore:EReference" name="one"/>
                  <contents xsi:type="ecore:EClass" href="other.ecore#//X"/>
                  <contents xsi:type="ecore:EReference" name="two"/>
                </eAnnotations>
                <eAnnotations source="refs" references="#//%d%/@contents.0 #//%d%/@contents.1 #//%d%/@contents.2 #//%d%/@contents.3 #//%d%/@contents.4"/>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(package.EAnnotations[1].References.Select(Describe), Is.EqualTo(new[] { "EReference one", "EReference two" }));
                Assert.That(
                    package.EResource.Errors.Select(x => x.Message),
                    Is.EqualTo(new[] { 0, 2, 4 }.Select(x => $"The reference 'm.ecore#//%d%/@contents.{x}' could not be resolved in resource '{package.EResource.URI}'.")));
            });
        }

        [Test]
        public void Verify_that_elements_of_different_kinds_with_the_same_name_are_counted_together()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d">
                  <contents xsi:type="ecore:EOperation" name="x"/>
                  <contents xsi:type="ecore:EReference" name="x"/>
                  <contents xsi:type="ecore:EClass" name="x"><eStructuralFeatures xsi:type="ecore:EReference" name="f"/></contents>
                  <contents xsi:type="ecore:EPackage" name="x"><eClassifiers xsi:type="ecore:EClass" name="C"/></contents>
                  <contents xsi:type="ecore:EReference" name="x"/>
                  <contents xsi:type="ecore:EReference" name="y" eOpposite="#//%d%/x.1"/>
                </eAnnotations>
                <eAnnotations source="refs" references="#//%d%/x #//%d%/x.1 #//%d%/x.2 #//%d%/x.3 #//%d%/x.4 #//%d%/x.2/f #//%d%/x.3/C"/>
                """);

            var contents = package.EAnnotations[0].Contents;
            var references = package.EAnnotations[1].References;

            Assert.Multiple(() =>
            {
                Assert.That(package.EResource.Errors, Is.Empty);
                Assert.That(references.Take(5), Is.EqualTo(contents.Take(5)));
                Assert.That(references.Skip(5).Select(Describe), Is.EqualTo(new[] { "EReference f", "EClass C" }));
                Assert.That(((EReference)contents[5]).EOpposite, Is.SameAs(contents[1]));
                Assert.That(contents.Select(x => package.EResource.GetEObject(package.EResource.GetURIFragment(x))), Is.EqualTo(contents));
            });
        }

        [Test]
        public void Verify_that_annotations_with_the_same_source_are_counted_before_those_in_the_contents()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d">
                  <contents xsi:type="ecore:EAnnotation" source="s"><contents xsi:type="ecore:EClass" name="InContents"/></contents>
                  <eAnnotations source="s"><contents xsi:type="ecore:EClass" name="InAnnotations"/></eAnnotations>
                </eAnnotations>
                <eAnnotations source="refs" references="#//%d%/%s%/InAnnotations #//%d%/%s%.1/InContents"/>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(package.EResource.Errors, Is.Empty);
                Assert.That(package.EAnnotations[1].References.Select(Describe), Is.EqualTo(new[] { "EClass InAnnotations", "EClass InContents" }));
            });
        }

        [Test]
        public void Verify_that_a_class_can_refer_to_elements_inside_an_annotation_of_another_file()
        {
            const string Path = "o.ecore#//A/%http:%2F%2Fadded.org%2Fx%";

            this.WriteFile(
                "o.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A">
                  <eAnnotations source="http://added.org/x">
                    <contents xsi:type="ecore:EOperation" name="link"><eTypeParameters name="F"/></contents>
                    <contents xsi:type="ecore:EReference" name="link"/>
                    <contents xsi:type="ecore:EClass" name="In"/>
                  </eAnnotations>
                </eClassifiers>
                """);

            var package = this.Load(
                "m.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EClass" name="B" eSuperTypes="{Path}/In">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="r" eType="{Path}/In" eOpposite="{Path}/link.1"/>
                  <eOperations name="run"><eGenericType eTypeParameter="{Path}/link/F"/></eOperations>
                </eClassifiers>
                """);

            var b = (EClass)package.EClassifiers.Single();
            var reference = (EReference)b.EStructuralFeatures.Single();
            var contents = package.EResource.ResourceSet!.Resources.Single(x => x != package.EResource).Contents.OfType<EPackage>().Single().EClassifiers[0].EAnnotations[0].Contents;

            Assert.Multiple(() =>
            {
                Assert.That(b.ESuperTypes.Single(), Is.SameAs(contents[2]));
                Assert.That(reference.EType, Is.SameAs(contents[2]));
                Assert.That(reference.EOpposite, Is.SameAs(contents[1]));
                Assert.That(b.EOperations.Single().EGenericType!.ETypeParameter, Is.SameAs(((EOperation)contents[0]).ETypeParameters.Single()));
            });
        }

        [TestCase("55 a%b", "%55%20a%25b%")]
        [TestCase("42", "%42%")]
        [TestCase("a/b.1", "%a%2Fb.1%")]
        [TestCase("", "%%")]
        public void Verify_that_an_annotation_is_found_with_every_source(string source, string segment)
        {
            var package = this.Load(
                "m.ecore",
                $"""
                <eAnnotations source="{source}"><contents xsi:type="ecore:EClass" name="C"/></eAnnotations>
                <eAnnotations source="refs" references="#//{segment} #//{segment}/C"/>
                """);

            Assert.That(package.EAnnotations[1].References, Is.EqualTo(new EObject[] { package.EAnnotations[0], package.EAnnotations[0].Contents[0] }));
        }

        [Test]
        public void Verify_that_contents_and_details_are_found_by_their_xmi_id()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d"><details xmi:id="_e" key="k"/><contents xsi:type="ecore:EClass" xmi:id="_c" name="C"/></eAnnotations>
                <eAnnotations source="refs" references="#_c #_e"/>
                """);

            Assert.That(package.EAnnotations[1].References.Select(Describe), Is.EqualTo(new[] { "EClass C", "EStringToStringMapEntry k" }));
        }

        [Test]
        public void Verify_that_a_detail_without_a_key_is_counted_in_a_position()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d"><details value="no key"/><details key="k"/></eAnnotations>
                <eAnnotations source="refs" references="#//%d%/@details.1"/>
                """);

            Assert.That(package.EAnnotations[1].References.Select(Describe), Is.EqualTo(new[] { "EStringToStringMapEntry k" }));
        }

        [Test]
        public void Verify_that_the_packages_of_a_class_inside_an_annotation_stop_at_the_annotation()
        {
            var package = this.Load("m.ecore", Classifiers);
            var inside = (EPackage)package.EClassifiers[0].EAnnotations[0].Contents[10];

            Assert.That(inside.ESubPackages[0].EClassifiers[0].EPackageTree, Is.EqualTo(new[] { inside, inside.ESubPackages[0] }));
        }

        [Test]
        public void Verify_that_a_type_parameter_a_generic_type_and_a_detail_can_be_moved_into_an_annotation()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eClassifiers xsi:type="ecore:EClass" name="A"><eTypeParameters name="T"/><eGenericSuperTypes eClassifier="#//B"/></eClassifiers>
                <eClassifiers xsi:type="ecore:EClass" name="B"/>
                <eAnnotations source="d"><details key="k" value="v"/><details key="l" value="w"/><details value="no key"/></eAnnotations>
                <eAnnotations source="refs" references="#//%d%/@details.0 #//%d%/@details.2"/>
                <eAnnotations source="target"/>
                """);

            var a = (EClass)package.EClassifiers[0];
            var moved = new[] { a.ETypeParameters[0], a.EGenericSuperTypes[0], package.EAnnotations[1].References[0], package.EAnnotations[1].References[1] };
            var target = package.EAnnotations[2];

            target.Contents.AddRange(moved);

            Assert.Multiple(() =>
            {
                Assert.That(target.Contents, Is.EqualTo(moved));
                Assert.That(moved.Select(x => x.EContainer), Is.All.SameAs(target));
                Assert.That(a.ETypeParameters, Is.Empty);
                Assert.That(a.EGenericSuperTypes, Is.Empty);
                Assert.That(package.EAnnotations[0].Details.Keys, Is.EqualTo(new[] { "l" }));
                Assert.That(package.EResource.GetEObject("m.ecore#//%d%/@details.0"), Is.TypeOf<EStringToStringMapEntry>().With.Property("Key").EqualTo("l"));
            });
        }

        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="notxml.ecore#//X"/>""", "notxml.ecore")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="badreference.ecore#//X"/>""", "badreference.ecore#//Nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eOpposite="badvalue.ecore#//X/y"/>""", "malformed integer")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="refersback.ecore#//X"/>""", "refersback.ecore#//Nope")]
        [TestCase("""<contents xsi:type="ecore:EReference" name="x" eType="http://a:b/c.ecore#//X"/>""", "http://a:b/c.ecore")]
        [TestCase("""<contents xsi:type="ecore:EAnnotation" source="x" references="notxml.ecore#//X"/>""", "notxml.ecore")]
        [TestCase("""<eAnnotations source="x" references="notxml.ecore#//X"/>""", "notxml.ecore")]
        public void Verify_that_a_file_that_can_not_be_loaded_does_not_stop_the_load_when_only_an_annotation_refers_to_it(string annotated, string expected)
        {
            this.WriteFilesThatCanNotBeLoaded();
            this.WriteFile("good.ecore", """<eClassifiers xsi:type="ecore:EClass" name="Good"/>""");

            var package = this.Load(
                "m.ecore",
                $"""
                <eClassifiers xsi:type="ecore:EClass" name="Before" eSuperTypes="good.ecore#//Good"/>
                <eAnnotations source="s">{annotated}</eAnnotations>
                <eAnnotations source="last" references="#//Before good.ecore#//Good"/>
                """);

            var before = (EClass)package.EClassifiers.Single();

            Assert.Multiple(() =>
            {
                Assert.That(package.EResource.IsLoaded(), Is.True);
                Assert.That(package.EResource.GetEObject("m.ecore#//Before"), Is.SameAs(before));
                Assert.That(before.ESuperTypes.Single().EPackage.EClassifiers.Single().Name, Is.EqualTo("Good"));
                Assert.That(package.EAnnotations[1].References, Is.EqualTo(new EObject[] { before, before.ESuperTypes.Single() }));
                Assert.That(package.EResource.Errors.Single().Message, Does.StartWith("The reference '").And.Contain("could not be resolved").And.Contain(expected));
            });
        }

        [TestCase("""<eClassifiers xsi:type="ecore:EClass" name="A"><eStructuralFeatures xsi:type="ecore:EReference" name="x" eType="notxml.ecore#//X"/></eClassifiers>""")]
        [TestCase("""<eClassifiers xsi:type="ecore:EClass" name="A" eSuperTypes="notxml.ecore#//X"/>""")]
        public void Verify_that_a_file_that_can_not_be_loaded_stops_the_load_when_the_model_refers_to_it(string classifier)
        {
            this.WriteFilesThatCanNotBeLoaded();

            Assert.That(() => this.Load("m.ecore", classifier), Throws.TypeOf<XmlException>());
        }

        [Test]
        public void Verify_that_a_file_that_can_not_be_loaded_is_tried_once_for_each_load()
        {
            this.WriteFilesThatCanNotBeLoaded();

            var resource = this.CreateResource(
                "m.ecore",
                """
                <eAnnotations source="s">
                  <contents xsi:type="ecore:EReference" name="x" eType="badreference.ecore#//X"/>
                  <contents xsi:type="ecore:EReference" name="y" eType="badreference.ecore#//Y"/>
                </eAnnotations>
                """);

            var package = resource.Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(resource.Errors.Count(), Is.EqualTo(2));
                Assert.That(resource.Errors.First().Message, Does.Contain("badreference.ecore#//X").And.Contain("//Nope"));
                Assert.That(resource.Errors.Last().Message, Does.Contain("badreference.ecore#//Y").And.Contain("//Nope"));
                Assert.That(package.EAnnotations.Single().Contents.Cast<EReference>().Select(x => x.EType), Is.All.Null);
            });

            // the failure is not remembered after the load, so a file that is repaired can be used
            this.WriteFile("badreference.ecore", """<eClassifiers xsi:type="ecore:EClass" name="X"/>""");

            Assert.That(resource.GetEObject<EClass>("badreference.ecore#//X").Name, Is.EqualTo("X"));

            resource.UnLoad();
            package = resource.Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(((EReference)package.EAnnotations.Single().Contents[0]).EType!.Name, Is.EqualTo("X"));
                Assert.That(resource.Errors.Single().Message, Does.Contain("badreference.ecore#//Y"));
            });
        }

        [TestCase("""<eClassifiers xsi:type="ecore:EClass" name="X" eSuperTypes="#//E"/><eClassifiers xsi:type="ecore:EEnum" name="E"/>""", "it resolved to 'EEnum'")]
        [TestCase("""<eClassifiers xsi:type="ecore:EClass" name="X" eSuperTypes="notxml.ecore#//Y"/>""", "Unexpected end of file")]
        [TestCase("""<eClassifiers xsi:type="ecore:EClass" name="X" eSuperTypes="#//Nope"/><eAnnotations source="s" references="#//Unrelated"/>""", "//Nope")]
        public void Verify_that_every_reference_to_a_file_that_can_not_be_loaded_has_the_cause(string contents, string expected)
        {
            this.WriteFilesThatCanNotBeLoaded();
            this.WriteFile("failing.ecore", contents);

            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="s">
                  <contents xsi:type="ecore:EReference" name="x" eType="failing.ecore#//X"/>
                  <contents xsi:type="ecore:EReference" name="y" eType="failing.ecore#//X"/>
                </eAnnotations>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(package.EResource.Errors.Count(), Is.EqualTo(2));
                Assert.That(package.EResource.Errors.Select(x => x.Message), Is.All.Contains("'failing.ecore#//X' could not be resolved").And.All.Contains(expected));
                Assert.That(package.EResource.Errors.Select(x => x.Message), Has.None.Contains("Unrelated"));
            });
        }

        [Test]
        public void Verify_that_a_file_that_can_not_be_loaded_stops_the_load_when_an_annotation_refers_to_it_first()
        {
            this.WriteFilesThatCanNotBeLoaded();

            var resource = this.CreateResource(
                "m.ecore",
                """
                <eAnnotations source="s"><eAnnotations source="n" references="notxml.ecore#//X"/></eAnnotations>
                <eClassifiers xsi:type="ecore:EClass" name="A" eSuperTypes="notxml.ecore#//X"/>
                """);

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains("notxml.ecore' could not be loaded").And.Message.Contains("Unexpected end of file"));
                Assert.That(resource.IsLoaded(), Is.False);
            });
        }

        [Test]
        public void Verify_that_a_file_that_was_loaded_by_a_file_that_can_not_be_loaded_is_loaded_again()
        {
            this.WriteFile("badgood.ecore", """<eClassifiers xsi:type="ecore:EClass" name="X" eSuperTypes="good.ecore#//Good #//Nope"/>""");
            this.WriteFile("good.ecore", """<eClassifiers xsi:type="ecore:EClass" name="Good"><eStructuralFeatures xsi:type="ecore:EReference" name="g" eOpposite="m.ecore#//Before/b"/></eClassifiers>""");

            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="s"><eAnnotations source="n" references="badgood.ecore#//X"/></eAnnotations>
                <eClassifiers xsi:type="ecore:EClass" name="Before" eSuperTypes="good.ecore#//Good">
                  <eStructuralFeatures xsi:type="ecore:EReference" name="b" eOpposite="good.ecore#//Good/g"/>
                </eClassifiers>
                """);

            var resources = package.EResource.ResourceSet!.Resources;
            var goodResource = resources.Single(x => x.URI.LocalPath.EndsWith($"{Path.DirectorySeparatorChar}good.ecore", StringComparison.Ordinal));
            var before = (EClass)package.EClassifiers.Single();
            var good = (EClass)((EPackage)goodResource.Contents.Single()).EClassifiers.Single();

            Assert.Multiple(() =>
            {
                Assert.That(resources, Has.Count.EqualTo(3));
                Assert.That(resources.Where(x => !x.IsLoaded()).Select(x => Path.GetFileName(x.URI.LocalPath)), Is.EqualTo(new[] { "badgood.ecore" }));
                Assert.That(before.ESuperTypes.Single(), Is.SameAs(good));
                Assert.That(((EReference)before.EStructuralFeatures[0]).EOpposite, Is.SameAs(good.EStructuralFeatures[0]));
                Assert.That(((EReference)good.EStructuralFeatures[0]).EOpposite, Is.SameAs(before.EStructuralFeatures[0]));
                Assert.That(package.EResource.Errors.Count(), Is.EqualTo(1));
            });
        }

        [Test]
        public void Verify_that_elements_without_a_name_and_annotations_without_a_source_are_counted()
        {
            var package = this.Load(
                "m.ecore",
                """
                <eAnnotations source="d"><contents xsi:type="ecore:EDataType"/><contents xsi:type="ecore:EClass"/></eAnnotations>
                <eAnnotations/>
                <eAnnotations/>
                <eAnnotations source="refs" references="#//%d%/% #//%d%/%.1 #//%%% #//%%%.1"/>
                """);

            var annotations = package.EAnnotations;

            Assert.That(annotations[3].References, Is.EqualTo(new[] { annotations[0].Contents[0], annotations[0].Contents[1], annotations[1], annotations[2] }));
        }

        [TestCase("""<contents xsi:type="ecore:EReference" name="x" lowerBound="a"/>""", "malformed integer value 'a'")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x" abstract="maybe"/>""", "malformed boolean value 'maybe'")]
        public void Verify_that_an_invalid_value_in_the_contents_stops_the_load_with_an_error(string contents, string expected)
        {
            var resource = this.CreateResource("m.ecore", $"""<eAnnotations source="s">{contents}</eAnnotations>""");

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.TypeOf<FormatException>().With.Message.Contains(expected).And.Message.Contains("m.ecore#//%s%/x"));
                Assert.That(resource.Errors.Single().Message, Does.Contain(expected));
            });
        }

        [TestCase("""<contents xsi:type="ecore:EPackage" name="x"><eClassifiers xsi:type="foo:Bar"/></contents>""", "foo:Bar")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x"><eStructuralFeatures xsi:type="foo:Bar"/></contents>""", "foo:Bar")]
        [TestCase("""<contents xsi:type="ecore:EPackage" name="x"><eClassifiers/></contents>""", "The element 'eClassifiers' in 'm.ecore#//%s%/x' has no type")]
        [TestCase("""<contents xsi:type="ecore:EPackage" name="x"><eClassifiers href="o.ecore#//X"/></contents>""", "The element 'eClassifiers' with the href 'o.ecore#//X' in 'm.ecore#//%s%/x' has no type")]
        [TestCase("""<contents xsi:type="ecore:EClass" name="x"><eStructuralFeatures name="f"/></contents>""", "The element 'eStructuralFeatures' with the name 'f' in 'm.ecore#//%s%/x' has no type")]
        [TestCase("""<details key="k"/><details key="k" value="v"/>""", "The annotation 'm.ecore#//%s%' has more than one detail with the key 'k'.")]
        public void Verify_that_an_invalid_element_stops_the_load_with_an_error(string contents, string expected)
        {
            var resource = this.CreateResource("m.ecore", $"""<eAnnotations source="s">{contents}</eAnnotations>""");

            Assert.Multiple(() =>
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException.With.Message.Contains(expected));
                Assert.That(resource.Errors.Single().Message, Does.Contain(expected));
            });
        }

        [Test]
        public void Verify_that_a_reference_to_a_generic_type_is_resolved()
        {
            const string Model =
                """
                <eClassifiers xsi:type="ecore:EClass" name="B"><eTypeParameters name="T"/></eClassifiers>
                <eAnnotations source="d">
                  <contents xsi:type="ecore:EReference" name="x">
                    <eGenericType eClassifier="#//B">
                      <eTypeArguments><eUpperBound eClassifier="#//B"/></eTypeArguments>
                      <eTypeArguments><eLowerBound eClassifier="#//B"/></eTypeArguments>
                    </eGenericType>
                  </contents>
                </eAnnotations>
                """;

            var package = this.Load(
                "m.ecore",
                Model +
                """
                <eAnnotations source="refs" references="#//%d%/x/@eGenericType #//%d%/x/@eGenericType/@eTypeArguments.1 #//%d%/x/@eGenericType/@eTypeArguments.0/@eUpperBound #//%d%/@contents.0/@eGenericType/@eTypeArguments.1/@eLowerBound"/>
                <eAnnotations source="wrong" references="#//%d%/x/@eGenericType.0 #//%d%/x/@eUpperBound #//%d%/x/@eGenericType/@eUpperBound #//%d%/x/@eGenericType/@eTypeArguments #//B/@eTypeArguments.0 #//B/@eGenericType #//%d%/x/@eGenericType/@eGenericType"/>
                """);

            var genericType = ((EReference)package.EAnnotations[0].Contents[0]).EGenericType!;

            Assert.Multiple(() =>
            {
                Assert.That(
                    package.EAnnotations[1].References,
                    Is.EqualTo(new[] { genericType, genericType.ETypeArguments[1], genericType.ETypeArguments[0].EUpperBound, genericType.ETypeArguments[1].ELowerBound }));
                Assert.That(package.EAnnotations[2].References, Is.Empty);
                Assert.That(package.EResource.Errors.Count(), Is.EqualTo(7));
            });
        }

        /// <summary>
        /// Writes files that exist, but can't be loaded.
        /// </summary>
        private void WriteFilesThatCanNotBeLoaded()
        {
            File.WriteAllText(Path.Combine(this.directory.FullName, "notxml.ecore"), "<ecore:EPackage");
            this.WriteFile("badreference.ecore", """<eClassifiers xsi:type="ecore:EClass" name="X"/><eClassifiers xsi:type="ecore:EClass" name="Z" eSuperTypes="#//Nope"/>""");
            this.WriteFile("badvalue.ecore", """<eClassifiers xsi:type="ecore:EClass" name="X"><eStructuralFeatures xsi:type="ecore:EReference" name="y" lowerBound="a"/></eClassifiers>""");
            this.WriteFile("refersback.ecore", """<eClassifiers xsi:type="ecore:EClass" name="X" eSuperTypes="m.ecore#//Before good.ecore#//Good #//Nope"/>""");
        }

        /// <summary>
        /// Describes an element with its type and its name, source or key.
        /// </summary>
        /// <param name="element">
        /// The element.
        /// </param>
        /// <returns>
        /// The type and the name, source or key.
        /// </returns>
        private static string Describe(EObject element)
        {
            var name = element switch
            {
                ENamedElement namedElement => namedElement.Name,
                EAnnotation annotation => annotation.Source,
                EStringToStringMapEntry entry => entry.Key,
                _ => null
            };

            return $"{element.GetType().Name} {name}";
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
