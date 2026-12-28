// ------------------------------------------------------------------------------------------------
// <copyright file="EParameter.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using ECoreNetto.Utils;

    using Microsoft.Extensions.Logging;

    /// <summary>
    /// The ECore parameter class.
    /// </summary>
    public class EParameter : ETypedElement
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EParameter"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EParameter(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
        }

        /// <summary>
        /// Gets the containing <see cref="EOperation"/>
        /// </summary>
        /// <remarks>
        /// This is null when this element is in the <see cref="EAnnotation.Contents"/> of an <see cref="EAnnotation"/>
        /// </remarks>
        public EOperation EOperation => (this.EContainer as EOperation)!;

        /// <summary>
        /// Build the EModelElement.Identifier property
        /// </summary>
        /// <returns>
        /// The identifier
        /// </returns>
        protected override string BuildIdentifier()
        {
            return this.BuildPathKey().ToString();
        }

        /// <summary>
        /// Builds the <see cref="IdentifierKey"/> while this element is read. Its text is the same as that of <see cref="BuildIdentifier"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        internal override IdentifierKey BuildIdentifierKey()
        {
            return this.BuildPathKey();
        }
    }
}
