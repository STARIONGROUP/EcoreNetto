// ------------------------------------------------------------------------------------------------
// <copyright file="ContainmentUpdaterTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.Utils
{
    using System.Linq;

    using ECoreNetto.Resource;
    using ECoreNetto.Utils;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="ContainmentUpdater"/> class.
    /// </summary>
    [TestFixture]
    public class ContainmentUpdaterTestFixture
    {
        /// <summary>
        /// The <see cref="Resource"/> used to instantiate the <see cref="EObject"/>s under test
        /// </summary>
        private Resource resource = null!;

        [SetUp]
        public void SetUp()
        {
            this.resource = new Resource();
        }

        [Test]
        public void Verify_that_RemoveFromContainer_throws_when_object_is_null()
        {
            EObject? @object = null;

            Assert.That(() => @object!.RemoveFromContainer(), Throws.ArgumentNullException);
        }

        [Test]
        public void Verify_that_RemoveFromContainer_is_a_noop_when_object_has_no_container()
        {
            var eClass = new EClass(this.resource) { Name = "Orphan" };

            Assert.Multiple(() =>
            {
                Assert.That(eClass.EContainer, Is.Null);
                Assert.That(() => eClass.RemoveFromContainer(), Throws.Nothing);
            });
        }

        [Test]
        public void Verify_that_an_EAnnotation_is_removed_from_its_container()
        {
            var eClass = new EClass(this.resource) { Name = "WithAnnotation" };
            var annotation = new EAnnotation(this.resource);
            eClass.EAnnotations.Add(annotation);

            annotation.RemoveFromContainer();

            Assert.That(eClass.EAnnotations, Does.Not.Contain(annotation));
        }

        [Test]
        public void Verify_that_a_sub_EPackage_is_removed_from_its_container()
        {
            var parent = new EPackage(this.resource) { Name = "Parent" };
            var child = new EPackage(this.resource) { Name = "Child" };
            parent.ESubPackages.Add(child);

            child.RemoveFromContainer();

            Assert.That(parent.ESubPackages, Does.Not.Contain(child));
        }

        [Test]
        public void Verify_that_an_EClassifier_is_removed_from_its_container()
        {
            var package = new EPackage(this.resource) { Name = "Pkg" };
            var eClass = new EClass(this.resource) { Name = "SomeClass" };
            package.EClassifiers.Add(eClass);

            eClass.RemoveFromContainer();

            Assert.That(package.EClassifiers, Does.Not.Contain(eClass));
        }

        [Test]
        public void Verify_that_an_EParameter_is_removed_from_its_container()
        {
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            var parameter = new EParameter(this.resource) { Name = "arg" };
            operation.EParameters.Add(parameter);

            parameter.RemoveFromContainer();

            Assert.That(operation.EParameters, Does.Not.Contain(parameter));
        }

        [Test]
        public void Verify_that_an_EOperation_is_removed_from_its_container()
        {
            var eClass = new EClass(this.resource) { Name = "Owner" };
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            eClass.EOperations.Add(operation);

            operation.RemoveFromContainer();

            Assert.That(eClass.EOperations, Does.Not.Contain(operation));
        }

        [Test]
        public void Verify_that_an_EStructuralFeature_is_removed_from_its_container()
        {
            var eClass = new EClass(this.resource) { Name = "Owner" };
            var attribute = new EAttribute(this.resource) { Name = "name" };
            eClass.EStructuralFeatures.Add(attribute);

            attribute.RemoveFromContainer();

            Assert.That(eClass.EStructuralFeatures, Does.Not.Contain(attribute));
        }

        [Test]
        public void Verify_that_an_EEnumLiteral_is_removed_from_its_container()
        {
            var eEnum = new EEnum(this.resource) { Name = "Color" };
            var literal = new EEnumLiteral(this.resource) { Name = "Red" };
            eEnum.ELiterals.Add(literal);

            literal.RemoveFromContainer();

            Assert.That(eEnum.ELiterals, Does.Not.Contain(literal));
        }

        [Test]
        public void Verify_that_adding_to_a_container_moves_the_object_from_its_previous_container()
        {
            var packageA = new EPackage(this.resource) { Name = "A" };
            var packageB = new EPackage(this.resource) { Name = "B" };
            var eClass = new EClass(this.resource) { Name = "Movable" };

            packageA.EClassifiers.Add(eClass);
            packageB.EClassifiers.Add(eClass);

            Assert.Multiple(() =>
            {
                Assert.That(packageA.EClassifiers, Does.Not.Contain(eClass));
                Assert.That(packageB.EClassifiers, Does.Contain(eClass));
                Assert.That(eClass.EContainer, Is.SameAs(packageB));
            });
        }

        [Test]
        public void Verify_that_an_EEnumLiteral_can_be_reparented_between_enums()
        {
            var enumA = new EEnum(this.resource) { Name = "EnumA" };
            var enumB = new EEnum(this.resource) { Name = "EnumB" };
            var literal = new EEnumLiteral(this.resource) { Name = "Literal" };

            enumA.ELiterals.Add(literal);

            // re-parenting triggers ContainmentUpdater.RemoveFromContainer for an EEnumLiteral
            // that already has a container; this must not throw (regression guard).
            Assert.That(() => enumB.ELiterals.Add(literal), Throws.Nothing);

            Assert.Multiple(() =>
            {
                Assert.That(enumA.ELiterals, Does.Not.Contain(literal));
                Assert.That(enumB.ELiterals, Does.Contain(literal));
                Assert.That(literal.EContainer, Is.SameAs(enumB));
            });
        }

        [Test]
        public void Verify_that_AddRange_moves_the_objects_from_their_previous_container()
        {
            var classA = new EClass(this.resource) { Name = "A" };
            var classB = new EClass(this.resource) { Name = "B" };
            var first = new EAttribute(this.resource) { Name = "first" };
            var second = new EAttribute(this.resource) { Name = "second" };
            classA.EStructuralFeatures.AddRange(new[] { first, second });

            // the list that is added gets empty while its objects are moved
            classB.EStructuralFeatures.AddRange(classA.EStructuralFeatures);

            Assert.Multiple(() =>
            {
                Assert.That(classA.EStructuralFeatures, Is.Empty);
                Assert.That(classB.EStructuralFeatures, Is.EqualTo(new[] { first, second }));
                Assert.That(first.EContainer, Is.SameAs(classB));
                Assert.That(() => classB.EStructuralFeatures.AddRange(null!), Throws.ArgumentNullException);
            });
        }

        [Test]
        public void Verify_that_an_object_that_is_set_at_its_own_position_stays_in_the_list([Values(0, 1)] int index)
        {
            var eClass = new EClass(this.resource) { Name = "Generic" };
            var first = new ETypeParameter(this.resource) { Name = "S" };
            var second = new ETypeParameter(this.resource) { Name = "T" };
            eClass.ETypeParameters.Add(first);
            eClass.ETypeParameters.Add(second);

            var package = new EPackage(this.resource) { Name = "Pkg" };
            var otherClass = new EClass(this.resource) { Name = "Other" };
            package.EClassifiers.Add(eClass);
            package.EClassifiers.Add(otherClass);

            eClass.ETypeParameters[index] = eClass.ETypeParameters[index];
            package.EClassifiers[index] = package.EClassifiers[index];

            Assert.Multiple(() =>
            {
                Assert.That(eClass.ETypeParameters, Is.EqualTo(new[] { first, second }));
                Assert.That(eClass.ETypeParameters.Select(x => x.EContainer), Is.All.SameAs(eClass));
                Assert.That(package.EClassifiers, Is.EqualTo(new[] { eClass, otherClass }));
                Assert.That(package.EClassifiers.Select(x => x.EContainer), Is.All.SameAs(package));
            });
        }

        [Test]
        public void Verify_that_an_object_that_is_set_at_a_position_replaces_the_object_and_leaves_its_previous_container()
        {
            var eClass = new EClass(this.resource) { Name = "Generic" };
            var otherClass = new EClass(this.resource) { Name = "Other" };
            var first = new ETypeParameter(this.resource) { Name = "S" };
            var second = new ETypeParameter(this.resource) { Name = "T" };
            var moved = new ETypeParameter(this.resource) { Name = "U" };
            eClass.ETypeParameters.Add(first);
            eClass.ETypeParameters.Add(second);
            otherClass.ETypeParameters.Add(moved);

            eClass.ETypeParameters[0] = moved;

            Assert.Multiple(() =>
            {
                Assert.That(eClass.ETypeParameters, Is.EqualTo(new[] { moved, second }));
                Assert.That(moved.EContainer, Is.SameAs(eClass));
                Assert.That(otherClass.ETypeParameters, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_an_object_can_not_be_set_at_an_invalid_position_or_at_a_second_position()
        {
            var eClass = new EClass(this.resource) { Name = "Generic" };
            var first = new ETypeParameter(this.resource) { Name = "S" };
            var second = new ETypeParameter(this.resource) { Name = "T" };
            eClass.ETypeParameters.Add(first);
            eClass.ETypeParameters.Add(second);

            Assert.Multiple(() =>
            {
                Assert.That(() => eClass.ETypeParameters[1] = first, Throws.InvalidOperationException);
                Assert.That(() => eClass.ETypeParameters[0] = null!, Throws.ArgumentNullException);
                Assert.That(() => eClass.ETypeParameters[-1] = first, Throws.InstanceOf<System.ArgumentOutOfRangeException>());
                Assert.That(() => eClass.ETypeParameters[2] = first, Throws.InstanceOf<System.ArgumentOutOfRangeException>());
                Assert.That(eClass.ETypeParameters, Is.EqualTo(new[] { first, second }));
            });
        }

        [Test]
        public void Verify_that_an_ETypeParameter_is_moved_from_a_class_to_an_operation_and_back()
        {
            var eClass = new EClass(this.resource) { Name = "Owner" };
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            var typeParameter = new ETypeParameter(this.resource) { Name = "T" };
            eClass.ETypeParameters.Add(typeParameter);

            operation.ETypeParameters.Add(typeParameter);

            Assert.Multiple(() =>
            {
                Assert.That(eClass.ETypeParameters, Is.Empty);
                Assert.That(operation.ETypeParameters, Does.Contain(typeParameter));
            });

            eClass.ETypeParameters.Add(typeParameter);

            Assert.Multiple(() =>
            {
                Assert.That(operation.ETypeParameters, Is.Empty);
                Assert.That(eClass.ETypeParameters, Does.Contain(typeParameter));
            });
        }

        [Test]
        public void Verify_that_an_EGenericType_is_removed_from_each_container_that_has_it_in_a_list()
        {
            var eClass = new EClass(this.resource) { Name = "Owner" };
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            var typeParameter = new ETypeParameter(this.resource) { Name = "T" };
            var parent = new EGenericType(this.resource);
            var genericType = new EGenericType(this.resource);
            var lists = new[] { eClass.EGenericSuperTypes, operation.EGenericExceptions, typeParameter.EBounds, parent.ETypeArguments };

            foreach (var list in lists.Append(lists[0]))
            {
                list.Add(genericType);

                Assert.That(lists.Where(x => x.Contains(genericType)), Is.EqualTo(new[] { list }));
            }
        }

        [Test]
        public void Verify_that_an_EGenericType_is_removed_from_each_container_that_has_it_in_a_property()
        {
            var attribute = new EAttribute(this.resource) { Name = "a" };
            var parent = new EGenericType(this.resource);
            attribute.EGenericType = new EGenericType(this.resource) { EContainer = attribute };
            parent.EUpperBound = new EGenericType(this.resource) { EContainer = parent };
            parent.ELowerBound = new EGenericType(this.resource) { EContainer = parent };

            attribute.EGenericType.RemoveFromContainer();
            parent.ELowerBound.RemoveFromContainer();

            Assert.Multiple(() =>
            {
                Assert.That(attribute.EGenericType, Is.Null);
                Assert.That(parent.ELowerBound, Is.Null);
                Assert.That(parent.EUpperBound, Is.Not.Null);
            });

            parent.EUpperBound!.RemoveFromContainer();

            Assert.That(parent.EUpperBound, Is.Null);
        }

        [Test]
        public void Verify_that_the_EGenericType_of_an_EOperation_is_removed_when_it_is_moved()
        {
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            var exception = new EGenericType(this.resource);
            var returnType = new EGenericType(this.resource) { EContainer = operation };
            var other = new EGenericType(this.resource);
            operation.EGenericExceptions.Add(exception);
            operation.EGenericType = returnType;

            other.ETypeArguments.Add(returnType);

            Assert.Multiple(() =>
            {
                Assert.That(operation.EGenericType, Is.Null);
                Assert.That(operation.EGenericExceptions, Is.EqualTo(new[] { exception }));
                Assert.That(other.ETypeArguments, Is.EqualTo(new[] { returnType }));
            });
        }

        [Test]
        public void Verify_that_moving_an_exception_that_was_cleared_keeps_the_EGenericType_of_the_EOperation()
        {
            var operation = new EOperation(this.resource) { Name = "DoWork" };
            var otherOperation = new EOperation(this.resource) { Name = "Other" };
            var exception = new EGenericType(this.resource);
            var returnType = new EGenericType(this.resource) { EContainer = operation };
            operation.EGenericType = returnType;
            operation.EGenericExceptions.Add(exception);
            operation.EGenericExceptions.Clear();

            otherOperation.EGenericExceptions.Add(exception);

            Assert.Multiple(() =>
            {
                Assert.That(operation.EGenericType, Is.SameAs(returnType));
                Assert.That(otherOperation.EGenericExceptions, Is.EqualTo(new[] { exception }));
            });
        }

        [Test]
        public void Verify_that_RemoveFromContainer_throws_for_an_unsupported_type()
        {
            var package = new EPackage(this.resource) { Name = "Pkg" };

            // EFactory derives from EModelElement and is not handled by RemoveFromContainer
            var factory = new EFactory(this.resource) { EContainer = package };

            Assert.That(
                () => factory.RemoveFromContainer(),
                Throws.ArgumentException.With.Message.Contains(typeof(EFactory).ToString()));
        }
    }
}
