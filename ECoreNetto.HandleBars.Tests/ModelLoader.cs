// ------------------------------------------------------------------------------------------------
// <copyright file="ModelLoader.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.HandleBars.Tests
{
    using System.IO;
    using System;

    using ECoreNetto.Resource;

    using NUnit.Framework;

    /// <summary>
    /// helper class to load a model from a path
    /// </summary>
    public static class ModelLoader
    {
        /// <summary>
        /// load the model at the specified path
        /// </summary>
        /// <param name="path">
        /// the model path
        /// </param>
        /// <returns>
        /// the root <see cref="EPackage"/>
        /// </returns>
        public static EPackage Load(string path)
        {
            var filePath = Path.GetFullPath(path);
            var uri = new Uri(filePath);

            var resourceSet = new ResourceSet();
            var resource = resourceSet.CreateResource(uri);

            var root = resource.Load(null);

            return root;
        }

        /// <summary>
        /// load a model from the provided XML, that is written to a temporary file
        /// </summary>
        /// <param name="content">
        /// the XML of the model
        /// </param>
        /// <returns>
        /// the root <see cref="EPackage"/>
        /// </returns>
        public static EPackage LoadContent(string content)
        {
            var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"{Guid.NewGuid():N}.ecore");

            File.WriteAllText(path, content);

            try
            {
                return Load(path);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
