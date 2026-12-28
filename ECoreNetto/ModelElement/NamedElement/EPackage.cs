// ------------------------------------------------------------------------------------------------
// <copyright file="EPackage.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Xml;

    using ECoreNetto.Utils;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// The ECore package.
    /// </summary>
    public class EPackage : ENamedElement
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EPackage> logger;

        /// <summary>
        /// The ECORE class key.
        /// </summary>
        private const string EcoreClassKey = "ecore:EClass";

        /// <summary>
        /// The ECORE data type key.
        /// </summary>
        private const string EcoreDataTypeKey = "ecore:EDataType";

        /// <summary>
        /// The ECORE enum key.
        /// </summary>
        private const string EcoreEnumKey = "ecore:EEnum";

        /// <summary>
        /// The path that consists of the names of the super packages and of this <see cref="EPackage"/>, or null when this
        /// <see cref="EPackage"/> is not read from a file
        /// </summary>
        private IdentifierKey? packagePath;

        /// <summary>
        /// Initializes a new instance of the <see cref="EPackage"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EPackage(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.loggerFactory = loggerFactory;

            this.logger = this.loggerFactory == null ? NullLogger<EPackage>.Instance : this.loggerFactory.CreateLogger<EPackage>();

            this.ESubPackages = new ContainerList<EPackage>(this);
            this.EClassifiers = new ContainerList<EClassifier>(this);
        }

        /// <summary>
        /// Gets the URI
        /// </summary>
        public string? NsUri { get; private set; }

        /// <summary>
        /// Gets the prefix
        /// </summary>
        public string? NsPrefix { get; private set; }

        /// <summary>
        /// Gets the <see cref="EFactoryInstance"/>
        /// </summary>
        public EFactory? EFactoryInstance { get; private set; }

        /// <summary>
        /// Gets the collection of sub <see cref="EPackage"/>
        /// </summary>
        public ContainerList<EPackage> ESubPackages { get; }

        /// <summary>
        /// Gets the collection of <see cref="EClassifier"/> contained in this <see cref="EPackage"/>
        /// </summary>
        public ContainerList<EClassifier> EClassifiers { get; private set; }

        /// <summary>
        /// Gets the super <see cref="EPackage"/>
        /// </summary>
        /// <remarks>
        /// This may be null if this is the top <see cref="EPackage"/>, or if this <see cref="EPackage"/> is in the
        /// <see cref="EAnnotation.Contents"/> of an <see cref="EAnnotation"/>
        /// </remarks>
        public EPackage ESuperPackage => (this.EContainer as EPackage)!;

        /// <summary>
        /// Read the attributes of the current node
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EPackage {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();

            if (this.Attributes.TryGetValue("nsURI", out var output))
            {
                this.NsUri = output;
            }

            if (this.Attributes.TryGetValue("nsPrefix", out output))
            {
                this.NsPrefix = output;
            }
        }

        /// <summary>
        /// Instantiate new <see cref="EModelElement"/> from the current node of the <see cref="XmlNode"/>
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

            this.logger.LogTrace("deserializing child nodes of EPackage {0}:{1}", this.LogIdentifier, this.Name);

            base.DeserializeChildNode(reader);

            if (reader.Name == "eSubpackages" && reader.NodeType == XmlNodeType.Element)
            {
                var package = new EPackage(this.EResource, this.loggerFactory);
                this.ESubPackages.Add(package);
                package.ReadXml(reader);
            }

            if (reader.Name != "eClassifiers" || reader.NodeType != XmlNodeType.Element)
            {
                return;
            }

            var ecoreType = this.QueryChildTypeName(reader);
            switch (ecoreType)
            {
                case EcoreClassKey:
                    var ecoreClass = new EClass(this.EResource, this.loggerFactory);
                    this.EClassifiers.Add(ecoreClass);
                    ecoreClass.ReadXml(reader);
                    break;
                case EcoreDataTypeKey:
                    var ecoreDatatype = new EDataType(this.EResource, this.loggerFactory);
                    this.EClassifiers.Add(ecoreDatatype);
                    ecoreDatatype.ReadXml(reader);
                    break;
                case EcoreEnumKey:
                    var ecoreEnum = new EEnum(this.EResource, this.loggerFactory);
                    this.EClassifiers.Add(ecoreEnum);
                    ecoreEnum.ReadXml(reader);
                    break;
                default:
                    var classifierError = $"Type of classifier not recognized: {ecoreType}";
                    this.EResource.AddError(classifierError);
                    throw new InvalidOperationException(classifierError);
            }
        }

        /// <summary>
        /// Build the EModelElement.Identifier property
        /// </summary>
        /// <returns>
        /// The identifier
        /// </returns>
        protected override string BuildIdentifier()
        {
            var packageHierarchy = new List<string> { this.Name };
            var topPackage = this;

            while (topPackage.ESuperPackage != null)
            {
                topPackage = topPackage.ESuperPackage;
                packageHierarchy.Add(topPackage.Name);
            }

            if (topPackage.EContainer is EAnnotation)
            {
                packageHierarchy[packageHierarchy.Count - 1] = topPackage.BuildPathKey().ToString();
            }
            else
            {
                // the resource segment is the actual .ecore file name so cross-file references resolve
                packageHierarchy[packageHierarchy.Count - 1] = $"{this.QueryResourceSegment()}#/";
            }

            packageHierarchy.Reverse();

            return string.Join("/", packageHierarchy);
        }

        /// <summary>
        /// Builds the <see cref="IdentifierKey"/> while this element is read. Its text is the same as that of <see cref="BuildIdentifier"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        internal override IdentifierKey BuildIdentifierKey()
        {
            // the path has the names of the super packages, without the suffix that a duplicate name gets in the identifier
            if (this.EContainer is EAnnotation)
            {
                this.packagePath = this.BuildPathKey();
            }
            else if (this.ESuperPackage == null)
            {
                this.packagePath = $"{this.QueryResourceSegment()}#/";
            }
            else
            {
                this.packagePath = (this.ESuperPackage.packagePath ?? this.ESuperPackage.BuildIdentifier()).Append(this.Name);
            }

            // packages with the same path share one key, so that comparing the keys of their content stops at the shared part
            if (this.EResource.Cache.TryGetValue(this.packagePath, out var registeredElement))
            {
                this.packagePath = ((ENamedElement)registeredElement).QueryIdentifierKey();
            }

            return this.packagePath;
        }
    }
}
