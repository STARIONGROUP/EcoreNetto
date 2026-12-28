// ------------------------------------------------------------------------------------------------
// <copyright file="EStructuralFeature.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto
{
    using ECoreNetto.Utils;

    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// The abstract ECore structural feature class.
    /// </summary>
    public abstract class EStructuralFeature : ETypedElement
    {
        /// <summary>
        /// The <see cref="ILogger"/> used to log
        /// </summary>
        private readonly ILogger<EStructuralFeature> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EStructuralFeature"/> class
        /// </summary>
        /// <param name="resource">
        /// The <see cref="ECoreNetto.Resource.Resource"/> containing all instantiated <see cref="EObject"/>
        /// </param>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected EStructuralFeature(Resource.Resource resource, ILoggerFactory? loggerFactory = null) : base(resource, loggerFactory)
        {
            this.logger = loggerFactory == null ? NullLogger<EStructuralFeature>.Instance : loggerFactory.CreateLogger<EStructuralFeature>();

            this.Changeable = true;
        }

        /// <summary>
        /// Gets a value indicating whether this feature is changeable.
        /// </summary>
        /// <remarks>
        /// A feature that is not changeable will not include a
        /// generated set method, and the reflective eSet()
        /// method will throw an exception if you try to set it.
        /// Declaring one end of a bi-directional relationship to
        /// be not changeable is a good way to force clients to
        /// always set the reference from the other end, but still
        /// provide convenient navigation methods from either end.
        /// Declaring one-way references or attributes to be not
        /// changeable usually implies that the feature will be set or
        /// changed by some other(user-written) code
        /// </remarks>
        public bool Changeable { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this feature is Volatile.
        /// </summary>
        /// <remarks>
        /// A feature that is declared volatile is generated without
        /// storage fields and with empty implementation method
        /// bodies, which you are required to complete.Volatile
        /// is commonly used for a feature whose value is derived
        /// from some other feature, or for a feature that is to be
        /// implemented by hand using a different storage and
        /// implementation pattern.
        /// </remarks>
        public bool Volatile { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this feature is Transient.
        /// </summary>
        /// <remarks>
        /// Transient features are used to declare (modeled) data
        /// whose lifetime never spans application invocations and
        /// therefore doesn't need to be persisted. The (default XMI)
        /// serializer will not save features that are declared to be
        /// transient.
        /// </remarks>
        public bool Transient { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this feature can be unset.
        /// </summary>
        /// <remarks>
        /// When true, the value space for this feature includes the state of being unset.
        /// </remarks>
        public bool Unsettable { get; private set; }

        /// <summary>
        /// Gets a value indicating whether this feature is Derived.
        /// </summary>
        /// <remarks>
        /// The value of a derived feature is computed from other
        /// features, so it doesn't represent any additional object
        /// state.Framework classes, such as EcoreUtil.Copier,
        /// that copy model objects will not attempt to copy such
        /// features.The generated code is unaffected by the value
        /// of the derived flag.Derived features are typically also
        /// marked volatile and transient
        /// </remarks>
        public bool Derived { get; private set; }

        /// <summary>
        /// Gets the default value literal.
        /// </summary>
        public string? DefaultValueLiteral { get; private set; }

        /// <summary>
        /// Gets the containing <see cref="EClass"/>
        /// </summary>
        /// <remarks>
        /// This is null when this element is in the <see cref="EAnnotation.Contents"/> of an <see cref="EAnnotation"/>
        /// </remarks>
        public EClass EContainingClass => (this.EContainer as EClass)!;

        /// <summary>
        /// Read the attributes of the current node
        /// </summary>
        internal override void SetProperties()
        {
            this.logger.LogTrace("setting properties of EStructuralFeature {0}:{1}", this.LogIdentifier, this.Name);

            base.SetProperties();

            if (this.Attributes.TryGetValue("changeable", out var output))
            {
                this.Changeable = this.ParseBoolean("changeable", output);
            }

            if (this.Attributes.TryGetValue("volatile", out output))
            {
                this.Volatile = this.ParseBoolean("volatile", output);
            }

            if (this.Attributes.TryGetValue("transient", out output))
            {
                this.Transient = this.ParseBoolean("transient", output);
            }

            if (this.Attributes.TryGetValue("defaultValueLiteral", out output))
            {
                this.DefaultValueLiteral = output;
            }

            if (this.Attributes.TryGetValue("unsettable", out output))
            {
                this.Unsettable = this.ParseBoolean("unsettable", output);
            }

            if (this.Attributes.TryGetValue("derived", out output))
            {
                this.Derived = this.ParseBoolean("derived", output);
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
            return $"EStructuralFeature::{this.BuildPathKey()}";
        }

        /// <summary>
        /// Builds the <see cref="IdentifierKey"/> while this element is read. Its text is the same as that of <see cref="BuildIdentifier"/>
        /// </summary>
        /// <returns>
        /// The <see cref="IdentifierKey"/>
        /// </returns>
        internal override IdentifierKey BuildIdentifierKey()
        {
            return this.BuildPathKey().WithPrefix("EStructuralFeature::");
        }
    }
}
