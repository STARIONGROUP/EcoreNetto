// ------------------------------------------------------------------------------------------------
// <copyright file="TypeNameHelper.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.HandleBars
{
    using System.Linq;

    using ECoreNetto;
    using ECoreNetto.Extensions;

    using HandlebarsDotNet;

    /// <summary>
    /// A handlebars helper for the names of C# types
    /// </summary>
    public static class TypeNameHelper
    {
        /// <summary>
        /// Registers the <see cref="TypeNameHelper"/>
        /// </summary>
        /// <param name="handlebars">
        /// The <see cref="IHandlebars"/> context with which the helper needs to be registered
        /// </param>
        /// <remarks>
        /// The helper returns the name and does not write it, so that the template decides whether it is escaped: use
        /// <c>{{CSharp.TypeName x}}</c> in HTML and <c>{{{CSharp.TypeName x}}}</c> in code.
        /// </remarks>
        public static void RegisterTypeNameHelper(this IHandlebars handlebars)
        {
            handlebars.RegisterHelper("CSharp.TypeName", (_, arguments) =>
            {
                if (arguments.Length != 1)
                {
                    throw new HandlebarsException("{{CSharp.TypeName}} helper must have exactly one argument");
                }

                var argument = arguments.Single();

                if (argument is EClassifier classifier)
                {
                    return classifier.QueryCSharpTypeName();
                }

                if (argument is ETypedElement typedElement)
                {
                    return typedElement.QueryCSharpTypeName();
                }

                throw new HandlebarsException("{{CSharp.TypeName}} the argument must be an EClassifier or an ETypedElement");
            });
        }
    }
}
