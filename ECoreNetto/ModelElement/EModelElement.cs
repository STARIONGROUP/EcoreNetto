// ------------------------------------------------------------------------------------------------
// <copyright file="EModelElement.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using System;
    using System.Runtime.CompilerServices;
    using System.Xml;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;
    
    /// <summary>
    /// The base abstract class for ECore objects
    /// </summary>
    public abstract class EModelElement : EObject
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EModelElement> logger;

        /// <summary>
        /// The ECORE annotation.
        /// </summary>
        private const string EcoreAnnotation = "eAnnotations";

        /// <summary>
        /// Initializes a new instance of the <see cref="EModelElement"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected EModelElement(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.loggerFactory = loggerFactory;

            this.logger = this.loggerFactory == null ? NullLogger<EModelElement>.Instance : this.loggerFactory.CreateLogger<EModelElement>();

            this.EAnnotations = new ContainerList<EAnnotation>(this);
        }
        
        /// <summary>
        /// Gets the <see cref="EAnnotation"/>s that are contained by this <see cref="EModelElement"/>
        /// </summary>
        public ContainerList<EAnnotation> EAnnotations { get; private set; }

        /// <summary>
        /// Set the properties of this <see cref="EModelElement"/>
        /// </summary>
        /// <exception cref="InsufficientExecutionStackException">
        /// If the elements are nested too deeply for the stack of the current thread.
        /// </exception>
        internal override void SetProperties()
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();

            this.logger.LogTrace("setting properties of EModelElement {0}", this.LogIdentifier);

            // Ensure invocation of setProperties on contained EAnnotations collection
            foreach (var annotation in this.EAnnotations)
            {
                annotation.SetProperties();
            }
        }

        /// <summary>
        /// Instantiate new <see cref="EModelElement"/> from the current node of the <see cref="XmlReader"/>
        /// </summary>
        /// <param name="reader">The <see cref="XmlReader"/></param>
        protected override void DeserializeChildNode(XmlNode reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            this.logger.LogTrace("deserializing child nodes of EModelElement {0}", this.LogIdentifier);

            if (reader.Name == EcoreAnnotation && reader.NodeType == XmlNodeType.Element)
            {
                var annotation = new EAnnotation(this.EResource, this.loggerFactory);
                this.EAnnotations.Add(annotation);
                annotation.ReadXml(reader);
            }
        }
    }
}
