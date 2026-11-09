using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace RocketLib.Utils
{
    /// <summary>
    /// Provides functionality to compare two objects and find all differences between them
    /// </summary>
    public static class ObjectComparer
    {
        /// <summary>
        /// Maximum recursion depth to prevent stack overflow from circular references
        /// </summary>
        private const int MAX_DEPTH = 10;

        /// <summary>
        /// Internal class used to track pairs of objects that have already been compared
        /// to prevent infinite recursion on circular references
        /// </summary>
        private class ObjectPair
        {
            public object Obj1 { get; set; }
            public object Obj2 { get; set; }

            public override bool Equals(object obj)
            {
                ObjectPair other = obj as ObjectPair;
                if (other == null)
                {
                    return false;
                }
                return ReferenceEquals(Obj1, other.Obj1) && ReferenceEquals(Obj2, other.Obj2);
            }

            public override int GetHashCode()
            {
                int hash1 = Obj1 != null ? Obj1.GetHashCode() : 0;
                int hash2 = Obj2 != null ? Obj2.GetHashCode() : 0;
                return hash1 ^ hash2;
            }
        }

        /// <summary>
        /// Properties that should be skipped during comparison to avoid reflection metadata
        /// and circular references common in Unity objects
        /// </summary>
        private static readonly HashSet<string> SkipProperties = new HashSet<string>
        {
            // Reflection properties
            "Props", "ReflectedType", "DeclaringType", "Module", "Assembly",
            "TypeHandle", "MetadataToken", "Attributes", "CustomAttributes",
            "UnderlyingSystemType", "BaseType", "StructLayoutAttribute",
            "GenericTypeArguments", "GenericParameterAttributes", "GenericParameterPosition",
            "DeclaringMethod", "TypeId",

            // Unity circular reference properties
            "gameObject", "transform", "parent", "root",
            "normalized", "right", "up", "forward",

            // Other problematic properties
            "Item", "SyncRoot", "IsReadOnly", "IsFixedSize"
        };

        private static readonly Dictionary<string, Type[]> TypeQualifiedSkipProperties = new Dictionary<string, Type[]>
        {
            { "material", new[] { typeof(Renderer), typeof(Collider) } },
            { "materials", new[] { typeof(Renderer) } },
            { "sharedMaterial", new[] { typeof(Renderer), typeof(Collider) } },
            { "sharedMaterials", new[] { typeof(Renderer) } },
            { "mesh", new[] { typeof(MeshFilter) } },
            { "sharedMesh", new[] { typeof(MeshFilter) } }
        };

        /// <summary>
        /// Type names that should be treated as simple types and compared directly
        /// without recursing into their properties
        /// </summary>
        private static readonly HashSet<string> SimpleTypeNames = new HashSet<string>
        {
            "Vector2", "Vector3", "Vector4", "Quaternion", "Color", "Color32",
            "Rect", "Bounds", "Matrix4x4", "AnimationCurve", "Gradient"
        };

        /// <summary>
        /// Compares two objects of the same type and returns a list of all differences found
        /// </summary>
        /// <typeparam name="T">The type of objects being compared</typeparam>
        /// <param name="obj1">The first object to compare</param>
        /// <param name="obj2">The second object to compare</param>
        /// <returns>A list of all differences found between the two objects</returns>
        public static List<Difference> Compare<T>(T obj1, T obj2)
        {
            HashSet<ObjectPair> visitedPairs = new HashSet<ObjectPair>();
            AccessPath root = new AccessPath { Code = "this", StaticType = typeof(T), IsThis = true };
            return CompareInternal(obj1, obj2, "", 0, visitedPairs, root);
        }

        private class AccessPath
        {
            public string Code;
            public Type StaticType;
            public bool IsThis;
            public bool IsVariable;
            public bool Assignable;
        }

        private static AccessPath MemberAccess(AccessPath parent, MemberInfo member)
        {
            if (parent == null)
            {
                return null;
            }

            bool containerWritable = !parent.StaticType.IsValueType || parent.IsVariable;
            string code = parent.Code + "." + member.Name;

            FieldInfo field = member as FieldInfo;
            if (field != null)
            {
                if (!field.DeclaringType.IsAssignableFrom(parent.StaticType))
                {
                    return null;
                }
                bool writable = containerWritable && !field.IsInitOnly;
                return new AccessPath { Code = code, StaticType = field.FieldType, IsVariable = writable, Assignable = writable };
            }

            PropertyInfo prop = (PropertyInfo)member;
            MethodInfo getter = prop.GetGetMethod(true);
            if (getter == null || !getter.GetBaseDefinition().DeclaringType.IsAssignableFrom(parent.StaticType) || !CanReach(getter, parent.IsThis))
            {
                return null;
            }
            MethodInfo setter = prop.GetSetMethod(true);
            return new AccessPath
            {
                Code = code,
                StaticType = prop.PropertyType,
                Assignable = containerWritable && setter != null && CanReach(setter, parent.IsThis)
            };
        }

        private static AccessPath ElementAccess(AccessPath parent, int index)
        {
            if (parent == null)
            {
                return null;
            }

            string code = $"{parent.Code}[{index}]";
            Type type = parent.StaticType;
            if (type.IsArray)
            {
                return new AccessPath { Code = code, StaticType = type.GetElementType(), IsVariable = true, Assignable = true };
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                return new AccessPath { Code = code, StaticType = type.GetGenericArguments()[0], Assignable = true };
            }
            return null;
        }

        private static bool CanReach(MethodInfo accessor, bool viaThis)
        {
            return accessor.IsPublic || (viaThis && (accessor.IsFamily || accessor.IsFamilyOrAssembly));
        }

        private static Difference NewDifference(string path, object value1, object value2, AccessPath access)
        {
            return new Difference
            {
                PropertyPath = path,
                Value1 = value1 != null ? value1.ToString() : "null",
                Value2 = value2 != null ? value2.ToString() : "null",
                RawValue1 = value1,
                DeclaredType = access != null ? access.StaticType : null,
                AssignTarget = access != null && access.Assignable ? access.Code : null
            };
        }

        /// <summary>
        /// Internal recursive comparison method that tracks depth and visited pairs
        /// </summary>
        private static List<Difference> CompareInternal<T>(T obj1, T obj2, string path, int depth, HashSet<ObjectPair> visitedPairs, AccessPath access)
        {
            List<Difference> differences = new List<Difference>();

            if (depth > MAX_DEPTH)
            {
                return differences;
            }

            try
            {
                if (ReferenceEquals(obj1, obj2))
                {
                    return differences;
                }

                if (obj1 == null || obj2 == null)
                {
                    differences.Add(NewDifference(path, obj1, obj2, access));
                    return differences;
                }

                Type type = typeof(T);

                // Handle simple types
                if (IsSimpleType(type))
                {
                    if (!obj1.Equals(obj2))
                    {
                        differences.Add(NewDifference(path, obj1, obj2, access));
                    }
                    return differences;
                }

                // Check for circular references
                ObjectPair pair = new ObjectPair { Obj1 = obj1, Obj2 = obj2 };
                if (!type.IsValueType && visitedPairs.Contains(pair))
                {
                    return differences;
                }

                if (!type.IsValueType)
                {
                    visitedPairs.Add(pair);
                }

                // Handle arrays
                if (type.IsArray)
                {
                    Array array1 = obj1 as Array;
                    Array array2 = obj2 as Array;

                    if (array1.Length != array2.Length)
                    {
                        differences.Add(NewDifference($"{path}.Length", array1.Length, array2.Length, null));
                    }

                    int minLength = array1.Length < array2.Length ? array1.Length : array2.Length;
                    for (int i = 0; i < minLength; i++)
                    {
                        List<Difference> itemDiffs = CompareObjectsNonGeneric(
                            array1.GetValue(i),
                            array2.GetValue(i),
                            $"{path}[{i}]",
                            depth + 1,
                            visitedPairs,
                            ElementAccess(access, i));
                        differences.AddRange(itemDiffs);
                    }

                    return differences;
                }

                // Handle other collections (but not strings)
                if (obj1 is IEnumerable && !(obj1 is string))
                {
                    IEnumerable enum1 = obj1 as IEnumerable;
                    IEnumerable enum2 = obj2 as IEnumerable;

                    List<object> list1 = new List<object>();
                    List<object> list2 = new List<object>();

                    foreach (object item in enum1)
                    {
                        list1.Add(item);
                    }
                    foreach (object item in enum2)
                    {
                        list2.Add(item);
                    }

                    if (list1.Count != list2.Count)
                    {
                        differences.Add(NewDifference($"{path}.Count", list1.Count, list2.Count, null));
                    }

                    int minCount = list1.Count < list2.Count ? list1.Count : list2.Count;
                    for (int i = 0; i < minCount; i++)
                    {
                        List<Difference> itemDiffs = CompareObjectsNonGeneric(
                            list1[i],
                            list2[i],
                            $"{path}[{i}]",
                            depth + 1,
                            visitedPairs,
                            ElementAccess(access, i));
                        differences.AddRange(itemDiffs);
                    }

                    return differences;
                }

                // Handle regular objects - get all properties
                PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                foreach (PropertyInfo prop in properties)
                {
                    try
                    {
                        // Skip properties we can't read
                        if (!prop.CanRead)
                        {
                            continue;
                        }

                        // Skip indexer properties
                        if (prop.GetIndexParameters().Length > 0)
                        {
                            continue;
                        }

                        // Skip blacklisted properties
                        if (ShouldSkip(prop))
                        {
                            continue;
                        }

                        object value1 = prop.GetValue(obj1, null);
                        object value2 = prop.GetValue(obj2, null);
                        string propertyPath = string.IsNullOrEmpty(path) ? prop.Name : $"{path}.{prop.Name}";

                        if (value1 == null && value2 == null)
                        {
                            continue;
                        }

                        AccessPath propAccess = MemberAccess(access, prop);
                        if (value1 == null || value2 == null)
                        {
                            differences.Add(NewDifference(propertyPath, value1, value2, propAccess));
                            continue;
                        }

                        // For simple types, compare directly
                        if (IsSimpleType(prop.PropertyType))
                        {
                            if (!value1.Equals(value2))
                            {
                                differences.Add(NewDifference(propertyPath, value1, value2, propAccess));
                            }
                        }
                        else
                        {
                            // For complex types, recurse
                            List<Difference> nestedDiffs = CompareObjectsNonGeneric(value1, value2, propertyPath, depth + 1, visitedPairs, propAccess);
                            differences.AddRange(nestedDiffs);
                        }
                    }
                    catch (Exception)
                    {
                        // Skip properties that throw exceptions
                    }
                }

                // Also check fields if requested
                FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (FieldInfo field in fields)
                {
                    try
                    {
                        if (ShouldSkip(field))
                        {
                            continue;
                        }

                        object value1 = field.GetValue(obj1);
                        object value2 = field.GetValue(obj2);
                        string fieldPath = string.IsNullOrEmpty(path) ? field.Name : $"{path}.{field.Name}";

                        if (value1 == null && value2 == null)
                        {
                            continue;
                        }

                        AccessPath fieldAccess = MemberAccess(access, field);
                        if (value1 == null || value2 == null)
                        {
                            differences.Add(NewDifference(fieldPath, value1, value2, fieldAccess));
                            continue;
                        }

                        if (IsSimpleType(field.FieldType))
                        {
                            if (!value1.Equals(value2))
                            {
                                differences.Add(NewDifference(fieldPath, value1, value2, fieldAccess));
                            }
                        }
                        else
                        {
                            List<Difference> nestedDiffs = CompareObjectsNonGeneric(value1, value2, fieldPath, depth + 1, visitedPairs, fieldAccess);
                            differences.AddRange(nestedDiffs);
                        }
                    }
                    catch (Exception)
                    {
                        // Skip fields that throw exceptions
                    }
                }
            }
            catch (Exception)
            {
                // Silently ignore comparison errors
            }

            return differences;
        }

        /// <summary>
        /// Compares two objects when their type is not known at compile time
        /// </summary>
        private static List<Difference> CompareObjectsNonGeneric(object obj1, object obj2, string path, int depth, HashSet<ObjectPair> visitedPairs, AccessPath access)
        {
            if (depth > MAX_DEPTH)
            {
                return new List<Difference>();
            }

            if (obj1 == null || obj2 == null)
            {
                return new List<Difference> { NewDifference(path, obj1, obj2, access) };
            }

            Type type = obj1.GetType();
            MethodInfo method = typeof(ObjectComparer)
                .GetMethod(nameof(CompareInternal), BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(type);

            return (List<Difference>)method.Invoke(null, new object[] { obj1, obj2, path, depth, visitedPairs, access });
        }

        private static bool ShouldSkip(MemberInfo member)
        {
            if (SkipProperties.Contains(member.Name))
            {
                return true;
            }

            // Reading material or mesh on these types instantiates a private copy of the asset
            Type[] declaringBaseTypes;
            if (TypeQualifiedSkipProperties.TryGetValue(member.Name, out declaringBaseTypes))
            {
                foreach (Type baseType in declaringBaseTypes)
                {
                    if (baseType.IsAssignableFrom(member.DeclaringType))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Determines if a type should be treated as simple (compared directly without recursion)
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns>True if the type is simple, false otherwise</returns>
        private static bool IsSimpleType(Type type)
        {
            return type.IsPrimitive
                   || type == typeof(string)
                   || type == typeof(decimal)
                   || type == typeof(DateTime)
                   || type == typeof(DateTimeOffset)
                   || type == typeof(TimeSpan)
                   || type == typeof(Guid)
                   || type.IsEnum
                   || SimpleTypeNames.Contains(type.Name)
                   || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>)
                                          && IsSimpleType(Nullable.GetUnderlyingType(type)));
        }

        private static readonly HashSet<Type> IntegralTypes = new HashSet<Type>
        {
            typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
            typeof(int), typeof(uint), typeof(long), typeof(ulong)
        };

        internal static string GenerateMatchingStatement(Difference difference)
        {
            if (difference.AssignTarget == null)
            {
                return "";
            }

            string literal = FormatLiteral(difference.RawValue1, difference.DeclaredType);
            return literal == null ? "" : $"{difference.AssignTarget} = {literal};";
        }

        private static string FormatLiteral(object value, Type type)
        {
            Type nullableOf = Nullable.GetUnderlyingType(type);
            if (nullableOf != null)
            {
                if (value == null)
                {
                    return "null";
                }
                type = nullableOf;
            }

            if (type == typeof(string))
            {
                return value == null ? "null" : StringLiteral((string)value);
            }
            if (value == null)
            {
                return null;
            }
            if (type == typeof(bool))
            {
                return (bool)value ? "true" : "false";
            }
            if (IntegralTypes.Contains(type))
            {
                return ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
            }
            if (type == typeof(float))
            {
                return FloatLiteral((float)value);
            }
            if (type == typeof(double))
            {
                return DoubleLiteral((double)value);
            }
            if (type.IsEnum)
            {
                return EnumLiteral(value, type);
            }
            if (type == typeof(Vector2))
            {
                Vector2 v = (Vector2)value;
                return Construct("Vector2", v.x, v.y);
            }
            if (type == typeof(Vector3))
            {
                Vector3 v = (Vector3)value;
                return Construct("Vector3", v.x, v.y, v.z);
            }
            if (type == typeof(Vector4))
            {
                Vector4 v = (Vector4)value;
                return Construct("Vector4", v.x, v.y, v.z, v.w);
            }
            if (type == typeof(Quaternion))
            {
                Quaternion q = (Quaternion)value;
                return Construct("Quaternion", q.x, q.y, q.z, q.w);
            }
            if (type == typeof(Color))
            {
                Color c = (Color)value;
                return Construct("Color", c.r, c.g, c.b, c.a);
            }
            if (type == typeof(Color32))
            {
                Color32 c = (Color32)value;
                return $"new Color32({c.r}, {c.g}, {c.b}, {c.a})";
            }
            if (type == typeof(Rect))
            {
                Rect r = (Rect)value;
                return Construct("Rect", r.x, r.y, r.width, r.height);
            }
            return null;
        }

        private static string Construct(string typeName, params float[] parts)
        {
            string[] literals = new string[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                literals[i] = FloatLiteral(parts[i]);
            }
            return $"new {typeName}({string.Join(", ", literals)})";
        }

        private static string FloatLiteral(float value)
        {
            if (float.IsNaN(value))
            {
                return "float.NaN";
            }
            if (float.IsInfinity(value))
            {
                return value > 0 ? "float.PositiveInfinity" : "float.NegativeInfinity";
            }

            return value.ToString("R", CultureInfo.InvariantCulture) + "f";
        }

        private static string DoubleLiteral(double value)
        {
            if (double.IsNaN(value))
            {
                return "double.NaN";
            }
            if (double.IsInfinity(value))
            {
                return value > 0 ? "double.PositiveInfinity" : "double.NegativeInfinity";
            }

            return value.ToString("R", CultureInfo.InvariantCulture) + "d";
        }

        private static string EnumLiteral(object value, Type type)
        {
            string typeName = type.FullName.Replace('+', '.');
            if (Enum.IsDefined(type, value))
            {
                return typeName + "." + Enum.GetName(type, value);
            }

            object number = Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture);
            string digits = ((IFormattable)number).ToString(null, CultureInfo.InvariantCulture);
            return digits.StartsWith("-") ? $"({typeName})({digits})" : $"({typeName}){digits}";
        }

        private static string StringLiteral(string value)
        {
            StringBuilder literal = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\':
                        literal.Append("\\\\");
                        break;
                    case '"':
                        literal.Append("\\\"");
                        break;
                    default:
                        if (char.IsControl(c) || char.IsSurrogate(c) || c == '\u2028' || c == '\u2029')
                        {
                            literal.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            literal.Append(c);
                        }
                        break;
                }
            }
            return literal.Append('"').ToString();
        }
    }

    /// <summary>
    /// Represents a single difference between two objects
    /// </summary>
    public class Difference
    {
        /// <summary>
        /// The path to the property or field that differs (e.g. "Person.Address.Street")
        /// </summary>
        public string PropertyPath { get; set; }

        /// <summary>
        /// The string representation of the value from the first object
        /// </summary>
        public string Value1 { get; set; }

        /// <summary>
        /// The string representation of the value from the second object
        /// </summary>
        public string Value2 { get; set; }

        internal object RawValue1 { get; set; }

        internal Type DeclaredType { get; set; }

        internal string AssignTarget { get; set; }

        /// <summary>
        /// Returns a formatted string representation of the difference
        /// </summary>
        public override string ToString()
        {
            return $"{PropertyPath}: '{Value1}' → '{Value2}'";
        }
    }
}
