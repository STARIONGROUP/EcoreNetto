// ------------------------------------------------------------------------------------------------
// <copyright file="HandleBarsReportGenerator.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Reporting.Generators
{
    using System.Collections.Generic;
    using System.Linq;

    using ECoreNetto.Extensions;
    using ECoreNetto.Reporting.Payload;
    using ECoreNetto.Reporting.Resources;

    using HandlebarsDotNet;
    using HandlebarsDotNet.Helpers;

    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Abstract super class from which all <see cref="HandlebarsDotNet"/> generators
    /// need to derive
    /// </summary>
    public abstract class HandleBarsReportGenerator : ReportGenerator
    {
        /// <summary>
        /// The <see cref="IHandlebars"/> instance used to generate code with
        /// </summary>
        protected IHandlebars Handlebars;

        /// <summary>
        /// Initializes a new instance of the <see cref="HandleBarsReportGenerator"/> class
        /// </summary>
        /// <param name="loggerFactory">
        /// The (injected) <see cref="ILoggerFactory"/> used to set up logging
        /// </param>
        protected HandleBarsReportGenerator(ILoggerFactory? loggerFactory = null) : base(loggerFactory)
        {
            this.Templates = new Dictionary<string, HandlebarsTemplate<object, object>>();

            this.Handlebars = HandlebarsDotNet.Handlebars.CreateSharedEnvironment();
            HandlebarsHelpers.Register(this.Handlebars);

            this.RegisterHelpers();
            this.RegisterTemplates();
        }

        /// <summary>
        /// Gets the registered <see cref="HandlebarsTemplate{TContext,TData}"/>
        /// </summary>
        public Dictionary<string, HandlebarsTemplate<object, object>> Templates { get; private set; }

        /// <summary>
        /// Register the custom helpers
        /// </summary>
        protected virtual void RegisterHelpers()
        {
            ECoreNetto.HandleBars.StringHelper.RegisterStringHelper(this.Handlebars);
            ECoreNetto.HandleBars.StructuralFeatureHelper.RegisterStructuralFeatureHelper(this.Handlebars);
            ECoreNetto.HandleBars.GeneralizationHelper.RegisterGeneralizationHelper(this.Handlebars);
            ECoreNetto.HandleBars.DocumentationHelper.RegisteredDocumentationHelper(this.Handlebars);
            ECoreNetto.HandleBars.AnchorHelper.RegisterAnchorHelper(this.Handlebars);
            ECoreNetto.HandleBars.ParameterHelper.RegisterParameterHelper(this.Handlebars);
            ECoreNetto.HandleBars.ClassHelper.RegisterClassHelper(this.Handlebars);
            ECoreNetto.HandleBars.BooleanHelper.RegisterBooleanHelper(this.Handlebars);
            ECoreNetto.HandleBars.IEnumerableHelper.RegisterIEnumerableHelper(this.Handlebars);
            ECoreNetto.HandleBars.TypeNameHelper.RegisterTypeNameHelper(this.Handlebars);
        }

        /// <summary>
        /// Register the code templates
        /// </summary>
        protected abstract void RegisterTemplates();

        /// <summary>
        /// Register handle-bars templates based on the template (file) name (without extension)
        /// </summary>
        /// <param name="name">
        /// (file) name (without extension)
        /// </param>
        protected void RegisterEmbeddedTemplate(string name)
        {
            var templatePath = $"ECoreNetto.Reporting.Templates.{name}.hbs";

            var template = ResourceLoader.LoadEmbeddedResource(typeof(HandleBarsReportGenerator).Assembly, templatePath);

            var compiledTemplate = this.Handlebars.Compile(template);

            this.Templates.Add(name, compiledTemplate);
        }

        /// <summary>
        /// Creates a <see cref="HandlebarsPayload"/> based on the provided root <see cref="EPackage"/>
        /// </summary>
        /// <param name="rootPackage">
        /// the subject root <see cref="EPackage"/>
        /// </param>
        /// <returns>
        /// an instance of <see cref="HandlebarsPayload"/>
        /// </returns>
        protected static HandlebarsPayload CreateHandlebarsPayload(EPackage rootPackage)
        {
            return CreateHandlebarsPayload(new[] { rootPackage });
        }

        /// <summary>
        /// Creates a <see cref="HandlebarsPayload"/> that aggregates the classifiers of all the provided root
        /// <see cref="EPackage"/>s, so that a single report can document a multi-file metamodel.
        /// </summary>
        /// <param name="rootPackages">
        /// the subject root <see cref="EPackage"/>s; the first is used as the primary package for the report
        /// title and metadata.
        /// </param>
        /// <returns>
        /// an instance of <see cref="HandlebarsPayload"/>
        /// </returns>
        protected static HandlebarsPayload CreateHandlebarsPayload(IReadOnlyList<EPackage> rootPackages)
        {
            var packages = rootPackages.SelectMany(rootPackage => rootPackage.QueryPackages());

            var enums = new List<EEnum>();
            var dataTypes = new List<EDataType>();
            var eClasses = new List<EClass>();

            foreach (var package in packages)
            {
                enums.AddRange(package.EClassifiers.OfType<EEnum>());

                dataTypes.AddRange(package.EClassifiers
                    .OfType<EDataType>()
                    .Where(x => !(x is EEnum)));

                eClasses.AddRange(package.EClassifiers.OfType<EClass>());
            }

            var orderedEnums = enums.OrderBy(x => x.Name);

            // a data type backed by an instance class (e.g. 'java.lang.String', 'int') is treated as a
            // primitive type; a modeled data type without an instance class is an "other" data type.
            var orderedPrimitiveTypes = dataTypes.Where(x => !string.IsNullOrEmpty(x.InstanceClassName)).OrderBy(x => x.Name);
            var orderedDataTypes = dataTypes.Where(x => string.IsNullOrEmpty(x.InstanceClassName)).OrderBy(x => x.Name);

            var orderedClasses = eClasses.OrderBy(x => x.Name);
            var orderedInterfaces = eClasses.Where(x => x.Interface).OrderBy(x => x.Name);

            var payload = new HandlebarsPayload(rootPackages[0], orderedEnums, orderedPrimitiveTypes, orderedDataTypes, orderedClasses, orderedInterfaces);

            return payload;
        }
    }
}
