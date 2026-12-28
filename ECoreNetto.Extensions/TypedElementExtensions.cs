// ------------------------------------------------------------------------------------------------
// <copyright file="TypedElementExtensions.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions
{
    using System;

    /// <summary>
    /// Extension methods for the <see cref="ETypedElement"/> class
    /// </summary>
    public static class TypedElementExtensions
    {
        /// <summary>
        /// Queries the name of the C# type of an <see cref="ETypedElement"/>, such as a feature, a parameter or an operation
        /// </summary>
        /// <param name="typedElement">
        /// The subject <see cref="ETypedElement"/>
        /// </param>
        /// <returns>
        /// The C# type of the type, see <see cref="ClassifierExtensions.QueryCSharpTypeName(EClassifier)"/>, or the name of the type
        /// parameter when that is the type, such as <c>T</c>. Without a type, <c>void</c> for an <see cref="EOperation"/> and
        /// <c>object</c> for the other elements.
        /// </returns>
        /// <remarks>
        /// The result does not say whether a value is nullable or a list, because that depends on the bounds.
        /// </remarks>
        public static string QueryCSharpTypeName(this ETypedElement typedElement)
        {
            if (typedElement == null)
            {
                throw new ArgumentNullException(nameof(typedElement));
            }

            if (typedElement.EType != null)
            {
                return typedElement.EType.QueryCSharpTypeName();
            }

            var genericType = typedElement.EGenericType;

            if (genericType != null && genericType.ETypeParameter != null)
            {
                return genericType.ETypeParameter.Name;
            }

            if (typedElement is EOperation)
            {
                return "void";
            }

            return "object";
        }
    }
}
