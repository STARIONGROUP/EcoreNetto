// ------------------------------------------------------------------------------------------------
// <copyright file="EStringToStringMapEntry.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using System.Xml;

    using Microsoft.Extensions.Logging;

    /// <summary>
    /// A pair of a key and a value, such as one of the details of an <see cref="EAnnotation"/>
    /// </summary>
    public class EStringToStringMapEntry : EObject
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EStringToStringMapEntry"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EStringToStringMapEntry(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
        }

        /// <summary>
        /// Gets the key, or null when the file does not have one
        /// </summary>
        public string? Key { get; private set; }

        /// <summary>
        /// Gets the value, or null when the file does not have one
        /// </summary>
        public string? Value { get; private set; }

        /// <summary>
        /// Process the current node of the current <see cref="XmlNode"/>
        /// </summary>
        /// <param name="element">
        /// The <see cref="XmlNode"/>
        /// </param>
        public override void ReadXml(XmlNode element)
        {
            base.ReadXml(element);

            if (this.Attributes.TryGetValue("key", out var key))
            {
                this.Key = key;
            }

            if (this.Attributes.TryGetValue("value", out var value))
            {
                this.Value = value;
            }
        }

        /// <summary>
        /// Set the properties of this <see cref="EStringToStringMapEntry"/>. There is nothing to do, because it has no references
        /// to other elements.
        /// </summary>
        internal override void SetProperties()
        {
            // the key and the value are set when the element is read
        }
    }
}
