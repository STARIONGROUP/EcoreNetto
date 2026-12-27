// ------------------------------------------------------------------------------------------------
// <copyright file="UriConverter.cs" company="Starion Group S.A.">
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
    using System.Linq;

    /// <summary>
    /// Converts addresses, such as <c>platform:/plugin/org.example/model/base.ecore</c>, to the files they are mapped to
    /// </summary>
    internal sealed class UriConverter
    {
        /// <summary>
        /// The map from an address, or the start of an address, to a file or folder
        /// </summary>
        private readonly IDictionary<Uri, Uri> uriMap;

        /// <summary>
        /// Initializes a new instance of the <see cref="UriConverter"/> class.
        /// </summary>
        /// <param name="uriMap">
        /// The map from an address, or the start of an address, to a file or folder
        /// </param>
        internal UriConverter(IDictionary<Uri, Uri> uriMap)
        {
            this.uriMap = uriMap;
        }

        /// <summary>
        /// Converts an address to the location that it is mapped to. The longest matching key is used.
        /// </summary>
        /// <param name="uri">
        /// The address
        /// </param>
        /// <returns>
        /// The mapped location, or the <paramref name="uri"/> itself when it is a file already or when there is no mapping for it
        /// </returns>
        internal Uri Normalize(Uri uri)
        {
            if (!uri.IsAbsoluteUri || uri.IsFile)
            {
                return uri;
            }

            var address = uri.AbsoluteUri;

            var match = this.uriMap
                .Select(entry => new { Start = WithoutSlash(entry.Key), Location = entry.Value })
                .Where(entry => address == entry.Start || address.StartsWith(entry.Start + "/", StringComparison.Ordinal))
                .OrderByDescending(entry => entry.Start.Length)
                .FirstOrDefault();

            if (match == null)
            {
                return uri;
            }

            // the remaining part is empty, or starts with a slash
            var remainder = address.Substring(match.Start.Length);

            return remainder.Trim('/').Length == 0 ? match.Location : new Uri(WithoutSlash(match.Location) + remainder);
        }

        /// <summary>
        /// Queries the addresses of a file, which is the reverse of <see cref="Normalize"/>
        /// </summary>
        /// <param name="file">
        /// The <see cref="Uri"/> of the file
        /// </param>
        /// <returns>
        /// The addresses, starting with that of the innermost mapped folder. It is empty when the file is not in a mapped folder
        /// </returns>
        internal IEnumerable<Uri> QueryAddresses(Uri file)
        {
            // the absolute form is used, because a Uri that is created from a file path is escaped differently
            var fileUri = new Uri(file.AbsoluteUri);

            return this.uriMap
                .Select(entry => new { Start = WithoutSlash(entry.Key), Location = WithoutSlash(entry.Value), IsSameFile = new Uri(entry.Value.AbsoluteUri) == fileUri })
                .Where(entry => entry.IsSameFile || new Uri(entry.Location + "/").IsBaseOf(fileUri))
                .OrderByDescending(entry => entry.Location.Length)
                .Select(entry => new Uri(entry.Start + fileUri.AbsoluteUri.Substring(entry.Location.Length)));
        }

        /// <summary>
        /// Queries the text of a <see cref="Uri"/> without a slash at the end
        /// </summary>
        /// <param name="uri">
        /// The <see cref="Uri"/>
        /// </param>
        /// <returns>
        /// The escaped text
        /// </returns>
        private static string WithoutSlash(Uri uri)
        {
            var address = uri.AbsoluteUri;

            return address.EndsWith("/", StringComparison.Ordinal) ? address.Substring(0, address.Length - 1) : address;
        }
    }
}
