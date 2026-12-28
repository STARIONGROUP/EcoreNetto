// ------------------------------------------------------------------------------------------------
// <copyright file="ContainerList.cs" company="Starion Group S.A.">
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

    using ECoreNetto.Utils;

    /// <summary>
    /// List type that represents a composite aggregation.
    /// </summary>
    /// <typeparam name="T">
    /// The type of <see cref="EObject"/> that the list contains
    /// </typeparam>
    public class ContainerList<T> : List<T> where T : EObject
    {
        /// <summary>
        /// backing field for the container of this <see cref="ContainerList{T}"/>
        /// </summary>
        private readonly EObject container;

        /// <summary>
        /// Initializes a new instance of the <see cref="ContainerList{T}"/> class.
        /// </summary>
        /// <param name="container">
        /// The <see cref="EObject"/> that contains the <see cref="ContainerList{T}"/>
        /// </param>
        public ContainerList(EObject container)
        {
            this.container = container;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ContainerList{T}"/> class.
        /// </summary>
        /// <param name="containerList">
        /// The <see cref="ContainerList{T}"/> whose values are copied
        /// </param>
        /// <param name="container">
        /// The <see cref="EObject"/> that contains the <see cref="ContainerList{T}"/>
        /// </param>
        public ContainerList(IEnumerable<T> containerList, EObject container)
            : base(containerList)
        {
            this.container = container;
        }

        /// <summary>
        /// Adds a new <see cref="EObject"/> in the <see cref="List{T}"/> and sets its <see cref="EObject.EContainer"/> property
        /// </summary>
        /// <param name="object">
        /// The new <see cref="EObject"/> to add
        /// </param>
        public new void Add(T @object)
        {
            if (@object == null)
            {
                throw new ArgumentNullException(nameof(@object));
            }

            @object.RemoveFromContainer();

            @object.EContainer = this.container;

            if (this.Contains(@object))
            {
                throw new InvalidOperationException($"The added item already exists {@object}.");
            }

            base.Add(@object);
        }

        /// <summary>
        /// Adds a <see cref="IEnumerable{T}"/> of <see cref="EObject"/> in the <see cref="List{T}"/> and sets their <see cref="EObject.EContainer"/> property
        /// </summary>
        /// <param name="objects">
        /// the new <see cref="EObject"/>s to add
        /// </param>
        public new void AddRange(IEnumerable<T> objects)
        {
            if (objects == null)
            {
                throw new ArgumentNullException(nameof(objects));
            }

            // a copy, because an object is removed from its previous list, and that can be the list that is added
            foreach (var @object in objects.ToList())
            {
                this.Add(@object);
            }
        }

        /// <summary>
        /// Gets or sets the value of the <see cref="EObject"/> associated with the specified index.
        /// </summary>
        /// <param name="index">the index</param>
        /// <returns>The <see cref="EObject"/> with the specified index (only for get).</returns>
        public new T this[int index]
        {
            get
            {
                if (index < 0 || index >= base.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), $"index is {index}, valid range is 0 to {this.Count - 1}.");
                }

                return base[index];
            }

            set
            {
                if (index < 0 || index >= base.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), $"index is {index}, valid range is 0 to {this.Count - 1}.");
                }

                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                // removing the object from this list first would move the objects after it, and overwrite the next one
                if (base[index] == value)
                {
                    return;
                }

                if (this.Contains(value))
                {
                    throw new InvalidOperationException($"The added item already exists {value}.");
                }

                value.RemoveFromContainer();

                value.EContainer = this.container;
                base[index] = value;
            }
        }
    }
}
