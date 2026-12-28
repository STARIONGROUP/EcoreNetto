// ------------------------------------------------------------------------------------------------
// <copyright file="ETypedElement.cs" company="Starion Group S.A.">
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

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// Represents a <see cref="EModelElement"/> with a type
    /// </summary>
    public abstract class ETypedElement : ENamedElement
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<ETypedElement> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ETypedElement"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected ETypedElement(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.loggerFactory = loggerFactory;

            this.logger = loggerFactory == null ? NullLogger<ETypedElement>.Instance : loggerFactory.CreateLogger<ETypedElement>();

            // set the default value
            this.Ordered = true;
            this.Unique = true;
            this.UpperBound = 1;
        }

        /// <summary>
        /// Gets a value indicating whether this <see cref="ETypedElement"/> is ordered
        /// </summary>
        public bool Ordered { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this <see cref="ETypedElement"/> is unique
        /// </summary>
        public bool Unique { get; private set; }

        /// <summary>
        /// Gets the lower bound of this <see cref="ETypedElement"/> 
        /// </summary>
        public int LowerBound { get; private set; }

        /// <summary>
        /// Gets the upper bound of this <see cref="ETypedElement"/>
        /// </summary>
        /// <remarks>
        /// the value -1 is equal to *
        /// </remarks>
        public int UpperBound { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this <see cref="ETypedElement"/> can have more than one value
        /// </summary>
        /// <remarks>
        /// The value is calculated from the <see cref="UpperBound"/>. An attribute <c>many</c> in an .ecore file is ignored.
        /// </remarks>
        public virtual bool Many => this.UpperBound is -1 or > 1;

        /// <summary>
        /// Gets a value indicating whether this <see cref="ETypedElement"/> must have at least one value
        /// </summary>
        /// <remarks>
        /// The value is calculated from the <see cref="LowerBound"/>. An attribute <c>required</c> in an .ecore file is ignored.
        /// </remarks>
        public bool Required => this.LowerBound >= 1;

        /// <summary>
        /// Gets the type of this <see cref="ETypedElement"/>
        /// </summary>
        public EClassifier? EType { get; private set; }

        /// <summary>
        /// Gets the generic type of this <see cref="ETypedElement"/>, when the type is expressed generically
        /// (e.g. a parameterized or type-variable type), or null otherwise.
        /// </summary>
        public EGenericType? EGenericType { get; internal set; }

        /// <summary>
        /// Instantiate the generic type child of the current node of the <see cref="XmlNode"/>
        /// </summary>
        /// <param name="reader">
        /// The <see cref="XmlNode"/>
        /// </param>
        protected override void DeserializeChildNode(XmlNode reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            base.DeserializeChildNode(reader);

            if (reader.Name == "eGenericType" && reader.NodeType == XmlNodeType.Element)
            {
                this.EGenericType = new EGenericType(this.EResource, this.loggerFactory) { EContainer = this };
                this.EGenericType.ReadXml(reader);
            }
        }

        /// <summary>
        /// Read the attributes of the current node
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EPackage {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();

            if (this.Attributes.TryGetValue("ordered", out var output))
            {
                this.Ordered = this.ParseBoolean("ordered", output);
            }

            if (this.Attributes.TryGetValue("unique", out output))
            {
                this.Unique = this.ParseBoolean("unique", output);
            }

            if (this.Attributes.TryGetValue("lowerBound", out output))
            {
                this.LowerBound = this.ParseInt32("lowerBound", output);
            }

            if (this.Attributes.TryGetValue("upperBound", out output))
            {
                this.UpperBound = this.ParseInt32("upperBound", output);
            }

            var typeName = this.QueryReferences("eType").LastOrDefault();
            if (typeName != null)
            {
                this.EType = this.EResource.ResolveReference<EClassifier>(this, typeName);
            }

            this.EGenericType?.SetProperties();

            // when the type is expressed only generically, derive the erased EType from the generic type's
            // raw classifier so consumers reading EType still see the type of a generically-typed element
            if (this.EType == null && this.EGenericType?.EClassifier != null)
            {
                this.EType = this.EGenericType.EClassifier;
            }
        }
    }
}
