// ------------------------------------------------------------------------------------------------
// <copyright file="EClass.cs" company="Starion Group S.A.">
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

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// A type that represents a class in the ECore model
    /// </summary>
    /// <remarks>
    /// Classes are identified by name and can have a number of attributes and references. To support inheritance, a class can
    /// refer to a number of other classes as its supertypes.
    /// </remarks>
    public class EClass : EClassifier
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EClass> logger;

        /// <summary>
        /// The ECORE abstract keyword.
        /// </summary>
        private const string EcoreAbstractKeyword = "abstract";

        /// <summary>
        /// The ECORE interface keyword.
        /// </summary>
        private const string EcoreInterfaceKeyword = "interface";

        /// <summary>
        /// The ECORE super type keyword.
        /// </summary>
        private const string EcoreSuperTypeKeyword = "eSuperTypes";

        /// <summary>
        /// Initializes a new instance of the <see cref="EClass"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EClass(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.loggerFactory = loggerFactory;

            this.logger = this.loggerFactory == null ? NullLogger<EClass>.Instance : this.loggerFactory.CreateLogger<EClass>();

            this.ESuperTypes = new List<EClass>();
            this.EGenericSuperTypes = new ContainerList<EGenericType>(this);
            this.EOperations = new ContainerList<EOperation>(this);
            this.EStructuralFeatures = new ContainerList<EStructuralFeature>(this);
        }

        /// <summary>
        /// Gets a value indicating whether this <see cref="EClass"/> is abstract
        /// </summary>
        public bool Abstract { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether this <see cref="EClass"/> represents an interface
        /// </summary>
        public bool Interface { get; internal set; }

        /// <summary>
        /// Gets the collection of super <see cref="EClass"/>
        /// </summary>
        public List<EClass> ESuperTypes { get; private set; }

        /// <summary>
        /// Gets the collection of generic super types of this <see cref="EClass"/> (super types expressed
        /// generically, e.g. a parameterized super type).
        /// </summary>
        /// <remarks>
        /// The raw <see cref="EClass"/> of each generic super type is also added to <see cref="ESuperTypes"/>,
        /// so the erased super-type view remains complete.
        /// </remarks>
        public ContainerList<EGenericType> EGenericSuperTypes { get; private set; }

        /// <summary>
        /// Gets the collection of <see cref="EOperation"/>
        /// </summary>
        public ContainerList<EOperation> EOperations { get; private set; }

        /// <summary>
        /// Gets the collection of <see cref="EOperation"/> ordered by Name
        /// </summary>
        public IEnumerable<EOperation> EOperationsOrderByName
        {
            get { return this.EOperations.OrderBy(x => x.Name); }
        }

        /// <summary>
        /// Gets the collection of <see cref="EStructuralFeature"/>
        /// </summary>
        public ContainerList<EStructuralFeature> EStructuralFeatures { get; private set; }

        /// <summary>
        /// Gets the collection of <see cref="EStructuralFeature"/> ordered by Name
        /// </summary>
        public IEnumerable<EStructuralFeature> EStructuralFeaturesOrderByName
        {
            get { return this.EStructuralFeatures.OrderBy(x => x.Name); }
        }

        /// <summary>
        /// Gets all <see cref="EStructuralFeature"/> from this <see cref="EClass"/> and all its <see cref="ESuperTypes"/>
        /// </summary>
        /// <remarks>
        /// Each feature is returned once, but features of different classes can have the same name. The features of the
        /// <see cref="EClass"/> itself come first, followed by those of each super type, depth first and in the order of
        /// <see cref="ESuperTypes"/>. Each class is visited once, also when the super types are circular.
        /// </remarks>
        public IEnumerable<EStructuralFeature> AllEStructuralFeatures
        {
            get { return this.QuerySelfAndAllSuperTypes().SelectMany(x => x.EStructuralFeatures); }
        }

        /// <summary>
        /// Gets all <see cref="EStructuralFeature"/> from this <see cref="EClass"/> and all its <see cref="ESuperTypes"/> ordered by name
        /// </summary>
        /// <remarks>
        /// Each feature is returned once, but features of different classes can have the same name
        /// </remarks>
        public IEnumerable<EStructuralFeature> AllEStructuralFeaturesOrderByName
        {
            get { return this.AllEStructuralFeatures.OrderBy(x => x.Name); }
        }

        /// <summary>
        /// Gets all <see cref="EStructuralFeature"/> from this <see cref="EClass"/> and all its <see cref="ESuperTypes"/> that are marked as interfaces
        /// </summary>
        /// <remarks>
        /// Each feature is returned once, but features of different classes can have the same name
        /// </remarks>
        public IEnumerable<EStructuralFeature> InterfaceAndOwnStructuralFeatures
        {
            get
            {
                return this.EStructuralFeatures.Union(this.ESuperTypes.Where(x => x.Interface).SelectMany(x => x.AllEStructuralFeatures));
            }
        }

        /// <summary>
        /// Read the attributes of the current node
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EClass {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();

            if (this.Attributes.TryGetValue(EcoreAbstractKeyword, out var output))
            {
                this.Abstract = this.ParseBoolean(EcoreAbstractKeyword, output);
            }

            if (this.Attributes.TryGetValue(EcoreInterfaceKeyword, out output))
            {
                this.Interface = this.ParseBoolean(EcoreInterfaceKeyword, output);
            }

            if (this.Attributes.TryGetValue(EcoreSuperTypeKeyword, out output))
            {
                var typeNames = output.Split(' ');
                foreach (var typeName in typeNames)
                {
                    this.ESuperTypes.Add(this.EResource.GetEObject<EClass>(typeName));
                }
            }

            foreach (var genericSuperType in this.EGenericSuperTypes)
            {
                genericSuperType.SetProperties();

                // keep the erased super-type view complete: add the raw class of each generic super type
                if (genericSuperType.EClassifier is EClass superClass && !this.ESuperTypes.Contains(superClass))
                {
                    this.ESuperTypes.Add(superClass);
                }
            }
        }

        /// <summary>
        /// Instantiate new <see cref="EModelElement"/> from the current node of the <see cref="XmlNode"/>
        /// </summary>
        /// <param name="reader">The <see cref="XmlNode"/></param>
        protected override void DeserializeChildNode(XmlNode reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            this.logger.LogTrace("deserializing child nodes of EClass {0}:{1}", this.LogIdentifier, this.Name);

            base.DeserializeChildNode(reader);

            if (reader.Name == "eStructuralFeatures" && reader.NodeType == XmlNodeType.Element)
            {
                var ecoreType = reader.Attributes["xsi:type"].Value;
                switch (ecoreType)
                {
                    case "ecore:EReference":
                        var ecoreReference = new EReference(this.EResource, this.loggerFactory);
                        this.EStructuralFeatures.Add(ecoreReference);
                        ecoreReference.ReadXml(reader);
                        break;
                    case "ecore:EAttribute":
                        var ecoreAttribute = new EAttribute(this.EResource, this.loggerFactory);
                        this.EStructuralFeatures.Add(ecoreAttribute);
                        ecoreAttribute.ReadXml(reader);
                        break;
                    default:
                        var featureError = $"Type of structural feature not recognized: {ecoreType}";
                        this.EResource.AddError(featureError);
                        throw new InvalidOperationException(featureError);
                }
            }

            if (reader.Name == "eOperations" && reader.NodeType == XmlNodeType.Element)
            {
                var ecoreOperation = new EOperation(this.EResource, this.loggerFactory);
                this.EOperations.Add(ecoreOperation);
                ecoreOperation.ReadXml(reader);
            }

            if (reader.Name == "eGenericSuperTypes" && reader.NodeType == XmlNodeType.Element)
            {
                var genericSuperType = new EGenericType(this.EResource, this.loggerFactory);
                this.EGenericSuperTypes.Add(genericSuperType);
                genericSuperType.ReadXml(reader);
            }
        }

        /// <summary>
        /// Queries this <see cref="EClass"/> and all its direct and indirect super types, depth first and in the order
        /// of <see cref="ESuperTypes"/>
        /// </summary>
        /// <remarks>
        /// Each class is returned once, at its first position, also when the super types are circular
        /// </remarks>
        /// <returns>
        /// An <see cref="IEnumerable{EClass}"/> that starts with this <see cref="EClass"/>
        /// </returns>
        private IEnumerable<EClass> QuerySelfAndAllSuperTypes()
        {
            var visitedClasses = new HashSet<EClass>();
            var classesToVisit = new Stack<EClass>();
            classesToVisit.Push(this);

            while (classesToVisit.Count > 0)
            {
                var eClass = classesToVisit.Pop();

                if (!visitedClasses.Add(eClass))
                {
                    continue;
                }

                yield return eClass;

                // pushed in reverse, so that the first super type is visited first
                for (var index = eClass.ESuperTypes.Count - 1; index >= 0; index--)
                {
                    classesToVisit.Push(eClass.ESuperTypes[index]);
                }
            }
        }
    }
}
