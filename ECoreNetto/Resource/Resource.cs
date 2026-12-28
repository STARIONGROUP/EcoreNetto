// ------------------------------------------------------------------------------------------------
// <copyright file="Resource.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Resource
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;

    using ECoreNetto.Utils;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// A persistent document
    /// </summary>
    /// <remarks>
    /// A resource of an appropriate type is created by a resource factory; a resource set indirectly creates a resource using such a factory. 
    /// A resource is typically contained by a resource set, along with related resources. 
    /// It has a URI representing it's identity and that URI is used to determine where to save and load. 
    /// It provides modeled contents, in fact, it provides even the tree of modeled contents, as well as diagnostics for errors and other problems. 
    /// It may be unloaded to discard the contents and the load state can be queried. Modification can be tracked, but it's expensive. 
    /// The resource will be informed as objects are attached and detached; if needed, it will be able to maintain a map to support getEObject. 
    /// Structured URI fragments are used rather than IDs, since they are a more general alternative. 
    /// Clients must extend the default implementation, or one of its derived classes, since methods can and will be added to this API. 
    /// </remarks>
    public class Resource : Notifier
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<Resource> logger;

        /// <summary>
        /// backing field that is used to register whether a <see cref="Resource"/> is loaded or not.
        /// </summary>
        private bool isLoaded;

        /// <summary>
        /// backing field that is used to register whether a <see cref="Resource"/> is being loaded
        /// </summary>
        private bool isLoading;

        /// <summary>
        /// The other resources in which the references of this <see cref="Resource"/> were resolved while it was loaded
        /// </summary>
        private readonly HashSet<Resource> referencedResources = new HashSet<Resource>();

        /// <summary>
        /// a list of errors that may be populated during loading of the <see cref="Resource"/>
        /// </summary>
        private readonly List<Diagnostic> errors;

        /// <summary>
        /// a list of warnings that may be populated during loading of the <see cref="Resource"/>
        /// </summary>
        private readonly List<Diagnostic> warnings;

        /// <summary>
        /// A collection of <see cref="EObject"/> representing ECORE types
        /// </summary>
        private readonly Dictionary<string, EObject> eCoreTypes;

        /// <summary>
        /// Maps the intrinsic <c>xmi:id</c> of an <see cref="EObject"/> to that object, populated while the
        /// resource is read. It backs resolution of the bare <c>xmi:id</c> URI-fragment form (a fragment
        /// without a leading slash), which EMF resolves through <c>getEObjectByID</c>.
        /// </summary>
        private readonly Dictionary<string, EObject> idToEObject;

        /// <summary>
        /// The namespace URI prefix under which the built-in Ecore types are referenced, i.e. the part that
        /// precedes the <c>//EName</c> fragment in a fully-qualified reference such as
        /// <c>http://www.eclipse.org/emf/2002/Ecore#//EString</c>.
        /// </summary>
        private const string EcoreNamespacePrefix = "http://www.eclipse.org/emf/2002/Ecore#";

        /// <summary>
        /// The address of the file with the Ecore types in Eclipse, which is another way to refer to the built-in Ecore types
        /// </summary>
        private const string EcorePluginPrefix = "platform:/plugin/org.eclipse.emf.ecore/model/Ecore.ecore#";

        /// <summary>
        /// Initializes a new instance of the <see cref="Resource"/> class.
        /// </summary>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public Resource(ILoggerFactory? loggerFactory = null)
        {
            this.loggerFactory = loggerFactory;

            this.logger = this.loggerFactory == null ? NullLogger<Resource>.Instance : this.loggerFactory.CreateLogger<Resource>();

            var ecoreObjectFactory = new EcoreObjectFactory(this, this.loggerFactory);

            this.eCoreTypes = new Dictionary<string, EObject>
            {
                { "//EObject", ecoreObjectFactory.EObject },
                { "//EModelElement", ecoreObjectFactory.EModelElement },
                { "//ENamedElement", ecoreObjectFactory.ENamedElement },
                { "//EFactory", ecoreObjectFactory.EFactory },
                { "//EAnnotation", ecoreObjectFactory.EAnnotation },
                { "//EClassifier", ecoreObjectFactory.EClassifier },
                { "//EEnumLiteral", ecoreObjectFactory.EEnumLiteral },
                { "//EPackage", ecoreObjectFactory.EPackage },
                { "//ETypedElement", ecoreObjectFactory.ETypedElement },
                { "//EClass", ecoreObjectFactory.EClass },
                { "//EDataType", ecoreObjectFactory.EDataType },
                { "//EEnum", ecoreObjectFactory.EEnum },
                { "//EOperation", ecoreObjectFactory.EOperation },
                { "//EParameter", ecoreObjectFactory.EParameter },
                { "//EStructuralFeature", ecoreObjectFactory.EStructuralFeature },
                { "//EAttribute", ecoreObjectFactory.EAttribute },
                { "//EReference", ecoreObjectFactory.EReference },
                { "//EStringToStringMapEntry", ecoreObjectFactory.EStringToStringMapEntry },
                { "//EGenericType", ecoreObjectFactory.EGenericType },
                { "//ETypeParameter", ecoreObjectFactory.ETypeParameter },

                { "//EBigDecimal", ecoreObjectFactory.EBigDecimal},
                { "//EBigInteger", ecoreObjectFactory.EBigInteger},
                { "//EBoolean", ecoreObjectFactory.EBoolean},
                { "//EBooleanObject", ecoreObjectFactory.EBooleanObject},
                { "//EByte", ecoreObjectFactory.EByte},
                { "//EByteArray", ecoreObjectFactory.EByteArray},
                { "//EByteObject", ecoreObjectFactory.EByteObject},
                { "//EChar", ecoreObjectFactory.EChar},
                { "//ECharacterObject", ecoreObjectFactory.ECharacterObject},
                { "//EDate", ecoreObjectFactory.EDate},
                { "//EDiagnosticChain", ecoreObjectFactory.EDiagnosticChain},
                { "//EDouble", ecoreObjectFactory.EDouble},
                { "//EDoubleObject", ecoreObjectFactory.EDoubleObject},
                { "//EEList", ecoreObjectFactory.EEList},
                { "//EEnumerator", ecoreObjectFactory.EEnumerator},
                { "//EFeatureMap", ecoreObjectFactory.EFeatureMap},
                { "//EFeatureMapEntry", ecoreObjectFactory.EFeatureMapEntry},
                { "//EFloat", ecoreObjectFactory.EFloat},
                { "//EFloatObject", ecoreObjectFactory.EFloatObject},
                { "//EInt", ecoreObjectFactory.EInt},
                { "//EIntegerObject", ecoreObjectFactory.EIntegerObject},
                { "//EJavaClass", ecoreObjectFactory.EJavaClass},
                { "//EJavaObject", ecoreObjectFactory.EJavaObject},
                { "//ELong", ecoreObjectFactory.ELong},
                { "//ELongObject", ecoreObjectFactory.ELongObject},
                { "//EMap", ecoreObjectFactory.EMap},
                { "//EResource", ecoreObjectFactory.EResource},
                { "//EResourceSet", ecoreObjectFactory.EResourceSet},
                { "//EShort", ecoreObjectFactory.EShort},
                { "//EShortObject", ecoreObjectFactory.EShortObject},
                { "//EString", ecoreObjectFactory.EString},
                { "//ETreeIterator", ecoreObjectFactory.ETreeIterator},
                { "//EInvocationTargetException", ecoreObjectFactory.EInvocationTargetException}
            };

            // register the XMLType data types (keyed by their fully-qualified nsURI reference) so that
            // references into the 'http://www.eclipse.org/emf/2003/XMLType' namespace resolve without a
            // backing file, the way EMF resolves them through its package registry.
            foreach (var xmlType in XmlTypeObjectFactory.CreateDataTypes(this, this.loggerFactory))
            {
                this.eCoreTypes.Add(xmlType.Key, xmlType.Value);
            }

            this.Cache = new Dictionary<IdentifierKey, EObject>();
            this.idToEObject = new Dictionary<string, EObject>();

            this.isLoaded = false;

            this.Contents = new List<EObject>();
            this.errors = new List<Diagnostic>();
            this.warnings = new List<Diagnostic>();
        }

        /// <summary>
        /// Gets the containing resource set. A resource is contained by a resource set if it appears in the resources, i.e., the contents, of that resource set.
        /// This reference can only be modified by altering the contents of the resource set directly. 
        /// </summary>
        public ResourceSet? ResourceSet { get; internal set; }

        /// <summary>
        /// Gets or sets the <see cref="Uri"/> of this resource. The URI is normally expected to be absolute and hierarchical; document-relative references will not be serialized and will not be resolved, if this is not the case.
        /// </summary>
        public Uri URI { get; set; } = null!;

        /// <summary>
        /// Gets or sets the cached value of the time stamp when this resource was last loaded or saved, or NULL_TIME_STAMP if the resource is not 
        /// loaded and the time stamp has not been set. The return value is represented as the number of milliseconds since the epoch (00:00:00 GMT, January 1, 1970). 
        /// The returned value may not be the same as the actual time stamp if the resource has been modified via external means since the last load or save.
        /// </summary>
        public long TimeStamp { get; set; }

        /// <summary>
        /// Gets the list of the direct content objects; each is of type <see cref="EObject"/>. 
        /// </summary>
        /// <remarks>
        /// The contents may be directly modified. Removing an object will have the same effect as EcoreUtil.remove(EObject). Adding an object will remove it from the previous container; 
        /// it's container will be null and it's resource will the this. 
        /// </remarks>
        public List<EObject> Contents { get; private set; }

        /// <summary>
        /// Gets or sets the Cache containing all parsed <see cref="EObject"/>
        /// </summary>
        internal Dictionary<IdentifierKey, EObject> Cache { get; set; }

        /// <summary>
        /// Gets the number of the last suffix that was given to an element with the same identifier as an earlier element
        /// </summary>
        internal Dictionary<IdentifierKey, int> DuplicateCounts { get; } = new Dictionary<IdentifierKey, int>();

        /// <summary>
        /// Gets a value indicating whether the file of this <see cref="Resource"/> still has to be loaded before its content can be
        /// used. That is not the case while it is being loaded, or when content was added without loading a file.
        /// </summary>
        internal bool IsLoadRequired => !this.isLoaded && !this.isLoading && this.Contents.Count == 0;

        /// <summary>
        /// Returns a tree iterator that iterates over all the direct contents and indirect contents of this resource.
        /// </summary>
        /// <returns>
        /// a tree iterator that iterates over all contents.
        /// </returns>
        public IEnumerable<EObject> AllContents()
        {
            return this.Cache.Values;
        }

        /// <summary>
        /// Gets the Ecore meta class registered for the provided simple type name.
        /// </summary>
        /// <param name="name">
        /// The simple name of the meta class (e.g. <c>EClass</c>, <c>EAttribute</c>), which matches the
        /// runtime type name of the model elements.
        /// </param>
        /// <returns>
        /// The <see cref="EClass"/> meta class, or null when no meta class is registered for <paramref name="name"/>.
        /// </returns>
        internal EClass? GetMetaClass(string name)
        {
            if (this.eCoreTypes.TryGetValue($"//{name}", out var metaClass) && metaClass is EClass eClass)
            {
                return eClass;
            }

            return null;
        }

        /// <summary>
        /// Returns the URI fragment that, when passed to <see cref="GetEObject(string)"/>, will return the given object.
        /// </summary>
        /// <param name="eObject">
        /// The object to identify
        /// </param>
        /// <returns>
        /// the URI fragment for the object.
        /// </returns>
        /// <remarks>
        /// The returned fragment is the name-based Ecore reference under which the object is registered in this
        /// resource (its <see cref="EObject.Identifier"/>), for example <c>recipe.ecore#//Recipe</c> for a class or
        /// <c>EStructuralFeature::recipe.ecore#//Recipe/ingredients</c> for a structural feature. This is exactly the
        /// reference string consumed by <see cref="GetEObject(string)"/>, so the round-trip
        /// <c>GetEObject(GetURIFragment(eObject))</c> returns the same instance.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="eObject"/> is null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <paramref name="eObject"/> is not contained in this resource and therefore cannot be turned
        /// into a resolvable URI fragment.
        /// </exception>
        public string GetURIFragment(EObject eObject)
        {
            if (eObject == null)
            {
                throw new ArgumentNullException(nameof(eObject));
            }

            var fragment = eObject.Identifier;

            if (string.IsNullOrEmpty(fragment) || !this.Cache.TryGetValue(fragment, out var cached) || !ReferenceEquals(cached, eObject))
            {
                throw new InvalidOperationException(
                    $"The provided '{eObject.GetType().Name}' is not contained in this resource and cannot be turned into a URI fragment.");
            }

            return fragment;
        }

        /// <summary>
        /// Returns the resolved object for the given URI fragment. 
        /// </summary>
        /// <remarks>
        /// The fragment encoding will typically be that produced by getURIFragment. The part in front of the '#' is the path of the file,
        /// relative to the file of this resource, or an address in the <see cref="ECoreNetto.Resource.ResourceSet.UriMap"/>. The part
        /// after the '#' is searched in that file only.
        /// </remarks>
        /// <param name="uriFragment">
        /// the fragment to resolve.
        /// </param>
        /// <returns>
        /// The resolved object for the given fragment, or null if it can't be resolved.
        /// </returns>
        public EObject? GetEObject(string uriFragment)
        {
            return this.GetEObject(uriFragment, string.Empty);
        }

        /// <summary>
        /// Returns the resolved object for the given URI fragment.
        /// </summary>
        /// <param name="uriFragment">
        /// the fragment to resolve.
        /// </param>
        /// <param name="alternativePrefix">
        /// The prefix of the identifier under which the object can be registered as well, or an empty string
        /// </param>
        /// <returns>
        /// The resolved object for the given fragment, or null if it can't be resolved.
        /// </returns>
        private EObject? GetEObject(string uriFragment, string alternativePrefix)
        {
            this.logger.LogTrace("Getting EObject for resources {0}", uriFragment);

            if (string.IsNullOrWhiteSpace(uriFragment))
            {
                throw new ArgumentException("The uri cannot be null or empty", nameof(uriFragment));
            }

            var knownObject = this.FindRegisteredObject(uriFragment, Unescape(uriFragment), alternativePrefix) ?? this.FindEcoreType(uriFragment);
            if (knownObject != null)
            {
                this.logger.LogTrace("EObject using uri fragment '{0}' found in cache or in ECore Types", uriFragment);

                return knownObject;
            }

            // load another resource
            // parse uri
            var uriFragments = uriFragment.Split('#');

            // the file part may carry a type prefix (e.g. 'EStructuralFeature::CompositeStructure.ecore' for an
            // eOpposite reference); strip it so only the '.ecore' file name is used to locate the sibling resource.
            var filePart = uriFragments[0];
            var typePrefix = string.Empty;
            var typePrefixIndex = filePart.LastIndexOf("::", StringComparison.Ordinal);
            if (typePrefixIndex >= 0)
            {
                typePrefix = filePart.Substring(0, typePrefixIndex + 2);
                filePart = filePart.Substring(typePrefixIndex + 2);
            }

            // the part after '#' is the in-document fragment: a name-based path ('//A/b'), a positional path
            // ('//@eClassifiers.3'), or a bare xmi:id. When there is no '#', the whole value may itself be a
            // bare xmi:id.
            var inDocumentFragment = uriFragments.Length > 1 ? uriFragments[1] : filePart;

            if (!Path.HasExtension(filePart) && !this.IsAddress(filePart))
            {
                // the fragment does not point at another resource file: resolve a positional path or an
                // xmi:id within this resource, otherwise it cannot be resolved.
                var localResolved = this.ResolveInDocumentFragment(inDocumentFragment);

                // the name of this file can have no extension as well
                if (localResolved == null && this.IsOwnFile(filePart))
                {
                    localResolved = this.ResolveStructuralFragment(inDocumentFragment);
                }

                if (localResolved == null)
                {
                    var message = $"The reference '{uriFragment}' could not be resolved in resource '{this.URI}'.";
                    this.AddError(message);
                    this.logger.LogTrace(message);
                }

                return localResolved;
            }

            var ecoreType = this.FindEcoreTypeByRelativePath(filePart, inDocumentFragment);
            if (ecoreType != null)
            {
                return ecoreType;
            }

            var resource = this.QueryReferencedResource(uriFragment, filePart);
            if (resource == null)
            {
                return null;
            }

            // the elements of a resource are registered under the name of its file, without the folder that the reference can have
            var identifierStart = $"{typePrefix}{Path.GetFileName(resource.URI.LocalPath)}#";

            // a positional path or an xmi:id is resolved structurally within the owning resource. That owning
            // resource is this resource itself for a same-file positional reference such as
            // 'file.ecore#//@eClassifiers.3', which carries the file name after reference rewriting.
            var resolved = resource.ResolveInDocumentFragment(inDocumentFragment)
                ?? resource.FindRegisteredObject(identifierStart + inDocumentFragment, identifierStart + Unescape(inDocumentFragment), alternativePrefix);

            // features and operations are registered with a prefix that an untyped reference does not have, and the numbers of
            // elements with the same name are counted per kind of element, so follow the path itself as well
            if (resolved == null)
            {
                resolved = resource.ResolveStructuralFragment(inDocumentFragment);
            }

            if (resolved == null)
            {
                var message = $"The reference '{uriFragment}' could not be resolved in resource '{resource.URI}'.";
                this.AddError(message);
                this.logger.LogTrace(message);
            }

            return resolved;
        }

        /// <summary>
        /// Finds an object of this resource by the identifier under which it is registered
        /// </summary>
        /// <param name="identifier">
        /// The identifier, as it is written in the reference
        /// </param>
        /// <param name="unescapedIdentifier">
        /// The identifier without escaped characters
        /// </param>
        /// <param name="alternativePrefix">
        /// The prefix that the identifier can have as well, or an empty string
        /// </param>
        /// <returns>
        /// The <see cref="EObject"/>, or null when it is not registered in this resource
        /// </returns>
        private EObject? FindRegisteredObject(string identifier, string unescapedIdentifier, string alternativePrefix)
        {
            if (this.Cache.TryGetValue(identifier, out var registeredObject))
            {
                return registeredObject;
            }

            if (unescapedIdentifier != identifier && this.Cache.TryGetValue(unescapedIdentifier, out registeredObject))
            {
                return registeredObject;
            }

            if (alternativePrefix.Length > 0 && this.Cache.TryGetValue(alternativePrefix + unescapedIdentifier, out registeredObject))
            {
                return registeredObject;
            }

            return null;
        }

        /// <summary>
        /// Finds a built-in Ecore type by exact key
        /// </summary>
        /// <param name="uriFragment">
        /// The type name preceded by a double slash, or the same text prefixed with the Ecore namespace URI or with the address of
        /// the Ecore file in Eclipse
        /// </param>
        /// <returns>
        /// The built-in type, or null when there is no such type
        /// </returns>
        /// <remarks>
        /// Stripping the prefix lets one exact lookup cover all forms. A substring match would mix up type names that
        /// share a prefix, for example EClass versus EClassifier, or EString versus EStringToStringMapEntry.
        /// </remarks>
        private EObject? FindEcoreType(string uriFragment)
        {
            var prefix = new[] { EcoreNamespacePrefix, EcorePluginPrefix }.FirstOrDefault(x => uriFragment.StartsWith(x, StringComparison.Ordinal));
            var ecoreTypeKey = prefix == null ? uriFragment : uriFragment.Substring(prefix.Length);

            return this.eCoreTypes.TryGetValue(ecoreTypeKey, out var ecoreType) ? ecoreType : null;
        }

        /// <summary>
        /// Queries the resource that a reference points at, and loads it when that is required
        /// </summary>
        /// <param name="uriFragment">
        /// The complete reference, used in the diagnostic message
        /// </param>
        /// <param name="filePart">
        /// The path of the file, relative to the file of this resource, or an address
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>, or null when its file does not exist or when there is no mapping for the address. That is
        /// recorded as an error.
        /// </returns>
        private Resource? QueryReferencedResource(string uriFragment, string filePart)
        {
            var resourceUri = this.QueryReferencedUri(filePart);

            this.logger.LogTrace("EObject not found in current resource, loading other resources: {0}", resourceUri);

            var resource = this.ResourceSet!.FindResource(resourceUri);

            // a resource that is still being loaded is used as it is, because files can refer to each other
            if (resource == null || (resource != this && resource.IsLoadRequired))
            {
                if (!ECoreNetto.Resource.ResourceSet.FileExists(resourceUri))
                {
                    // the referenced '.ecore' resource does not exist: record a descriptive diagnostic
                    // and report the reference as unresolved rather than throwing a raw FileNotFoundException
                    var message = resourceUri.IsFile
                        ? $"The reference '{uriFragment}' points at resource '{resourceUri.LocalPath}' which could not be found."
                        : $"The reference '{uriFragment}' points at address '{resourceUri.AbsoluteUri}', and no mapping to a file was found for it in the UriMap of the ResourceSet.";
                    this.AddError(message);
                    this.logger.LogTrace(message);

                    return null;
                }

                resource ??= this.ResourceSet.CreateResource(resourceUri);

                // annotations in many files can refer to the same file, that is not read again for each of them
                if (this.ResourceSet.FailuresInCurrentLoad.TryGetValue(resource, out var cause))
                {
                    // the inner exception only has the cause, so that the message does not grow with each file that fails because of it
                    throw new InvalidOperationException($"The file '{resourceUri.LocalPath}' could not be loaded. {cause}", new InvalidOperationException(cause));
                }

                // the failure is stored by the filter, that never catches the exception: many files can refer to each other in a chain,
                // and the exception would be thrown again for each of them
                try
                {
                    resource.Load(null);
                }
                catch (Exception exception) when (this.RememberFailure(resource, exception))
                {
                    throw;
                }
            }

            if (this.isLoading && resource != this)
            {
                this.referencedResources.Add(resource);
            }

            return resource;
        }

        /// <summary>
        /// Remembers that a resource could not be loaded, until the end of the outermost load that is in progress
        /// </summary>
        /// <param name="resource">
        /// The resource
        /// </param>
        /// <param name="exception">
        /// The exception that stopped the load of the resource
        /// </param>
        /// <returns>
        /// Always false, so that an exception filter does not catch the exception
        /// </returns>
        private bool RememberFailure(Resource resource, Exception exception)
        {
            this.ResourceSet!.FailuresInCurrentLoad[resource] = exception.GetBaseException().Message;

            return false;
        }

        /// <summary>
        /// Finds a built-in Ecore type that is referred to with a relative path between plug-ins, such as
        /// <c>../../org.eclipse.emf.ecore/model/Ecore.ecore#//EString</c>, when that file does not exist
        /// </summary>
        /// <param name="filePart">
        /// The path of the file, relative to the file of this resource
        /// </param>
        /// <param name="inDocumentFragment">
        /// The part of the reference after the '#'
        /// </param>
        /// <returns>
        /// The built-in type, or null when the path is not that of the Ecore file or when there is no such type
        /// </returns>
        private EObject? FindEcoreTypeByRelativePath(string filePart, string inDocumentFragment)
        {
            var isEcoreAddress = this.ResourceSet!.UriConverter.QueryAddresses(this.URI)
                .Any(address => new Uri(address, filePart).AbsoluteUri + "#" == EcorePluginPrefix);

            return isEcoreAddress && !ECoreNetto.Resource.ResourceSet.FileExists(new Uri(new Uri(this.URI.AbsoluteUri), filePart))
                ? this.FindEcoreType(EcorePluginPrefix + inDocumentFragment)
                : null;
        }

        /// <summary>
        /// Queries the <see cref="Uri"/> of the file that a reference points at
        /// </summary>
        /// <param name="filePart">
        /// The path of the file, relative to the file of this resource, or an address
        /// </param>
        /// <returns>
        /// The <see cref="Uri"/> of the file, or the address when there is no mapping for it
        /// </returns>
        private Uri QueryReferencedUri(string filePart)
        {
            var resourceSet = this.ResourceSet!;

            // resolve the file part against the current resource URI (proper URI resolution handles escaped
            // path segments and any file extension without hardcoded string manipulation). The absolute form is used,
            // because a Uri that is created from a file path would escape the escaped characters of the file part again.
            var resourceUri = resourceSet.UriConverter.Normalize(new Uri(new Uri(this.URI.AbsoluteUri), filePart));

            if (IsAvailable(resourceUri))
            {
                return resourceUri;
            }

            // a relative path between plug-ins is relative to their addresses, because their folders can be in different places
            return resourceSet.UriConverter.QueryAddresses(this.URI)
                .Select(address => resourceSet.UriConverter.Normalize(new Uri(address, filePart)))
                .FirstOrDefault(IsAvailable) ?? resourceUri;

            bool IsAvailable(Uri uri)
            {
                return resourceSet.FindResource(uri) != null || ECoreNetto.Resource.ResourceSet.FileExists(uri);
            }
        }

        /// <summary>
        /// Queries whether the file part of a reference is the name of the file of this resource
        /// </summary>
        /// <param name="filePart">
        /// The part of the reference in front of the '#'
        /// </param>
        /// <returns>
        /// true when it is empty, or the name of the file of this resource
        /// </returns>
        private bool IsOwnFile(string filePart)
        {
            if (filePart.Length == 0)
            {
                return true;
            }

            return this.URI != null && Unescape(filePart) == Path.GetFileName(this.URI.LocalPath);
        }

        /// <summary>
        /// Queries whether the file part of a reference is an address, such as <c>http://www.example.org/base</c>
        /// </summary>
        /// <param name="filePart">
        /// The part of the reference in front of the '#'
        /// </param>
        /// <returns>
        /// true when it is an address that can be mapped, false when it is a path or an <c>xmi:id</c>
        /// </returns>
        private bool IsAddress(string filePart)
        {
            // an xmi:id can contain a colon, but not a slash
            return this.ResourceSet != null
                && filePart.Contains(":/")
                && Uri.TryCreate(filePart, UriKind.Absolute, out var uri)
                && !uri.IsFile;
        }

        /// <summary>
        /// Replaces the escaped characters of a reference, such as <c>%20</c>, by the characters themselves
        /// </summary>
        /// <param name="text">
        /// The text of the reference
        /// </param>
        /// <returns>
        /// The text without escaped characters
        /// </returns>
        private static string Unescape(string text)
        {
            return text.IndexOf('%') < 0 ? text : Uri.UnescapeDataString(text);
        }

        /// <summary>
        /// Resolves the given <paramref name="uriFragment"/> and returns it typed as <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">
        /// The expected <see cref="EObject"/> subtype of the resolved object.
        /// </typeparam>
        /// <param name="uriFragment">
        /// the fragment to resolve.
        /// </param>
        /// <returns>
        /// The resolved object, typed as <typeparamref name="T"/>.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the <paramref name="uriFragment"/> cannot be resolved, or resolves to an object
        /// that is not a <typeparamref name="T"/>. The exception message names the offending fragment, and the cause when it is known.
        /// </exception>
        public T GetEObject<T>(string uriFragment) where T : EObject
        {
            var eObject = this.FindEObject<T>(uriFragment, out var message);

            if (eObject == null)
            {
                throw new InvalidOperationException(message);
            }

            return eObject;
        }

        /// <summary>
        /// Resolves a reference that an element in this resource has to another element
        /// </summary>
        /// <typeparam name="T">
        /// The expected <see cref="EObject"/> subtype of the resolved object.
        /// </typeparam>
        /// <param name="owner">
        /// The element that has the reference.
        /// </param>
        /// <param name="uriFragment">
        /// The reference.
        /// </param>
        /// <returns>
        /// The resolved object, or null when it can't be resolved and the <paramref name="owner"/> is inside an annotation. The model
        /// can be used without the contents of an annotation, so that is recorded as an error and does not stop the load.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the reference can't be resolved and the <paramref name="owner"/> is not inside an annotation.
        /// </exception>
        internal T? ResolveReference<T>(EObject owner, string uriFragment) where T : EObject
        {
            var errorCount = this.errors.Count;
            T? eObject;
            string message;

            try
            {
                eObject = this.FindEObject<T>(uriFragment, out message);
            }
            catch (Exception exception) when (IsInsideAnnotation(owner))
            {
                // the file exists but can't be loaded, whatever the reason is, or its address is not valid
                this.AddError($"The reference '{uriFragment}' could not be resolved. {exception.Message}");

                return null;
            }

            if (eObject != null)
            {
                return eObject;
            }

            if (!IsInsideAnnotation(owner))
            {
                throw new InvalidOperationException(message);
            }

            // the cause can be recorded already, for example a file that does not exist
            if (this.errors.Count == errorCount)
            {
                this.AddError(message);
            }

            return null;
        }

        /// <summary>
        /// Queries whether an element is contained by an annotation, directly or indirectly
        /// </summary>
        /// <param name="eObject">
        /// The element.
        /// </param>
        /// <returns>
        /// true when one of the containers is an <see cref="EAnnotation"/>
        /// </returns>
        internal static bool IsInsideAnnotation(EObject eObject)
        {
            var container = eObject.EContainer;

            while (container != null && container is not EAnnotation)
            {
                container = container.EContainer;
            }

            return container != null;
        }

        /// <summary>
        /// Finds the object that a reference points at, when it has the expected type
        /// </summary>
        /// <typeparam name="T">
        /// The expected <see cref="EObject"/> subtype of the resolved object.
        /// </typeparam>
        /// <param name="uriFragment">
        /// The reference.
        /// </param>
        /// <param name="message">
        /// The description of the problem, or an empty string when the object is found.
        /// </param>
        /// <returns>
        /// The resolved object, or null when it can't be resolved or has another type.
        /// </returns>
        private T? FindEObject<T>(string uriFragment, out string message) where T : EObject
        {
            // the reference to a type parameter does not tell whether it belongs to a class or to an operation
            var alternativePrefix = typeof(T) == typeof(ETypeParameter) ? "EOperation::" : string.Empty;

            var errorCount = this.errors.Count;
            var eObject = this.GetEObject(uriFragment, alternativePrefix);

            if (eObject is not T typedEObject)
            {
                // the cause, for example a file that does not exist, is the last error that was recorded
                var cause = eObject == null && this.errors.Count > errorCount ? $" {this.errors[this.errors.Count - 1].Message}" : string.Empty;

                message = $"The reference '{uriFragment}' could not be resolved to a '{typeof(T).Name}'; " +
                    $"it resolved to '{(eObject == null ? "null (unresolved)" : eObject.GetType().Name)}'.{cause}";

                return null;
            }

            message = string.Empty;

            return typedEObject;
        }

        /// <summary>
        /// Resolves an in-document URI fragment against this resource: a positional path of the
        /// <c>//@feature.index</c> form, or a bare <c>xmi:id</c>.
        /// </summary>
        /// <param name="fragment">
        /// The in-document fragment (the part after '#', or the whole value when there is no '#').
        /// </param>
        /// <returns>
        /// The resolved <see cref="EObject"/>, or null when the fragment is not a positional path or a
        /// known <c>xmi:id</c>. Pure name-based paths return null here because they are already resolved
        /// through the identifier cache.
        /// </returns>
        private EObject? ResolveInDocumentFragment(string fragment)
        {
            if (string.IsNullOrEmpty(fragment))
            {
                return null;
            }

            if (fragment[0] == '/')
            {
                // a '/'-rooted path. Pure name paths are already covered by the identifier cache; only the
                // positional '@feature.index' form needs structural navigation here.
                return fragment.IndexOf('@') >= 0 ? this.ResolveStructuralFragment(fragment) : null;
            }

            // a fragment without a leading slash is an intrinsic xmi:id
            return this.idToEObject.TryGetValue(fragment, out var byId) ? byId : null;
        }

        /// <summary>
        /// Navigates a structural URI fragment from the root of this resource, segment by segment. A segment is a position,
        /// as in <c>//@eClassifiers.3/@eStructuralFeatures.1</c>, a name, as in <c>//Class/feature</c>, or the source of an
        /// annotation, as in <c>//Class/%duplicates%/feature</c>. This mirrors EMF's <c>eObjectForURIFragmentSegment</c>.
        /// </summary>
        /// <param name="fragment">
        /// The path, starting with a leading slash.
        /// </param>
        /// <returns>
        /// The resolved <see cref="EObject"/>, or null when the path does not address an existing object.
        /// </returns>
        private EObject? ResolveStructuralFragment(string fragment)
        {
            // 'fragment' has a leading slash: split yields an empty first element (before that slash), then the
            // resource root-position segment, then the navigation segments.
            var parts = fragment.Split('/');
            if (parts.Length < 2 || parts[0].Length != 0)
            {
                return null;
            }

            var rootSegment = parts[1];
            if (rootSegment.Length != 0 && rootSegment != "0")
            {
                // a non-zero resource root position addresses a second root object; ECoreNetto resources are
                // single-root, so this cannot be resolved.
                return null;
            }

            var current = this.QueryRootObject();

            for (var i = 2; i < parts.Length && current != null; i++)
            {
                if (parts[i].Length == 0)
                {
                    return null;
                }

                if (parts[i][0] == '@')
                {
                    current = NavigateContainmentSegment(current, parts[i]);
                }
                else
                {
                    current = NavigateNameSegment(current, parts[i]);
                }
            }

            return current;
        }

        /// <summary>
        /// Returns the root object of this resource, i.e. the object at position 0 of its contents.
        /// </summary>
        /// <returns>
        /// The root <see cref="EObject"/>, or null when the resource has no contents.
        /// </returns>
        /// <remarks>
        /// While the resource is still being loaded its <see cref="Contents"/> are not yet populated, so the
        /// root is taken as the single cached object that has no container.
        /// </remarks>
        private EObject? QueryRootObject()
        {
            if (this.Contents.Count > 0)
            {
                return this.Contents[0];
            }

            return this.Cache.Values.FirstOrDefault(o => o.EContainer == null);
        }

        /// <summary>
        /// Resolves a single positional navigation segment of the <c>@feature.index</c> form against the
        /// given owner, returning the child at that index of the named containment feature. A feature that has one value
        /// has no index, as in <c>@eGenericType</c>.
        /// </summary>
        /// <param name="owner">
        /// The object the segment is navigated from.
        /// </param>
        /// <param name="segment">
        /// The <c>@feature.index</c> or <c>@feature</c> segment.
        /// </param>
        /// <returns>
        /// The addressed child, or null when the segment is malformed, names an unknown containment feature,
        /// or the index is out of range.
        /// </returns>
        private static EObject? NavigateContainmentSegment(EObject owner, string segment)
        {
            var body = segment.Substring(1);
            var separator = body.LastIndexOf('.');
            if (separator < 0)
            {
                return QuerySingleContainment(owner, body);
            }

            var featureName = body.Substring(0, separator);
            if (!int.TryParse(body.Substring(separator + 1), out var index) || index < 0)
            {
                return null;
            }

            if (featureName == "contents" && owner is EAnnotation annotation)
            {
                return annotation.FindContent(index);
            }

            var containment = QueryContainmentList(owner, featureName);
            if (containment == null || index >= containment.Count)
            {
                return null;
            }

            return containment[index];
        }

        /// <summary>
        /// Returns the object in the containment feature named <paramref name="featureName"/>, for a feature that has one value.
        /// </summary>
        /// <param name="owner">
        /// The object whose containment feature is requested.
        /// </param>
        /// <param name="featureName">
        /// The Ecore name of the containment feature.
        /// </param>
        /// <returns>
        /// The contained object, or null when there is none or when the owner has no such feature.
        /// </returns>
        private static EObject? QuerySingleContainment(EObject owner, string featureName)
        {
            switch (owner)
            {
                case ETypedElement typedElement when featureName == "eGenericType":
                    return typedElement.EGenericType;
                case EGenericType genericType when featureName == "eUpperBound":
                    return genericType.EUpperBound;
                case EGenericType genericType when featureName == "eLowerBound":
                    return genericType.ELowerBound;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Resolves a single name segment against the given owner. The second element with the same name has the segment
        /// <c>name.1</c>, the third <c>name.2</c>, and so on.
        /// </summary>
        /// <param name="owner">
        /// The object the segment is navigated from.
        /// </param>
        /// <param name="segment">
        /// The segment, with escaped characters.
        /// </param>
        /// <returns>
        /// The addressed element, or null when the owner does not contain it.
        /// </returns>
        private static EObject? NavigateNameSegment(EObject owner, string segment)
        {
            var annotationEnd = segment.LastIndexOf('%');

            if (segment[0] == '%' && annotationEnd > 0 && (annotationEnd == segment.Length - 1 || segment[annotationEnd + 1] == '.'))
            {
                return NavigateAnnotationSegment(owner, segment, annotationEnd);
            }

            var name = segment;
            var separator = segment.LastIndexOf('.');

            // the part after the dot is a part of the name when it is not a number
            if (separator >= 0 && int.TryParse(segment.Substring(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var position))
            {
                name = segment.Substring(0, separator);
            }
            else
            {
                position = 0;
            }

            // a percent sign alone is the segment of an element without a name
            if (name == "%")
            {
                return QueryNamedContents(owner).Where(x => x.Name == null).ElementAtOrDefault(position);
            }

            name = Unescape(name);

            return QueryNamedContents(owner).Where(x => x.Name == name).ElementAtOrDefault(position);
        }

        /// <summary>
        /// Resolves a single segment that addresses an annotation, such as <c>%duplicates%</c>, against the given owner. The second
        /// annotation with the same source has the segment <c>%duplicates%.1</c>, and an annotation without a source <c>%%%</c>.
        /// </summary>
        /// <param name="owner">
        /// The object the segment is navigated from.
        /// </param>
        /// <param name="segment">
        /// The segment, with escaped characters.
        /// </param>
        /// <param name="annotationEnd">
        /// The position of the last percent sign in the segment.
        /// </param>
        /// <returns>
        /// The addressed annotation, or null when the owner does not have it.
        /// </returns>
        private static EObject? NavigateAnnotationSegment(EObject owner, string segment, int annotationEnd)
        {
            var position = 0;

            if (annotationEnd < segment.Length - 1 && !int.TryParse(segment.Substring(annotationEnd + 2), NumberStyles.None, CultureInfo.InvariantCulture, out position))
            {
                return null;
            }

            if (owner is not EModelElement modelElement)
            {
                return null;
            }

            var source = segment.Substring(1, annotationEnd - 1);

            if (source == "%")
            {
                source = null;
            }
            else
            {
                source = Unescape(source);
            }

            return EAnnotation.QueryAnnotations(modelElement).Where(x => x.Source == source).ElementAtOrDefault(position);
        }

        /// <summary>
        /// Queries the named elements that are contained by an object, in the order in which EMF counts elements with the same name.
        /// </summary>
        /// <param name="owner">
        /// The object whose contents are requested.
        /// </param>
        /// <returns>
        /// The contained elements, or an empty list when the object can't have any.
        /// </returns>
        private static IEnumerable<ENamedElement> QueryNamedContents(EObject owner)
        {
            switch (owner)
            {
                case EPackage package:
                    return package.EClassifiers.Concat<ENamedElement>(package.ESubPackages);
                case EClass eClass:
                    return eClass.ETypeParameters.Concat<ENamedElement>(eClass.EOperations).Concat(eClass.EStructuralFeatures);
                case EEnum eEnum:
                    return eEnum.ETypeParameters.Concat<ENamedElement>(eEnum.ELiterals);
                case EClassifier classifier:
                    return classifier.ETypeParameters;
                case EOperation operation:
                    return operation.ETypeParameters.Concat<ENamedElement>(operation.EParameters);
                case EAnnotation annotation:
                    return annotation.Contents.OfType<ENamedElement>();
                default:
                    return Enumerable.Empty<ENamedElement>();
            }
        }

        /// <summary>
        /// Returns the ordered containment list of <paramref name="owner"/> for the containment feature named
        /// <paramref name="featureName"/>, or null when the owner has no such containment feature.
        /// </summary>
        /// <param name="owner">
        /// The object whose containment feature is requested.
        /// </param>
        /// <param name="featureName">
        /// The Ecore name of the containment feature (e.g. <c>eClassifiers</c>, <c>eStructuralFeatures</c>).
        /// </param>
        /// <returns>
        /// The containment list, or null.
        /// </returns>
        private static IReadOnlyList<EObject>? QueryContainmentList(EObject owner, string featureName)
        {
            switch (featureName)
            {
                case "eAnnotations":
                    return (owner as EModelElement)?.EAnnotations;
                case "details":
                    return (owner as EAnnotation)?.DetailEntries;
                case "eSubpackages":
                    return (owner as EPackage)?.ESubPackages;
                case "eClassifiers":
                    return (owner as EPackage)?.EClassifiers;
                case "eStructuralFeatures":
                    return (owner as EClass)?.EStructuralFeatures;
                case "eOperations":
                    return (owner as EClass)?.EOperations;
                case "eGenericSuperTypes":
                    return (owner as EClass)?.EGenericSuperTypes;
                case "eLiterals":
                    return (owner as EEnum)?.ELiterals;
                case "eParameters":
                    return (owner as EOperation)?.EParameters;
                case "eGenericExceptions":
                    return (owner as EOperation)?.EGenericExceptions;
                case "eTypeParameters":
                    return (owner as EClassifier)?.ETypeParameters ?? (owner as EOperation)?.ETypeParameters;
                case "eTypeArguments":
                    return (owner as EGenericType)?.ETypeArguments;
                case "eBounds":
                    return (owner as ETypeParameter)?.EBounds;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Saves the resource using the specified options.
        /// </summary>
        /// <remarks>
        /// Options are handled generically as feature-to-setting entries; the resource will ignore options it doesn't recognize.
        /// </remarks>
        /// <param name="options">
        /// The save options.
        /// </param>
        public void Save(Dictionary<object, object>? options)
        {
            this.logger.LogWarning("Saving an Ecore model to file is not yet supported");

            throw new NotImplementedException();
        }

        /// <summary>
        /// Loads the resource using the specified options. 
        /// </summary>
        /// <remarks>
        /// Options are handled generically as feature-to-setting entries; the resource will ignore options it doesn't recognize.
        /// When the load fails because the file is missing, malformed or nested too deeply, a descriptive <see cref="Diagnostic"/> is
        /// recorded in <see cref="Errors"/> before the exception is surfaced. A failed load leaves no content behind, neither in this
        /// resource nor in the resources that were loaded along with it, so that the load can be tried again.
        /// </remarks>
        /// <param name="options">
        /// The load options
        /// </param>
        /// <returns>
        /// The top-level <see cref="EPackage"/> contained by the resource.
        /// </returns>
        /// <exception cref="FileNotFoundException">
        /// If the resource's file could not be found.
        /// </exception>
        /// <exception cref="System.Xml.XmlException">
        /// If the resource's file is not well-formed XML.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// If the elements in the resource's file, or the files that refer to each other, are nested too deeply for the stack of the
        /// current thread.
        /// </exception>
        public EPackage Load(Dictionary<object, object>? options)
        {
            if (this.isLoaded)
            {
                // the resource is already loaded; return its root package without re-parsing (loading twice
                // would duplicate cache keys). This makes create-then-load loops over a ResourceSet safe.
                return (EPackage)this.Contents[0];
            }

            var sw = Stopwatch.StartNew();

            var loadedResources = this.ResourceSet?.ResourcesInCurrentLoad ?? new List<Resource>();
            var firstIndex = loadedResources.Count;
            loadedResources.Add(this);

            this.warnings.Clear();
            this.errors.Clear();
            this.isLoading = true;

            EPackage package;

            try
            {
                var parser = new ECoreParser(this, this.loggerFactory);
                package = parser.ParseXml();

                this.Contents.Add(package);
                this.isLoaded = true;
            }
            finally
            {
                this.isLoading = false;

                if (!this.isLoaded)
                {
                    // a resource that was loaded along with this one can refer to objects of this one
                    foreach (var loadedResource in loadedResources.Skip(firstIndex))
                    {
                        loadedResource.ClearContent();
                    }
                }

                if (firstIndex == 0)
                {
                    this.ResourceSet?.FailuresInCurrentLoad.Clear();
                }

                if (!this.isLoaded || firstIndex == 0)
                {
                    loadedResources.RemoveRange(firstIndex, loadedResources.Count - firstIndex);
                }
            }

            this.logger.LogInformation("Package: '{0}' with prefix {1} and uri {2} loaded in {3} [ms]",
                package.Name, package.NsPrefix, package.NsUri, sw.ElapsedMilliseconds);

            return package;
        }

        /// <summary>
        /// Gets or sets a value indicating whether modification tracking is enabled. 
        /// </summary>
        /// <remarks>
        /// If modification tracking is enabled, each object of the resource must be adapted in order to listen for changes. This will make the processing of attached and detached significantly more expensive. as well as all model editing, in general
        /// </remarks>
        public bool IsTrackingModification { get; set; }

        /// <summary>
        /// Returns whether the resource is loaded. 
        /// </summary>
        /// <returns>
        /// <remarks>
        /// This will be false when the resource is first created and will be set to false, when the resource
        /// is unloaded. It will be set to true when the resource is loaded and when contents are first added
        /// to a resource that isn't loaded. Calling clear for the contents of a resource that isn't loaded,
        /// will set the resource to be loaded; this is the simplest way to create an empty resource that's
        /// considered loaded
        /// </remarks>
        /// whether the resource is loaded.
        /// </returns>
        public bool IsLoaded()
        {
            return this.isLoaded;
        }

        /// <summary>
        /// Clears the contents, errors, and warnings of the resource and marks it as unloaded. The loaded resources in the same
        /// <see cref="ResourceSet"/> that refer to this resource, directly or through other resources, are unloaded as well.
        /// </summary>
        /// <remarks>
        /// A resource that refers to an unloaded resource would keep the objects from before the unload. The resources remain in the
        /// resource set, and can be subsequently reloaded. Objects that were queried before the unload are not updated.
        /// </remarks>
        public void UnLoad()
        {
            var resourcesToUnload = new Queue<Resource>();
            resourcesToUnload.Enqueue(this);

            while (resourcesToUnload.Count > 0)
            {
                var resource = resourcesToUnload.Dequeue();
                resource.ClearContent();
                resource.warnings.Clear();
                resource.errors.Clear();

                if (this.ResourceSet == null)
                {
                    continue;
                }

                foreach (var referringResource in this.ResourceSet.Resources.Where(x => x.isLoaded && x.referencedResources.Contains(resource)))
                {
                    resourcesToUnload.Enqueue(referringResource);
                }
            }
        }

        /// <summary>
        /// Clears the contents of the resource, including the registered identifiers, and marks it as unloaded. The
        /// errors and warnings are kept.
        /// </summary>
        private void ClearContent()
        {
            this.Contents.Clear();
            this.Cache.Clear();
            this.DuplicateCounts.Clear();
            this.idToEObject.Clear();
            this.referencedResources.Clear();
            this.isLoaded = false;
        }

        /// <summary>
        /// Records an error <see cref="Diagnostic"/> that was encountered while loading the resource.
        /// </summary>
        /// <param name="message">
        /// The translated message describing the issue.
        /// </param>
        /// <remarks>
        /// The diagnostic is exposed through <see cref="Errors"/>. The source location is the URI of this
        /// resource; line and column are not available once parsing has reached the property-resolution phase.
        /// </remarks>
        internal void AddError(string message)
        {
            this.errors.Add(new Diagnostic(0, 0, this.URI?.AbsoluteUri ?? string.Empty, message));
        }

        /// <summary>
        /// Records a warning <see cref="Diagnostic"/> that was encountered while loading the resource.
        /// </summary>
        /// <param name="message">
        /// The message describing the issue.
        /// </param>
        /// <remarks>
        /// The diagnostic is exposed through <see cref="Warnings"/>. It has no line and column.
        /// </remarks>
        internal void AddWarning(string message)
        {
            this.warnings.Add(new Diagnostic(0, 0, this.URI?.AbsoluteUri ?? string.Empty, message));
        }

        /// <summary>
        /// Registers the given <see cref="EObject"/> under its intrinsic <c>xmi:id</c> so that a bare
        /// <c>xmi:id</c> URI fragment can be resolved to it.
        /// </summary>
        /// <param name="id">
        /// The <c>xmi:id</c> value carried by <paramref name="eObject"/>.
        /// </param>
        /// <param name="eObject">
        /// The object to register.
        /// </param>
        /// <remarks>
        /// The first registration for a given <paramref name="id"/> wins. A duplicate <c>xmi:id</c> is
        /// invalid, but recording it must not abort the load, so later duplicates are ignored.
        /// </remarks>
        internal void RegisterEObjectId(string id, EObject eObject)
        {
            if (!this.idToEObject.ContainsKey(id))
            {
                this.idToEObject.Add(id, eObject);
            }
        }

        /// <summary>
        /// Gets an <see cref="IEnumerable{String}"/> of the errors in the resource;
        /// </summary>
        /// <remarks>
        /// These will typically be produced as the resource is loaded.
        /// </remarks>
        public IEnumerable<Diagnostic> Errors => this.errors;

        /// <summary>
        /// Gets an <see cref="IEnumerable{String}"/> of the warnings in the resource;
        /// </summary>
        /// <remarks>
        /// These will typically be produced as the resource is loaded. 
        /// </remarks>
        public IEnumerable<Diagnostic> Warnings => this.warnings;

    }
}
