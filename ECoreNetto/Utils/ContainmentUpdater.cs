// ------------------------------------------------------------------------------------------------
// <copyright file="ContainmentUpdater.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Utils
{
    using System;

    /// <summary>
    /// The purpose of <see cref="ContainmentUpdater"/> is to remove a contained <see cref="EObject"/>
    /// from its previous container when it is added to a containment property of a <see cref="EObject"/>
    /// </summary>
    internal static class ContainmentUpdater
    {
        /// <summary>
        /// Removes the object from its container
        /// </summary>
        /// <param name="object">
        /// The subject <see cref="EObject"/> that is to be removed from its container
        /// </param>
        internal static void RemoveFromContainer(this EObject @object)
        {
            if (@object == null)
            {
                throw new ArgumentNullException(nameof(@object), "The EObject may not be null");
            }

            if (@object.EContainer == null)
            {
                return;
            }

            if (@object.EContainer is EAnnotation owner)
            {
                RemoveFromContainer(@object, owner);
                return;
            }

            if (@object is EAnnotation annotation)
            {
                RemoveFromContainer(annotation);
                return;
            }

            if (@object is EPackage package)
            {
                RemoveFromContainer(package);
                return;
            }

            if (@object is EClassifier classifier)
            {
                RemoveFromContainer(classifier);
                return;
            }

            if (@object is EParameter parameter)
            {
                RemoveFromContainer(parameter);
                return;
            }

            if (@object is EOperation operation)
            {
                RemoveFromContainer(operation);
                return;
            }

            if (@object is EStructuralFeature structuralFeature)
            {
                RemoveFromContainer(structuralFeature);
                return;
            }

            if (@object is EEnumLiteral enumLiteral)
            {
                RemoveFromContainer(enumLiteral);
                return;
            }

            if (@object is ETypeParameter typeParameter)
            {
                RemoveFromContainer(typeParameter);
                return;
            }

            if (@object is EGenericType genericType)
            {
                RemoveFromContainer(genericType);
                return;
            }

            throw new ArgumentException($"The subclass is not supported {@object.GetType()}");
        }

        /// <summary>
        /// removes an <see cref="EObject"/> from the <see cref="EAnnotation"/> that contains it
        /// </summary>
        /// <param name="object">
        /// the subject <see cref="EObject"/>
        /// </param>
        /// <param name="container">
        /// the <see cref="EAnnotation"/>
        /// </param>
        private static void RemoveFromContainer(EObject @object, EAnnotation container)
        {
            if (container.Contents.Remove(@object))
            {
                return;
            }

            if (@object is EAnnotation annotation)
            {
                container.EAnnotations.Remove(annotation);
            }

            if (@object is EStringToStringMapEntry entry)
            {
                container.RemoveDetail(entry);
            }
        }

        /// <summary>
        /// removes the <see cref="ETypeParameter"/> from its container, an <see cref="EClassifier"/> or an <see cref="EOperation"/>
        /// </summary>
        /// <param name="typeParameter">
        /// the subject <see cref="ETypeParameter"/>
        /// </param>
        private static void RemoveFromContainer(ETypeParameter typeParameter)
        {
            if (typeParameter.EContainer is EOperation operation)
            {
                operation.ETypeParameters.Remove(typeParameter);
            }
            else
            {
                ((EClassifier)typeParameter.EContainer!).ETypeParameters.Remove(typeParameter);
            }
        }

        /// <summary>
        /// removes the <see cref="EGenericType"/> from its container, that can have it in a list or in a property
        /// </summary>
        /// <param name="genericType">
        /// the subject <see cref="EGenericType"/>
        /// </param>
        private static void RemoveFromContainer(EGenericType genericType)
        {
            switch (genericType.EContainer)
            {
                case EClass eClass:
                    eClass.EGenericSuperTypes.Remove(genericType);
                    break;
                case ETypeParameter typeParameter:
                    typeParameter.EBounds.Remove(genericType);
                    break;
                case EOperation operation when operation.EGenericExceptions.Remove(genericType):
                    break;
                case ETypedElement typedElement when typedElement.EGenericType == genericType:
                    typedElement.EGenericType = null;
                    break;
                case EGenericType container when container.EUpperBound == genericType:
                    container.EUpperBound = null;
                    break;
                case EGenericType container when container.ELowerBound == genericType:
                    container.ELowerBound = null;
                    break;
                case EGenericType container:
                    container.ETypeArguments.Remove(genericType);
                    break;
            }
        }

        /// <summary>
        /// removes the <see cref="EAnnotation"/> from its container <see cref="EModelElement"/>
        /// </summary>
        /// <param name="annotation">
        /// the subject <see cref="EAnnotation"/>
        /// </param>
        private static void RemoveFromContainer(EAnnotation annotation)
        {
            var container = (EModelElement)annotation.EContainer!;
            container.EAnnotations.Remove(annotation);
        }

        /// <summary>
        /// removes the <see cref="EPackage"/> from its container <see cref="EPackage"/>
        /// </summary>
        /// <param name="package">
        /// the subject <see cref="EPackage"/>
        /// </param>
        private static void RemoveFromContainer(EPackage package)
        {
            var container = (EPackage)package.EContainer!;
            container.ESubPackages.Remove(package);
        }

        /// <summary>
        /// removes the <see cref="EClassifier"/> from its container <see cref="EPackage"/>
        /// </summary>
        /// <param name="classifier">
        /// the subject <see cref="EClassifier"/>
        /// </param>
        private static void RemoveFromContainer(EClassifier classifier)
        {
            var container = (EPackage)classifier.EContainer!;
            container.EClassifiers.Remove(classifier);
        }

        /// <summary>
        /// removes the <see cref="EParameter"/> from its container <see cref="EOperation"/>
        /// </summary>
        /// <param name="parameter">
        /// the subject <see cref="EParameter"/>
        /// </param>
        private static void RemoveFromContainer(EParameter parameter)
        {
            var container = (EOperation)parameter.EContainer!;
            container.EParameters.Remove(parameter);
        }

        /// <summary>
        /// removes the <see cref="EOperation"/> from its container <see cref="EClass"/>
        /// </summary>
        /// <param name="operation">
        /// the subject <see cref="EOperation"/>
        /// </param>
        private static void RemoveFromContainer(EOperation operation)
        {
            var container = (EClass)operation.EContainer!;
            container.EOperations.Remove(operation);
        }

        /// <summary>
        /// removes the <see cref="EStructuralFeature"/> from its container <see cref="EClass"/>
        /// </summary>
        /// <param name="structuralFeature">
        /// the subject <see cref="EStructuralFeature"/>
        /// </param>
        private static void RemoveFromContainer(EStructuralFeature structuralFeature)
        {
            var container = (EClass)structuralFeature.EContainer!;
            container.EStructuralFeatures.Remove(structuralFeature);
        }

        /// <summary>
        /// removes the <see cref="EEnumLiteral"/> from its container <see cref="EEnum"/>
        /// </summary>
        /// <param name="enumLiteral">
        /// the subject <see cref="EEnum"/>
        /// </param>
        private static void RemoveFromContainer(EEnumLiteral enumLiteral)
        {
            var container = (EEnum)enumLiteral.EContainer!;
            container.ELiterals.Remove(enumLiteral);
        }
    }
}
