// ------------------------------------------------------------------------------------------------
// <copyright file="ResourceSet.cs" company="Starion Group S.A.">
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
    using System.IO;
    using System.Linq;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// A collection of related persistent documents. 
    /// </summary>
    /// <remarks>
    /// A resource set manages a collection of related resources and produces notification for changes to that collection. 
    /// It provides a tree of contents. A collection of adapter factories supports adapter lookup via registered adapter factory.
    /// A resource can be created or demand loaded into the collection. The registry of resource factories can be configured to create resources 
    /// of the appropriate type. A proxy can be resolved by the resource set, and may cause the demand load of a resource. 
    /// Default load options are used during demand load. A URI converter can be configured to normalize URIs for comparison and to 
    /// monitor access to the backing store. Clients must extend the default implementation, since methods can and will be added to this API. 
    /// </remarks>
    public class ResourceSet : Notifier
    {
        /// <summary>
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </summary>
        private readonly ILoggerFactory? loggerFactory;

        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<ResourceSet> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ResourceSet"/> class.
        /// </summary>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public ResourceSet(ILoggerFactory? loggerFactory = null)
        {
            this.loggerFactory = loggerFactory;

            this.logger = this.loggerFactory == null ? NullLogger<ResourceSet>.Instance : this.loggerFactory.CreateLogger<ResourceSet>();

            this.Resources = new List<Resource>();
            this.UriMap = new Dictionary<Uri, Uri>();
            this.UriConverter = new UriConverter(this.UriMap);
        }

        /// <summary>
        /// Gets the direct Resources being managed.
        /// </summary>
        /// <remarks>
        /// A resource added to this list will be contained by this resource set. If it was previously contained by a resource set, it will have been removed.
        /// </remarks>
        /// <returns>
        /// the resources.
        /// </returns>
        public List<Resource> Resources { get; private set; }

        /// <summary>
        /// Gets the map from an address, or the start of an address, to the file or folder where it can be found.
        /// </summary>
        /// <remarks>
        /// With the key <c>platform:/plugin/org.example/</c> and the value <c>file:///C:/metamodels/example/</c>, a reference to
        /// <c>platform:/plugin/org.example/model/base.ecore</c> is resolved in <c>C:/metamodels/example/model/base.ecore</c>. The slash at
        /// the end is optional. When several keys match, the longest one is used. The keys and values have to be absolute, and the values
        /// have to be files or folders. The built-in Ecore types do not need a mapping. A change does not affect resources that are
        /// already loaded.
        /// </remarks>
        public IDictionary<Uri, Uri> UriMap { get; }

        /// <summary>
        /// Gets the converter that converts addresses to files, using the <see cref="UriMap"/>
        /// </summary>
        internal UriConverter UriConverter { get; }

        /// <summary>
        /// Gets the resources whose load has started, in that order, since the start of the outermost load that is in progress. It is
        /// empty when nothing is being loaded.
        /// </summary>
        internal List<Resource> ResourcesInCurrentLoad { get; } = new List<Resource>();

        /// <summary>
        /// Gets the resources that could not be loaded since the start of the outermost load that is in progress, with the message
        /// of the cause. It is empty when nothing is being loaded.
        /// </summary>
        internal Dictionary<Resource, string> FailuresInCurrentLoad { get; } = new Dictionary<Resource, string>();

        /// <summary>
        /// Creates a new resource, of the appropriate type, and returns it.
        /// </summary>
        /// <param name="uri">
        /// the <see cref="Uri"/> of the resource to create.
        /// </param>
        /// <returns>
        /// a new resource, or the resource already registered for <paramref name="uri"/> when one exists.
        /// </returns>
        /// <remarks>
        /// If a resource with the same URI is already contained in the set (for example because it was
        /// demand-loaded as a dependency of another resource), the existing resource is returned rather than
        /// registering a duplicate. Duplicate URIs would break URI-based lookups for the whole set. An address in the
        /// <see cref="UriMap"/> is converted, so that the resource has the <see cref="Uri"/> of its file.
        /// </remarks>
        public Resource CreateResource(Uri uri)
        {
            if (uri == null)
            {
                throw new ArgumentNullException(nameof(uri));
            }

            uri = this.UriConverter.Normalize(uri);

            var existing = this.FindResource(uri);
            if (existing != null)
            {
                this.logger.LogInformation("Returning the existing resource for uri: {0}", uri);

                return existing;
            }

            this.logger.LogInformation("Creating resource for uri: {0}", uri);

            var resource = new Resource(this.loggerFactory)
            {
                URI = uri
            };

            this.Resources.Add(resource);
            resource.ResourceSet = this;
            return resource;
        }

        /// <summary>
        /// Finds the resource that is registered for a URI
        /// </summary>
        /// <param name="uri">
        /// the <see cref="Uri"/> of the resource to find.
        /// </param>
        /// <returns>
        /// the resource, or null when there is none for the <paramref name="uri"/>.
        /// </returns>
        /// <remarks>
        /// The comparison of <see cref="Uri"/> ignores the case of Windows file paths, so that a file is not registered twice. The
        /// absolute forms are compared, because a <see cref="Uri"/> that is created from a file path is escaped differently.
        /// </remarks>
        internal Resource? FindResource(Uri uri)
        {
            return this.Resources.FirstOrDefault(resource =>
                resource.URI != null
                && string.Equals(resource.URI.AbsoluteUri, uri.AbsoluteUri, StringComparison.OrdinalIgnoreCase)
                && new Uri(resource.URI.AbsoluteUri) == new Uri(uri.AbsoluteUri));
        }

        /// <summary>
        /// Queries whether a <see cref="Uri"/> points at a file that exists on disk
        /// </summary>
        /// <param name="uri">
        /// the <see cref="Uri"/>
        /// </param>
        /// <returns>
        /// true when the file exists, false when it doesn't or when the <paramref name="uri"/> is another kind of address
        /// </returns>
        internal static bool FileExists(Uri uri)
        {
            return uri.IsFile && File.Exists(uri.LocalPath);
        }

        /// <summary>
        /// Returns a tree iterator that iterates over all the direct resources and over the content tree of each.
        /// </summary>
        /// <returns>
        /// a tree iterator that iterates over all contents.
        /// </returns>
        public IEnumerable<Notifier> AllContents()
        {
            return this.Resources.SelectMany(resource => resource.AllContents());
        }

        /// <summary>
        /// Returns the object resolved by the URI.
        /// </summary>
        /// <param name="uri">
        /// The URI to resolve.
        /// </param>
        /// <param name="loadOnDemand">
        /// whether to create and load the resource, if it doesn't already exists.
        /// </param>
        /// <returns>
        /// the object resolved by the URI, or null if there isn't one.
        /// </returns>
        public EObject EObject(Uri uri, bool loadOnDemand)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Returns the resource resolved by the URI.
        /// </summary>
        /// <param name="uri">
        /// the URI to resolve. An address in the <see cref="UriMap"/> is converted.
        /// </param>
        /// <param name="loadOnDemand">
        /// whether to create and load the resource, if it doesn't already exist, and to load an existing resource that isn't loaded,
        /// for example after a failed load. The resource is only demand-loaded when the <paramref name="uri"/> points at a file that
        /// exists on disk.
        /// </param>
        /// <returns>
        /// the resource resolved by the URI, or null if there isn't one, and it's not being demand loaded.
        /// </returns>
        public Resource? Resource(Uri uri, bool loadOnDemand)
        {
            if (uri == null)
            {
                throw new ArgumentNullException(nameof(uri));
            }

            uri = this.UriConverter.Normalize(uri);

            var existing = this.FindResource(uri);
            if (existing != null)
            {
                if (loadOnDemand && existing.IsLoadRequired && FileExists(uri))
                {
                    existing.Load(null);
                }

                return existing;
            }

            if (loadOnDemand)
            {
                if (!FileExists(uri))
                {
                    this.logger.LogTrace(
                        "The resource for uri '{0}' could not be demand-loaded because the file does not exist", uri);

                    return null;
                }

                var resource = this.CreateResource(uri);
                resource.Load(null);

                return resource;
            }

            return null;
        }
    }
}
