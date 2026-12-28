// ------------------------------------------------------------------------------------------------
// <copyright file="ENamedElement.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using System;
    using System.Linq;
    using System.Xml;

    using ECoreNetto.Utils;

    using Microsoft.Extensions.Logging;

    /// <summary>
    /// The base abstract type for <see cref="EModelElement"/> with a name
    /// </summary>
    public abstract class ENamedElement : EModelElement
    {
        /// <summary>
        /// Backing field for <see cref="Identifier"/>
        /// </summary>
        private string? identifier;

        /// <summary>
        /// The key under which this <see cref="ENamedElement"/> is registered in its <see cref="EObject.EResource"/>, or null when
        /// it is not read from a file
        /// </summary>
        private IdentifierKey? identifierKey;

        /// <summary>
        /// Initializes a new instance of the <see cref="ENamedElement"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected ENamedElement(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource)
        {
        }

        /// <summary>
        /// Gets the name of this <see cref="ENamedElement"/>
        /// </summary>
        public string Name { get; internal set; } = null!;

        /// <summary>
        /// Gets the identifier for this <see cref="ENamedElement"/>
        /// </summary>
        public override string Identifier
        {
            get
            {
                if (this.identifierKey != null)
                {
                    return this.identifierKey.ToString();
                }

                if (string.IsNullOrWhiteSpace(this.identifier))
                {
                    this.identifier = this.BuildIdentifier();
                }

                return this.identifier!;
            }
        }

        /// <summary>
        /// Gets the identifier as an object that only creates its text when it is written to a log
        /// </summary>
        internal override object? LogIdentifier => (object?)this.identifierKey ?? this.Identifier;

        /// <summary>
        /// Process the current node and its children of the current <see cref="XmlNode"/>
        /// </summary>
        /// <param name="element">
        /// The <see cref="XmlNode"/>
        /// </param>
        /// <remarks>
        /// This overrides the base implementation to set the name property
        /// This is required as the name acts like an identifier for the <see cref="EModelElement"/>
        /// </remarks>
        public override void ReadXml(XmlNode element)
        {
            this.SetName(element);

            // Register in the resource cache, disambiguating duplicate identifiers the way EMF does: the
            // first occurrence keeps its identifier; a subsequent sibling that would collide gets a '.N'
            // suffix (e.g. two overloaded operations -> '.../getX' and '.../getX.1'). Ecore permits
            // same-named EOperations, so an unguarded Dictionary.Add would throw and abort the load.
            var baseIdentifier = this.BuildIdentifierKey();
            var uniqueIdentifier = baseIdentifier;

            // the preceding suffixes are in use already, so the search continues after the last one
            this.EResource.DuplicateCounts.TryGetValue(baseIdentifier, out var duplicateCount);

            while (this.EResource.Cache.ContainsKey(uniqueIdentifier))
            {
                duplicateCount++;
                uniqueIdentifier = baseIdentifier.WithSuffix($".{duplicateCount}");
            }

            if (duplicateCount > 0)
            {
                this.EResource.DuplicateCounts[baseIdentifier] = duplicateCount;
            }

            this.identifierKey = uniqueIdentifier;
            this.EResource.Cache.Add(uniqueIdentifier, this);

            base.ReadXml(element);
        }

        /// <summary>
        /// Build the EModelElement.Identifier property
        /// </summary>
        /// <returns>
        /// The identifier
        /// </returns>
        protected abstract string BuildIdentifier();

        /// <summary>
        /// Builds the <see cref="IdentifierKey"/> while this element is read. Its text is the same as that of <see cref="BuildIdentifier"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        internal virtual IdentifierKey BuildIdentifierKey()
        {
            return this.BuildIdentifier();
        }

        /// <summary>
        /// Builds the <see cref="IdentifierKey"/> of the path: the path of the container, followed by the name
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        /// <remarks>
        /// The <see cref="EAnnotation.Contents"/> of an <see cref="EAnnotation"/> can have elements of different kinds with the same
        /// name. These are counted together, as EMF does, so that the number is the same as in a reference.
        /// </remarks>
        private protected IdentifierKey BuildPathKey()
        {
            if (this.EContainer is EAnnotation annotation)
            {
                var path = annotation.QueryIdentifierKey().Append(this.Name);
                var position = annotation.Contents.TakeWhile(x => x != this).OfType<ENamedElement>().Count(x => x.Name == this.Name);

                if (position > 0)
                {
                    path = path.WithSuffix($".{position}");
                }

                return path;
            }

            return ((ENamedElement)this.EContainer!).QueryIdentifierKey().Append(this.Name);
        }

        /// <summary>
        /// Queries the <see cref="IdentifierKey"/> of this <see cref="ENamedElement"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>, also when this <see cref="ENamedElement"/> is not read from a file
        /// </returns>
        internal IdentifierKey QueryIdentifierKey()
        {
            return this.identifierKey ?? this.Identifier;
        }

        /// <summary>
        /// Set the <see cref="Name"/> of this <see cref="ENamedElement"/>
        /// </summary>
        /// <param name="reader">
        /// The <see cref="XmlReader"/>
        /// </param>
        protected void SetName(XmlNode reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            var nameAtt = reader.Attributes["name"];
            if (nameAtt != null)
            {
                this.Name = nameAtt.Value;
            }
        }
    }
}
