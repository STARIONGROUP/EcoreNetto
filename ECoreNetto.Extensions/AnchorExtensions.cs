// ------------------------------------------------------------------------------------------------
// <copyright file="AnchorExtensions.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;

    using ECoreNetto.Resource;

    /// <summary>
    /// Extension methods that produce stable, collision-free HTML anchors for <see cref="EObject"/>s.
    /// </summary>
    public static class AnchorExtensions
    {
        /// <summary>
        /// The <see cref="Regex"/> that matches every run of characters that are not valid in an HTML
        /// fragment identifier. A match timeout guards against pathological input.
        /// </summary>
        private static readonly Regex NonAnchorCharacters = new Regex("[^A-Za-z0-9]+", RegexOptions.None, TimeSpan.FromSeconds(1));

        /// <summary>
        /// Queries a stable, unique HTML anchor identifier for the provided <see cref="EObject"/>, derived
        /// from its (unique) <see cref="EObject.Identifier"/> by replacing every run of characters that are
        /// not valid in an HTML fragment with a single dash.
        /// </summary>
        /// <remarks>
        /// An <see cref="EObject.Identifier"/> has the name of the file, but not its folder. When a <see cref="ResourceSet"/> contains
        /// several files with the same name, the anchors of the second and following files end with an underscore and a number, such
        /// as <c>recipe-ecore-Recipe_2</c>. An underscore does not occur in the other anchors.
        /// </remarks>
        /// <param name="eObject">
        /// The <see cref="EObject"/> for which the anchor is computed.
        /// </param>
        /// <returns>
        /// A sanitized anchor slug (e.g. <c>recipe-ecore-Recipe</c>), suitable for use as an <c>id</c>
        /// attribute and as an <c>href="#..."</c> target.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="eObject"/> is null.
        /// </exception>
        public static string QueryAnchorId(this EObject eObject)
        {
            if (eObject == null)
            {
                throw new ArgumentNullException(nameof(eObject));
            }

            // A classifier that is referenced across resources (e.g. a super-type, an inherited feature's
            // containing class or a feature type defined in another .ecore) may be an unattached proxy with
            // no EContainer. Computing its Identifier would dereference a null EPackage, so fall back to the
            // simple name for such detached classifiers.
            var isDetachedClassifier = eObject is EClassifier { EContainer: null };

            var identifier = isDetachedClassifier
                ? ((EClassifier)eObject).Name ?? string.Empty
                : eObject.Identifier ?? string.Empty;

            var sanitized = NonAnchorCharacters.Replace(identifier, "-").Trim('-');

            var anchor = string.IsNullOrEmpty(sanitized) ? "anchor" : sanitized;
            var fileNumber = isDetachedClassifier ? 1 : QueryFileNumber(eObject.EResource);

            return fileNumber == 1 ? anchor : $"{anchor}_{fileNumber}";
        }

        /// <summary>
        /// Queries the position of a <see cref="Resource"/> among the resources of its <see cref="ResourceSet"/> that have the same
        /// file name.
        /// </summary>
        /// <param name="resource">
        /// The <see cref="Resource"/>
        /// </param>
        /// <returns>
        /// The position, that is 1 for the first file with this name
        /// </returns>
        private static int QueryFileNumber(Resource? resource)
        {
            if (resource?.URI == null || resource.ResourceSet == null)
            {
                return 1;
            }

            var fileName = Path.GetFileName(resource.URI.LocalPath);

            return 1 + resource.ResourceSet.Resources
                .TakeWhile(x => x != resource)
                .Count(x => x.URI != null && Path.GetFileName(x.URI.LocalPath) == fileName);
        }
    }
}
