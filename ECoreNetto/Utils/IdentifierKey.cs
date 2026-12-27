// ------------------------------------------------------------------------------------------------
// <copyright file="IdentifierKey.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Utils
{
    using System;

    /// <summary>
    /// The identifier of an <see cref="EObject"/>, stored as the key of its container and its own segment.
    /// </summary>
    /// <remarks>
    /// The text of an identifier contains the names of all containers. Storing that text for each element takes a multiple
    /// of the size of the model, so it is only created when <see cref="ToString"/> is called. Two keys are equal when their
    /// texts are equal, regardless of how the texts are divided into segments.
    /// </remarks>
    internal sealed class IdentifierKey : IEquatable<IdentifierKey>
    {
        /// <summary>
        /// The character that separates the segments
        /// </summary>
        private const char Separator = '/';

        /// <summary>
        /// The prime number that limits the hash code, so that the product of two values fits in an <see cref="ulong"/>
        /// </summary>
        private const ulong HashModulus = int.MaxValue;

        /// <summary>
        /// The base of the polynomial hash code, that is different for each process
        /// </summary>
        private static readonly ulong HashBase = ((uint)Guid.NewGuid().GetHashCode() % (HashModulus - 131072)) + 65537;

        /// <summary>
        /// The key that precedes the <see cref="segment"/>, or null when the <see cref="segment"/> is the first one. The
        /// <see cref="prefix"/> of this key is not part of the text
        /// </summary>
        private readonly IdentifierKey? parent;

        /// <summary>
        /// The last segment of the text
        /// </summary>
        private readonly string segment;

        /// <summary>
        /// The text that precedes the first segment
        /// </summary>
        private readonly string prefix;

        /// <summary>
        /// The length of the text without the <see cref="prefix"/>
        /// </summary>
        private readonly int pathLength;

        /// <summary>
        /// The hash code of the text without the <see cref="prefix"/>
        /// </summary>
        private readonly ulong pathHash;

        /// <summary>
        /// The hash code of the complete text
        /// </summary>
        private readonly ulong hash;

        /// <summary>
        /// Initializes a new instance of the <see cref="IdentifierKey"/> class.
        /// </summary>
        /// <param name="parent">
        /// The key that precedes the segment, or null when the segment is the first one
        /// </param>
        /// <param name="segment">
        /// The last segment of the text
        /// </param>
        /// <param name="prefix">
        /// The text that precedes the first segment
        /// </param>
        private IdentifierKey(IdentifierKey? parent, string segment, string prefix)
        {
            this.parent = parent;
            this.segment = segment;
            this.prefix = prefix;

            if (parent == null)
            {
                this.pathLength = segment.Length;
                this.pathHash = ExtendHash(0, segment);
            }
            else
            {
                this.pathLength = parent.pathLength + 1 + segment.Length;
                this.pathHash = ExtendHash(ExtendHash(parent.pathHash, Separator), segment);
            }

            this.hash = prefix.Length == 0
                ? this.pathHash
                : ((ExtendHash(0, prefix) * QueryPower(this.pathLength)) + this.pathHash) % HashModulus;
        }

        /// <summary>
        /// Converts the text of an identifier into an <see cref="IdentifierKey"/>
        /// </summary>
        /// <param name="text">
        /// The text of the identifier
        /// </param>
        public static implicit operator IdentifierKey(string text)
        {
            return new IdentifierKey(null, text, string.Empty);
        }

        /// <summary>
        /// Creates the key of an element that is contained by the element with this key
        /// </summary>
        /// <param name="name">
        /// The name of the contained element
        /// </param>
        /// <returns>
        /// The key with the text of this key, a separator and the <paramref name="name"/>
        /// </returns>
        public IdentifierKey Append(string? name)
        {
            return new IdentifierKey(this, name ?? string.Empty, this.prefix);
        }

        /// <summary>
        /// Creates a key with a text in front of the text of this key
        /// </summary>
        /// <param name="text">
        /// The text
        /// </param>
        /// <returns>
        /// The key with the <paramref name="text"/>, followed by the text of this key
        /// </returns>
        public IdentifierKey WithPrefix(string text)
        {
            return new IdentifierKey(this.parent, this.segment, text + this.prefix);
        }

        /// <summary>
        /// Creates a key with a text behind the text of this key
        /// </summary>
        /// <param name="text">
        /// The text
        /// </param>
        /// <returns>
        /// The key with the text of this key, followed by the <paramref name="text"/>
        /// </returns>
        public IdentifierKey WithSuffix(string text)
        {
            return new IdentifierKey(this.parent, this.segment + text, this.prefix);
        }

        /// <summary>
        /// Asserts whether the text of this key is equal to the text of another key
        /// </summary>
        /// <param name="other">
        /// The other <see cref="IdentifierKey"/>
        /// </param>
        /// <returns>
        /// True when the texts are equal
        /// </returns>
        public bool Equals(IdentifierKey? other)
        {
            if (other == null || this.hash != other.hash || this.QueryLength() != other.QueryLength())
            {
                return false;
            }

            var reader = new BackwardReader(this);
            var otherReader = new BackwardReader(other);

            for (var remaining = this.QueryLength(); remaining > 0; remaining--)
            {
                if (reader.IsAtSamePosition(otherReader))
                {
                    // the rest of the path is shared, only the prefixes can be different
                    return this.prefix == other.prefix;
                }

                if (reader.Read() != otherReader.Read())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Asserts whether an <see cref="object"/> is an <see cref="IdentifierKey"/> with the same text
        /// </summary>
        /// <param name="obj">
        /// The <see cref="object"/>
        /// </param>
        /// <returns>
        /// True when the <paramref name="obj"/> is an <see cref="IdentifierKey"/> with the same text
        /// </returns>
        public override bool Equals(object? obj)
        {
            return this.Equals(obj as IdentifierKey);
        }

        /// <summary>
        /// Gets the hash code of the text
        /// </summary>
        /// <returns>
        /// The hash code, that does not depend on how the text is divided into segments
        /// </returns>
        public override int GetHashCode()
        {
            return (int)this.hash;
        }

        /// <summary>
        /// Creates the text of the identifier
        /// </summary>
        /// <returns>
        /// The text
        /// </returns>
        public override string ToString()
        {
            var characters = new char[this.QueryLength()];
            var reader = new BackwardReader(this);

            for (var index = characters.Length - 1; index >= 0; index--)
            {
                characters[index] = reader.Read();
            }

            return new string(characters);
        }

        /// <summary>
        /// Queries the length of the complete text
        /// </summary>
        /// <returns>
        /// The number of characters
        /// </returns>
        private int QueryLength()
        {
            return this.prefix.Length + this.pathLength;
        }

        /// <summary>
        /// Extends a hash code with a text
        /// </summary>
        /// <param name="value">
        /// The hash code of the preceding text
        /// </param>
        /// <param name="text">
        /// The text
        /// </param>
        /// <returns>
        /// The hash code of both texts together
        /// </returns>
        private static ulong ExtendHash(ulong value, string text)
        {
            foreach (var character in text)
            {
                value = ExtendHash(value, character);
            }

            return value;
        }

        /// <summary>
        /// Extends a hash code with a character
        /// </summary>
        /// <param name="value">
        /// The hash code of the preceding text
        /// </param>
        /// <param name="character">
        /// The character
        /// </param>
        /// <returns>
        /// The hash code of the text and the character together
        /// </returns>
        private static ulong ExtendHash(ulong value, char character)
        {
            return ((value * HashBase) + character + 1) % HashModulus;
        }

        /// <summary>
        /// Queries the <see cref="HashBase"/> raised to a power
        /// </summary>
        /// <param name="exponent">
        /// The exponent
        /// </param>
        /// <returns>
        /// The power, limited by the <see cref="HashModulus"/>
        /// </returns>
        private static ulong QueryPower(int exponent)
        {
            var result = 1UL;
            var factor = HashBase;

            while (exponent > 0)
            {
                if ((exponent & 1) == 1)
                {
                    result = result * factor % HashModulus;
                }

                factor = factor * factor % HashModulus;
                exponent >>= 1;
            }

            return result;
        }

        /// <summary>
        /// Reads the text of an <see cref="IdentifierKey"/> from the last to the first character
        /// </summary>
        private struct BackwardReader
        {
            /// <summary>
            /// The prefix of the <see cref="IdentifierKey"/> that is read
            /// </summary>
            private readonly string prefix;

            /// <summary>
            /// The key whose segment is being read, or null when the prefix is being read
            /// </summary>
            private IdentifierKey? current;

            /// <summary>
            /// The number of characters of the segment or prefix that are not read yet
            /// </summary>
            private int remaining;

            /// <summary>
            /// Initializes a new instance of the <see cref="BackwardReader"/> struct.
            /// </summary>
            /// <param name="key">
            /// The <see cref="IdentifierKey"/> to read
            /// </param>
            public BackwardReader(IdentifierKey key)
            {
                this.prefix = key.prefix;
                this.current = key;
                this.remaining = key.segment.Length;
            }

            /// <summary>
            /// Asserts whether the rest of the path is the same object for both readers
            /// </summary>
            /// <param name="other">
            /// The other <see cref="BackwardReader"/>
            /// </param>
            /// <returns>
            /// True when both readers are at the same position of the same <see cref="IdentifierKey"/>
            /// </returns>
            public bool IsAtSamePosition(BackwardReader other)
            {
                return this.current != null && ReferenceEquals(this.current, other.current) && this.remaining == other.remaining;
            }

            /// <summary>
            /// Reads the preceding character. The caller makes sure that there is one
            /// </summary>
            /// <returns>
            /// The character
            /// </returns>
            public char Read()
            {
                if (this.remaining == 0 && this.current?.parent != null)
                {
                    this.current = this.current.parent;
                    this.remaining = this.current.segment.Length;

                    return Separator;
                }

                if (this.remaining == 0)
                {
                    this.current = null;
                    this.remaining = this.prefix.Length;
                }

                this.remaining--;

                return this.current == null ? this.prefix[this.remaining] : this.current.segment[this.remaining];
            }
        }
    }
}
