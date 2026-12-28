// ------------------------------------------------------------------------------------------------
// <copyright file="EClassifier.cs" company="Starion Group S.A.">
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
    /// The super abstract type for a type representing a classifier
    /// </summary>
    public abstract class EClassifier : ENamedElement
    {
        /// <summary>
        /// The name of the Java class of an entry in a feature map, which is the instance class of the built-in type <c>EFeatureMapEntry</c>
        /// </summary>
        internal const string FeatureMapEntryClassName = "org.eclipse.emf.ecore.util.FeatureMap$Entry";

        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EClassifier> logger;

        /// <summary>
        /// The names of the primitive types of Java
        /// </summary>
        private static readonly string[] PrimitiveTypeNames = { "boolean", "byte", "char", "double", "float", "int", "long", "short" };

        /// <summary>
        /// Initializes a new instance of the <see cref="EClassifier"/> class
        /// </summary>        
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected EClassifier(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.loggerFactory = loggerFactory;

            this.logger = loggerFactory == null ? NullLogger<EClassifier>.Instance : loggerFactory.CreateLogger<EClassifier>();

            this.ETypeParameters = new ContainerList<ETypeParameter>(this);
        }

        /// <summary>
        /// Gets the name of the Java class of the instances
        /// </summary>
        /// <remarks>
        /// As in EMF, this is the name of the class of the <see cref="InstanceTypeName"/> when the .ecore file only has an
        /// <c>instanceTypeName</c>: the name without type arguments, or <c>java.lang.Object</c> for the name of a type parameter.
        /// When the file has both an <c>instanceClassName</c> and an <c>instanceTypeName</c>, the last one sets both properties.
        /// </remarks>
        public string? InstanceClassName { get; private set; }

        /// <summary>
        /// Gets the name of the Java type of the instances, which may include type arguments
        /// </summary>
        /// <remarks>
        /// As in EMF, this is the same as the <see cref="InstanceClassName"/> when the .ecore file only has an
        /// <c>instanceClassName</c>. When the file has both an <c>instanceClassName</c> and an <c>instanceTypeName</c>, the last
        /// one sets both properties.
        /// </remarks>
        public string? InstanceTypeName { get; private set; }

        /// <summary>
        /// Gets the type parameters (type variables) declared by this <see cref="EClassifier"/>.
        /// </summary>
        public ContainerList<ETypeParameter> ETypeParameters { get; }

        /// <summary>
        /// Gets the containing <see cref="EPackage"/>
        /// </summary>
        /// <remarks>
        /// This is null when this element is in the <see cref="EAnnotation.Contents"/> of an <see cref="EAnnotation"/>
        /// </remarks>
        public EPackage EPackage => (this.EContainer as EPackage)!;

        /// <summary>
        /// Gets the hierarchy of  containing <see cref="EPackage"/>
        /// </summary>
        public IEnumerable<EPackage> EPackageTree
        {
            get
            {
                var tree = new List<EPackage>();
                var package = this.EPackage;
                while (package != null)
                {
                    tree.Add(package);
                    package = package.ESuperPackage;
                }

                tree.Reverse();
                return tree;
            }
        }

        /// <summary>
        /// Reads the current node. The names of the Java class and the Java type are set here and not in <see cref="SetProperties"/>,
        /// because their order in the .ecore file matters.
        /// </summary>
        /// <param name="element">
        /// The <see cref="XmlNode"/>
        /// </param>
        public override void ReadXml(XmlNode element)
        {
            base.ReadXml(element);

            foreach (XmlAttribute attribute in element.Attributes)
            {
                if (attribute.Name == "instanceClassName")
                {
                    this.SetInstanceClassName(attribute.Value);
                }
                else if (attribute.Name == "instanceTypeName")
                {
                    this.InstanceTypeName = attribute.Value;
                    this.InstanceClassName = QueryClassName(attribute.Value);
                }
            }
        }

        /// <summary>
        /// Sets the name of the Java class, which is also the name of the Java type
        /// </summary>
        /// <param name="className">
        /// The name of the Java class
        /// </param>
        internal void SetInstanceClassName(string className)
        {
            this.InstanceClassName = className;
            this.InstanceTypeName = className;
        }

        /// <summary>
        /// Queries the name of the class of a Java type, such as <c>java.util.List[]</c> for <c>java.util.List&lt;T&gt;[]</c>
        /// </summary>
        /// <param name="typeName">
        /// The name of the Java type
        /// </param>
        /// <returns>
        /// The name without type arguments. A name without a package that isn't a primitive type is the name of a type parameter,
        /// of which the class is <c>java.lang.Object</c>.
        /// </returns>
        private static string QueryClassName(string typeName)
        {
            var argumentsStart = typeName.IndexOf('<');
            var nameEnd = argumentsStart < 0 ? typeName.IndexOf('[') : argumentsStart;

            if (nameEnd < 0)
            {
                nameEnd = typeName.Length;
            }

            // what comes after the name and its type arguments, such as the brackets of an array
            var suffixStart = nameEnd;

            if (argumentsStart >= 0)
            {
                var argumentsEnd = typeName.LastIndexOf('>');
                suffixStart = argumentsEnd < 0 ? typeName.Length : argumentsEnd + 1;
            }

            var name = typeName.Substring(0, nameEnd);

            if (typeName.IndexOf('.') < 0 && !PrimitiveTypeNames.Contains(name))
            {
                name = "java.lang.Object";
            }

            return name + typeName.Substring(suffixStart);
        }

        /// <summary>
        /// Set the properties of this <see cref="EClassifier"/>
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EClassifier {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();
        }

        /// <summary>
        /// Instantiate the type parameters declared by this <see cref="EClassifier"/> from the current node
        /// of the <see cref="XmlNode"/>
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

            if (reader.Name == "eTypeParameters" && reader.NodeType == XmlNodeType.Element)
            {
                var typeParameter = new ETypeParameter(this.EResource, this.loggerFactory);
                this.ETypeParameters.Add(typeParameter);
                typeParameter.ReadXml(reader);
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
