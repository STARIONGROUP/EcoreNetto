// ------------------------------------------------------------------------------------------------
// <copyright file="ClassifierExtensions.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Extensions
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Extension methods for the <see cref="EClassifier"/> class, that map Ecore and Java types to C# types
    /// </summary>
    public static class ClassifierExtensions
    {
        /// <summary>
        /// The name of the C# type for text
        /// </summary>
        private const string StringType = "string";

        /// <summary>
        /// The name of the C# type for values without a more specific type
        /// </summary>
        private const string ObjectType = "object";

        /// <summary>
        /// The name of the C# type for integers without a limit
        /// </summary>
        private const string BigIntegerType = "BigInteger";

        /// <summary>
        /// The mapping of the names of the built-in Ecore types to C# types
        /// </summary>
        private static readonly Dictionary<string, string> EcoreCSharpTypeMapping = new Dictionary<string, string>
        {
            ["EString"] = StringType,
            ["EBoolean"] = "bool",
            ["EBooleanObject"] = "bool",
            ["EByte"] = "sbyte",
            ["EByteObject"] = "sbyte",
            ["EByteArray"] = "byte[]",
            ["EChar"] = "char",
            ["ECharacterObject"] = "char",
            ["EShort"] = "short",
            ["EShortObject"] = "short",
            ["EInt"] = "int",
            ["EIntegerObject"] = "int",
            ["ELong"] = "long",
            ["ELongObject"] = "long",
            ["EFloat"] = "float",
            ["EFloatObject"] = "float",
            ["EDouble"] = "double",
            ["EDoubleObject"] = "double",
            ["EBigInteger"] = BigIntegerType,
            ["EBigDecimal"] = "decimal",
            ["EDate"] = "DateTime",
            ["EJavaClass"] = "Type",
            ["EJavaObject"] = ObjectType,

            // types of the EMF framework itself, that have no C# type
            ["EDiagnosticChain"] = ObjectType,
            ["EEList"] = ObjectType,
            ["EEnumerator"] = ObjectType,
            ["EFeatureMap"] = ObjectType,
            ["EFeatureMapEntry"] = ObjectType,
            ["EInvocationTargetException"] = ObjectType,
            ["EMap"] = ObjectType,
            ["EResource"] = ObjectType,
            ["EResourceSet"] = ObjectType,
            ["ETreeIterator"] = ObjectType
        };

        /// <summary>
        /// The mapping of the names of Java types, that are the instance class of a data type, to C# types
        /// </summary>
        private static readonly Dictionary<string, string> JavaCSharpTypeMapping = new Dictionary<string, string>
        {
            ["java.lang.String"] = StringType,
            ["boolean"] = "bool",
            ["java.lang.Boolean"] = "bool",
            ["byte"] = "sbyte",
            ["java.lang.Byte"] = "sbyte",
            ["byte[]"] = "byte[]",
            ["char"] = "char",
            ["java.lang.Character"] = "char",
            ["short"] = "short",
            ["java.lang.Short"] = "short",
            ["int"] = "int",
            ["java.lang.Integer"] = "int",
            ["long"] = "long",
            ["java.lang.Long"] = "long",
            ["float"] = "float",
            ["java.lang.Float"] = "float",
            ["double"] = "double",
            ["java.lang.Double"] = "double",
            ["java.math.BigInteger"] = BigIntegerType,
            ["java.math.BigDecimal"] = "decimal",
            ["java.util.Date"] = "DateTime",
            ["java.lang.Class"] = "Type",
            ["java.lang.Object"] = ObjectType
        };

        /// <summary>
        /// The mapping of the built-in XML types to the C# type of the Java type that EMF declares for them. It is separate, because
        /// a model can have its own type with one of these names, such as <c>Integer</c>.
        /// </summary>
        private static readonly Dictionary<string, string> XmlCSharpTypeMapping = new Dictionary<string, string>
        {
            ["AnySimpleType"] = ObjectType,
            ["AnyURI"] = StringType,
            ["ENTITY"] = StringType,
            ["ID"] = StringType,
            ["IDREF"] = StringType,
            ["Language"] = StringType,
            ["Name"] = StringType,
            ["NCName"] = StringType,
            ["NMTOKEN"] = StringType,
            ["NormalizedString"] = StringType,
            ["String"] = StringType,
            ["Token"] = StringType,
            ["Base64Binary"] = "byte[]",
            ["HexBinary"] = "byte[]",
            ["Boolean"] = "bool",
            ["BooleanObject"] = "bool",
            ["Byte"] = "sbyte",
            ["ByteObject"] = "sbyte",
            ["Short"] = "short",
            ["ShortObject"] = "short",
            ["UnsignedByte"] = "short",
            ["UnsignedByteObject"] = "short",
            ["Int"] = "int",
            ["IntObject"] = "int",
            ["UnsignedShort"] = "int",
            ["UnsignedShortObject"] = "int",
            ["Long"] = "long",
            ["LongObject"] = "long",
            ["UnsignedInt"] = "long",
            ["UnsignedIntObject"] = "long",
            ["Float"] = "float",
            ["FloatObject"] = "float",
            ["Double"] = "double",
            ["DoubleObject"] = "double",
            ["Decimal"] = "decimal",
            ["Integer"] = BigIntegerType,
            ["NegativeInteger"] = BigIntegerType,
            ["NonNegativeInteger"] = BigIntegerType,
            ["NonPositiveInteger"] = BigIntegerType,
            ["PositiveInteger"] = BigIntegerType,
            ["UnsignedLong"] = BigIntegerType
        };

        /// <summary>
        /// The lock that is held while the custom mapping is replaced
        /// </summary>
        private static readonly object MappingLock = new object();

        /// <summary>
        /// The mappings of the caller. It is replaced and never changed, so that it can be read without a lock.
        /// </summary>
        private static volatile Dictionary<string, string> customCSharpTypeMapping = new Dictionary<string, string>();

        /// <summary>
        /// Adds mappings to C# types, or replaces existing ones
        /// </summary>
        /// <param name="mappings">
        /// The mappings. The key is the name of an <see cref="EClassifier"/>, such as <c>EDate</c> or <c>URI</c>, or the name of a Java
        /// type as in the .ecore file, such as <c>java.util.Date</c>, <c>java.util.List</c> or
        /// <c>java.util.List&lt;java.lang.String&gt;</c>. The value is the name of the C# type.
        /// </param>
        /// <remarks>
        /// The mappings are used in the whole program, until <see cref="ResetCSharpTypeMappingsToDefault"/> is called. The built-in
        /// types are only found by their own name: to replace the C# type of all dates, map both <c>EDate</c> and <c>java.util.Date</c>.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// thrown when <paramref name="mappings"/> is null
        /// </exception>
        /// <exception cref="ArgumentException">
        /// thrown when a key or a value is null or empty; none of the mappings is added
        /// </exception>
        public static void AddOrOverwriteCSharpTypeMappings(params (string Key, string Value)[] mappings)
        {
            if (mappings == null)
            {
                throw new ArgumentNullException(nameof(mappings));
            }

            lock (MappingLock)
            {
                var mapping = new Dictionary<string, string>(customCSharpTypeMapping);

                foreach (var (key, value) in mappings)
                {
                    if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value))
                    {
                        throw new ArgumentException($"The key and the value of a mapping may not be null or empty: '{key}' to '{value}'", nameof(mappings));
                    }

                    mapping[key] = value;
                }

                customCSharpTypeMapping = mapping;
            }
        }

        /// <summary>
        /// Removes the mappings that were added with <see cref="AddOrOverwriteCSharpTypeMappings"/>, so that only the default ones are used
        /// </summary>
        public static void ResetCSharpTypeMappingsToDefault()
        {
            lock (MappingLock)
            {
                customCSharpTypeMapping = new Dictionary<string, string>();
            }
        }

        /// <summary>
        /// Queries the name of the C# type of an <see cref="EClassifier"/>
        /// </summary>
        /// <param name="classifier">
        /// The subject <see cref="EClassifier"/>
        /// </param>
        /// <returns>
        /// The C# type that is mapped to the name of the <see cref="EClassifier"/>, or else the one that is mapped to its
        /// <see cref="EClassifier.InstanceTypeName"/> or its <see cref="EClassifier.InstanceClassName"/>. Without a mapping, the name of
        /// the <see cref="EClassifier"/>, or an empty string when it has no name.
        /// </returns>
        /// <remarks>
        /// The default mappings are only used for data types. A class or an enumeration has its own name, unless a mapping is added for it.
        /// The result does not say whether a value is nullable or a list, because that depends on the bounds of the feature.
        /// </remarks>
        public static string QueryCSharpTypeName(this EClassifier classifier)
        {
            if (classifier == null)
            {
                throw new ArgumentNullException(nameof(classifier));
            }

            var customMapping = customCSharpTypeMapping;
            var isDataType = classifier is EDataType && !(classifier is EEnum);

            if (TryQueryMapping(customMapping, classifier.Name, out var typeName))
            {
                return typeName;
            }

            if (isDataType && TryQueryMapping(EcoreCSharpTypeMapping, classifier.Name, out typeName))
            {
                return typeName;
            }

            // the name of the Java type is more specific than the name of its class, because it can have type arguments
            if (TryQueryMapping(customMapping, classifier.InstanceTypeName, out typeName) || TryQueryMapping(customMapping, classifier.InstanceClassName, out typeName))
            {
                return typeName;
            }

            if (isDataType && TryQueryMapping(JavaCSharpTypeMapping, classifier.InstanceClassName, out typeName))
            {
                return typeName;
            }

            // only the built-in types are not contained in a package or an annotation
            if (classifier.EContainer == null && TryQueryMapping(XmlCSharpTypeMapping, classifier.Name, out typeName))
            {
                return typeName;
            }

            if (string.IsNullOrEmpty(classifier.Name))
            {
                return string.Empty;
            }

            return classifier.Name;
        }

        /// <summary>
        /// Queries the C# type that is mapped to a name
        /// </summary>
        /// <param name="mapping">
        /// The mapping
        /// </param>
        /// <param name="name">
        /// The name of an <see cref="EClassifier"/> or of a Java type, which may be null
        /// </param>
        /// <param name="typeName">
        /// The name of the C# type, or an empty string when there is no mapping
        /// </param>
        /// <returns>
        /// True when there is a mapping for the name
        /// </returns>
        private static bool TryQueryMapping(Dictionary<string, string> mapping, string? name, out string typeName)
        {
            if (name != null && mapping.TryGetValue(name, out var mappedName))
            {
                typeName = mappedName;
                return true;
            }

            typeName = string.Empty;
            return false;
        }
    }
}
