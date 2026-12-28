// ------------------------------------------------------------------------------------------------
// <copyright file="EReference.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using System.Collections.Generic;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// A representation of the model object <see cref="EReference"/>. 
    /// </summary>
    /// <remarks>
    /// <see cref="EReference"/> is used in modeling associations between classes. it models one end of such an association. Like attributes, 
    /// references are identified by name and have a type. However, this type must be the <see cref="EClass"/> at the other end of the 
    /// association.
    /// </remarks>
    public class EReference : EStructuralFeature
    {
        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EReference> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EReference"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        public EReference(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.logger = loggerFactory == null ? NullLogger<EReference>.Instance : loggerFactory.CreateLogger<EReference>();

            this.IsResolveProxies = true;
            this.EKeys = new List<EAttribute>();
        }

        /// <summary>
        /// Gets a value indicating whether containment.
        /// </summary>
        /// <remarks>
        /// Containment applies only for references. A containment reference always
        /// has an implicit opposite, even if there is no explicit opposite and that
        /// opposite is effectively a view on EObject.eContainer().
        /// Whenever an object is added to a containment reference, it will be removed
        /// from any other containment reference currently holding it.
        /// That’s because an object can only have one container,so adding it to a
        /// new container must remove it from the old container.
        /// </remarks>
        public bool IsContainment { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this <see cref="EReference"/> refers to the container of an object, which is the
        /// case when its <see cref="EOpposite"/> is a containment reference
        /// </summary>
        /// <remarks>
        /// The value is calculated each time, because the <see cref="EOpposite"/> can be read later than this
        /// <see cref="EReference"/>. An attribute <c>container</c> in an .ecore file is ignored.
        /// </remarks>
        public bool IsContainer => this.EOpposite is { IsContainment: true };

        /// <summary>
        /// Gets a value indicating whether resolve proxies.
        /// </summary>
        /// <remarks>
        /// ResolveProxies only applies to both containment or non-containment references,
        /// but the generator respects them in the latter case only if ‘Containment Proxies’
        /// are set to true in the generator. ResolveProxies implies that the reference may
        /// span documents, and therefore needs proxy checking and resolution in the get
        /// accessor. You can optimize the generated get pattern for references that you
        /// know will never be used in a cross document scenario by setting resolveProxies
        /// to false. In that case, the generated get method will be optimally efficient.
        /// </remarks>
        public bool IsResolveProxies { get; private set; }

        /// <summary>
        /// Gets the e opposite.
        /// </summary>
        public EReference? EOpposite { get; private set; }

        /// <summary>
        /// Gets the <see cref="EAttribute"/>s that act as the key of this reference (the <c>eKeys</c> feature),
        /// used to identify a referenced object by value.
        /// </summary>
        public List<EAttribute> EKeys { get; private set; }

        /// <summary>
        /// Read the attributes of the current node
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EReference {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();

            if (this.Attributes.TryGetValue("containment", out var output))
            {
                this.IsContainment = this.ParseBoolean("containment", output);
            }

            if (this.Attributes.TryGetValue("resolveProxies", out output))
            {
                this.IsResolveProxies = this.ParseBoolean("resolveProxies", output);
            }

            var oppositeReferences = this.QueryReferences("eOpposite");
            if (oppositeReferences.Count > 0)
            {
                // there is one opposite, so several parts are a name with spaces that are not escaped
                var oppositeName = oppositeReferences.Count == 1 ? oppositeReferences[0] : this.Attributes["eOpposite"];

                this.EOpposite = this.EResource.ResolveReference<EReference>(this, $"EStructuralFeature::{oppositeName}");
            }

            foreach (var keyName in this.QueryReferences("eKeys"))
            {
                var key = this.EResource.ResolveReference<EAttribute>(this, $"EStructuralFeature::{keyName}");

                if (key != null)
                {
                    this.EKeys.Add(key);
                }
            }
        }
    }
}
