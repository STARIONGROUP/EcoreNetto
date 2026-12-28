// ------------------------------------------------------------------------------------------------
// <copyright file="EAnnotation.cs" company="Starion Group S.A.">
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
    /// The type representing an annotation
    /// </summary>
    public class EAnnotation : EModelElement
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EAnnotation> logger;

        /// <summary>
        /// The positions in the file of the elements that are left out of the <see cref="Contents"/>
        /// </summary>
        private readonly List<int> leftOutPositions = new List<int>();

        /// <summary>
        /// The key of the path of this <see cref="EAnnotation"/>, that is set when it is read from a file
        /// </summary>
        private IdentifierKey? identifierKey;

        /// <summary>
        /// Initializes a new instance of the <see cref="EAnnotation"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EAnnotation(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.logger = loggerFactory == null ? NullLogger<EAnnotation>.Instance : loggerFactory.CreateLogger<EAnnotation>();

            this.loggerFactory = loggerFactory;

            this.Details = new Dictionary<string, string>();
            this.DetailEntries = new ContainerList<EStringToStringMapEntry>(this);
            this.Contents = new ContainerList<EObject>(this);
            this.References = new List<EObject>();
        }

        /// <summary>
        /// Gets the source of this <see cref="EAnnotation"/>
        /// </summary>
        public string? Source { get; private set; }

        /// <summary>
        /// Gets the details, that are pairs of a key and a value
        /// </summary>
        public Dictionary<string, string> Details { get; private set; }

        /// <summary>
        /// Gets the <see cref="Details"/> as they are read from the file, as elements that a reference can point at
        /// </summary>
        internal ContainerList<EStringToStringMapEntry> DetailEntries { get; }

        /// <summary>
        /// Gets the <see cref="EObject"/>s that are contained by this <see cref="EAnnotation"/> (the <c>contents</c> feature)
        /// </summary>
        /// <remarks>
        /// A type or another reference of such an element that can't be found is recorded in <see cref="Resource.Resource.Errors"/>, and
        /// does not stop the load. Other invalid data, such as a bound that is not a number, does. The contents can be all elements of an Ecore model, such as an <see cref="EReference"/> or an <see cref="EClass"/>. An element
        /// of another type, or in another file, is left out and recorded in <see cref="Resource.Resource.Warnings"/>.
        /// </remarks>
        public ContainerList<EObject> Contents { get; }

        /// <summary>
        /// Gets the <see cref="EObject"/>s referenced by this <see cref="EAnnotation"/> (the
        /// <c>references</c> feature).
        /// </summary>
        public List<EObject> References { get; private set; }

        /// <summary>
        /// Gets the <see cref="EModelElement"/> that is annotated by the current <see cref="EAnnotation"/>
        /// </summary>
        public EModelElement EModelElement => (EModelElement)this.EContainer!;

        /// <summary>
        /// Process the current node and its children of the current <see cref="XmlNode"/>
        /// </summary>
        /// <param name="element">
        /// The <see cref="XmlNode"/>
        /// </param>
        /// <remarks>
        /// The source is set here, because it is a part of the identifiers of the contents
        /// </remarks>
        public override void ReadXml(XmlNode element)
        {
            var source = element.Attributes["source"];

            if (source != null)
            {
                this.Source = source.Value;
            }

            this.identifierKey = this.BuildIdentifierKey();

            base.ReadXml(element);
        }

        /// <summary>
        /// Queries the key of the path of this <see cref="EAnnotation"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>, also when this <see cref="EAnnotation"/> is not read from a file
        /// </returns>
        internal IdentifierKey QueryIdentifierKey()
        {
            if (this.identifierKey != null)
            {
                return this.identifierKey;
            }

            return this.BuildIdentifierKey();
        }

        /// <summary>
        /// Queries the annotations that are contained by an <see cref="EModelElement"/>, in the order in which EMF counts annotations
        /// with the same source
        /// </summary>
        /// <param name="owner">
        /// The <see cref="EModelElement"/>
        /// </param>
        /// <returns>
        /// The annotations, and the annotations in the <see cref="Contents"/> when the owner is an <see cref="EAnnotation"/>
        /// </returns>
        internal static IEnumerable<EAnnotation> QueryAnnotations(EModelElement owner)
        {
            if (owner is EAnnotation annotation)
            {
                return annotation.EAnnotations.Concat(annotation.Contents.OfType<EAnnotation>());
            }

            return owner.EAnnotations;
        }

        /// <summary>
        /// Builds the key of the path of this <see cref="EAnnotation"/>, as EMF does: the source between percent signs, and a
        /// number for the second and following annotations with the same source
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        private IdentifierKey BuildIdentifierKey()
        {
            var segment = "%%%";

            if (this.Source != null)
            {
                segment = $"%{this.Source}%";
            }

            var position = QueryAnnotations(this.EModelElement).TakeWhile(x => x != this).Count(x => x.Source == this.Source);

            if (position > 0)
            {
                segment = $"{segment}.{position}";
            }

            if (this.EContainer is EAnnotation annotation)
            {
                return annotation.QueryIdentifierKey().Append(segment);
            }

            return ((ENamedElement)this.EContainer!).QueryIdentifierKey().Append(segment);
        }

        /// <summary>
        /// Set the properties of this <see cref="EModelElement"/>
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EAnnotation:EModelElement {0}:{1}", this.LogIdentifier, this.EModelElement.LogIdentifier);

            base.SetProperties();

            // the named elements are registered in the resource, that sets their properties
            foreach (var content in this.Contents.Where(x => x is not ENamedElement))
            {
                content.SetProperties();
            }

            foreach (var reference in this.QueryReferences("references"))
            {
                EObject? referenced;

                if (ECoreNetto.Resource.Resource.IsInsideAnnotation(this))
                {
                    referenced = this.EResource.ResolveReference<EObject>(this, reference);
                }
                else
                {
                    referenced = this.EResource.GetEObject(reference);
                }

                if (referenced != null)
                {
                    this.References.Add(referenced);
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

            this.logger.LogTrace("deserializing child nodes of EAnnotation of EModelElement {0}", this.EModelElement.LogIdentifier);

            base.DeserializeChildNode(reader);

            if (reader.Name == "details")
            {
                var entry = new EStringToStringMapEntry(this.EResource, this.loggerFactory);
                this.DetailEntries.Add(entry);
                entry.ReadXml(reader);

                if (entry.Key != null)
                {
                    var value = string.Empty;

                    if (entry.Value != null)
                    {
                        value = entry.Value;
                    }

                    if (this.Details.ContainsKey(entry.Key))
                    {
                        var message = $"The annotation '{this.QueryIdentifierKey()}' has more than one detail with the key '{entry.Key}'.";
                        this.EResource.AddError(message);
                        throw new InvalidOperationException(message);
                    }

                    this.Details.Add(entry.Key, value);
                }
            }

            if (reader.Name == "contents" && reader.NodeType == XmlNodeType.Element)
            {
                this.ReadContent(reader);
            }
        }

        /// <summary>
        /// Finds an element of the <see cref="Contents"/> by its position in the file
        /// </summary>
        /// <param name="position">
        /// The position, that also counts the elements that are left out
        /// </param>
        /// <returns>
        /// The <see cref="EObject"/>, or null when there is no such element, or when it is left out
        /// </returns>
        internal EObject? FindContent(int position)
        {
            if (this.leftOutPositions.Contains(position))
            {
                return null;
            }

            return this.Contents.ElementAtOrDefault(position - this.leftOutPositions.Count(x => x < position));
        }

        /// <summary>
        /// Removes one of the details
        /// </summary>
        /// <param name="entry">
        /// The <see cref="EStringToStringMapEntry"/>
        /// </param>
        internal void RemoveDetail(EStringToStringMapEntry entry)
        {
            this.DetailEntries.Remove(entry);

            if (entry.Key != null)
            {
                this.Details.Remove(entry.Key);
            }
        }

        /// <summary>
        /// Reads an element of the <see cref="Contents"/>
        /// </summary>
        /// <param name="reader">
        /// The <see cref="XmlNode"/>
        /// </param>
        private void ReadContent(XmlNode reader)
        {
            var reference = reader.Attributes["href"];

            if (reference != null)
            {
                this.LeaveOutContent($"it is in another file: '{reference.Value}'");
                return;
            }

            var typeName = string.Empty;
            var type = reader.Attributes["xsi:type"];

            if (type != null)
            {
                typeName = type.Value;
            }

            var content = this.CreateContent(typeName);

            if (content == null)
            {
                this.LeaveOutContent($"its type '{typeName}' is not supported");
                return;
            }

            this.Contents.Add(content);
            content.ReadXml(reader);
        }

        /// <summary>
        /// Leaves an element out of the <see cref="Contents"/>, and records that as a warning
        /// </summary>
        /// <param name="reason">
        /// The reason, that is a part of the message
        /// </param>
        private void LeaveOutContent(string reason)
        {
            this.leftOutPositions.Add(this.Contents.Count + this.leftOutPositions.Count);
            this.EResource.AddWarning($"An element in the contents of the annotation '{this.QueryIdentifierKey()}' is left out, because {reason}.");
        }

        /// <summary>
        /// Creates an element of the <see cref="Contents"/>
        /// </summary>
        /// <param name="typeName">
        /// The name of the type in the file, such as <c>ecore:EReference</c>
        /// </param>
        /// <returns>
        /// The <see cref="EObject"/>, or null when the type is not a type of an Ecore model
        /// </returns>
        private EObject? CreateContent(string typeName)
        {
            switch (typeName)
            {
                case "ecore:EAnnotation":
                    return new EAnnotation(this.EResource, this.loggerFactory);
                case "ecore:EAttribute":
                    return new EAttribute(this.EResource, this.loggerFactory);
                case "ecore:EClass":
                    return new EClass(this.EResource, this.loggerFactory);
                case "ecore:EDataType":
                    return new EDataType(this.EResource, this.loggerFactory);
                case "ecore:EEnum":
                    return new EEnum(this.EResource, this.loggerFactory);
                case "ecore:EEnumLiteral":
                    return new EEnumLiteral(this.EResource, this.loggerFactory);
                case "ecore:EGenericType":
                    return new EGenericType(this.EResource, this.loggerFactory);
                case "ecore:EOperation":
                    return new EOperation(this.EResource, this.loggerFactory);
                case "ecore:EPackage":
                    return new EPackage(this.EResource, this.loggerFactory);
                case "ecore:EParameter":
                    return new EParameter(this.EResource, this.loggerFactory);
                case "ecore:EReference":
                    return new EReference(this.EResource, this.loggerFactory);
                case "ecore:EStringToStringMapEntry":
                    return new EStringToStringMapEntry(this.EResource, this.loggerFactory);
                case "ecore:ETypeParameter":
                    return new ETypeParameter(this.EResource, this.loggerFactory);
                default:
                    return null;
            }
        }
    }
}
