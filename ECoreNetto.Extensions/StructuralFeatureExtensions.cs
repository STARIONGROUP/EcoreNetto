// ------------------------------------------------------------------------------------------------
// <copyright file="StructuralFeatureExtensions.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions
{
    using System;
    using System.Globalization;

    /// <summary>
    /// Extension methods for <see cref="EStructuralFeature"/> class
    /// </summary>
    public static class StructuralFeatureExtensions
    {
        /// <summary>
        /// Queries whether the type of the <see cref="EStructuralFeature"/> is an <see cref="EEnum"/>
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true of the type is a <see cref="EEnum"/>, false if not
        /// </returns>
        public static bool QueryIsEnum(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            if (eStructuralFeature is EAttribute eAttribute)
            {
                return eAttribute.EType is EEnum;
            }

            return false;
        }

        /// <summary>
        /// Queries the <see cref="EClass"/> that represents the Type of the feature.
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// An instance of <see cref="EClass"/> when the <see cref="EStructuralFeature"/> is
        /// an <see cref="EReference"/>, null in case it is not.
        /// </returns>
        public static EClass? QueryClass(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            return eStructuralFeature is EReference { EType: EClass eClass } ? eClass : null;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is Enumerable
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true if <see cref="ETypedElement.Many"/> is true, false if not
        /// </returns>
        public static bool QueryIsEnumerable(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            return eStructuralFeature.Many;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is an <see cref="EAttribute"/> or not
        /// </summary>
        /// <param name="structuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true when the <paramref name="structuralFeature"/> is an instance of <see cref="EAttribute"/>, false if not.
        /// </returns>
        public static bool QueryIsAttribute(this EStructuralFeature structuralFeature)
        {
            if (structuralFeature == null)
            {
                throw new ArgumentNullException(nameof(structuralFeature));
            }

            return structuralFeature is EAttribute;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is an <see cref="EReference"/> or not
        /// </summary>
        /// <param name="structuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true when the <paramref name="structuralFeature"/> is an instance of <see cref="EReference"/>, false if not.
        /// </returns>
        public static bool QueryIsReference(this EStructuralFeature structuralFeature)
        {
            if (structuralFeature == null)
            {
                throw new ArgumentNullException(nameof(structuralFeature));
            }

            return structuralFeature is EReference;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is of type containment (which may only be the case
        /// for an <see cref="EReference"/>, not for an <see cref="EAttribute"/>)
        /// </summary>
        /// <param name="structuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// True when it is, false when not
        /// </returns>
        public static bool QueryIsContainment(this EStructuralFeature structuralFeature)
        {
            if (structuralFeature == null)
            {
                throw new ArgumentNullException(nameof(structuralFeature));
            }

            if (structuralFeature is EReference reference)
            {
                return reference.IsContainment;
            }

            return false;
        }

        /// <summary>
        /// Queries whether the EStructuralFeature.Name is equal to the name of the containing <see cref="EClass"/>
        /// </summary>
        /// <param name="structuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <param name="class">
        /// The containing <see cref="EClass"/>
        /// </param>
        /// <returns>
        /// true when the <paramref name="structuralFeature"/> name equals the name of the containing <see cref="EClass"/>, false if not.
        /// </returns>
        public static bool QueryStructuralFeatureNameEqualsEnclosingType(this EStructuralFeature structuralFeature, EClass @class)
        {
            if (structuralFeature == null)
            {
                throw new ArgumentNullException(nameof(structuralFeature));
            }

            if (@class == null)
            {
                throw new ArgumentNullException(nameof(@class));
            }

            if (structuralFeature.Name.ToLower(CultureInfo.InvariantCulture) == @class.Name.ToLower(CultureInfo.InvariantCulture))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is has a default value
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true when the <see cref="EStructuralFeature.DefaultValueLiteral"/> contains a value
        /// </returns>
        public static bool QueryHasDefaultValue(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            return !string.IsNullOrEmpty(eStructuralFeature.DefaultValueLiteral);
        }

        /// <summary>
        /// Queries the type-name of the <see cref="EStructuralFeature"/>
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// the name of the type, the name of the type parameter when that is the type, such as <c>T</c>, or null when the
        /// <see cref="EStructuralFeature"/> has no type
        /// </returns>
        public static string? QueryTypeName(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            if (eStructuralFeature.EType != null)
            {
                return eStructuralFeature.EType.Name;
            }

            var genericType = eStructuralFeature.EGenericType;

            if (genericType != null && genericType.ETypeParameter != null)
            {
                return genericType.ETypeParameter.Name;
            }

            return null;
        }

        /// <summary>
        /// Queries whether the <see cref="EStructuralFeature"/> is nullable
        /// </summary>
        /// <param name="eStructuralFeature">
        /// The subject <see cref="EStructuralFeature"/>
        /// </param>
        /// <returns>
        /// true if EStructuralFeature.LowerBound = 0 and the <see cref="EStructuralFeature"/> is not Enumerable, false if not
        /// </returns>
        public static bool QueryIsNullable(this EStructuralFeature eStructuralFeature)
        {
            if (eStructuralFeature == null)
            {
                throw new ArgumentNullException(nameof(eStructuralFeature));
            }

            return eStructuralFeature.LowerBound == 0 && !eStructuralFeature.QueryIsEnumerable();
        }
    }
}
