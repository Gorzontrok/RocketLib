using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RocketLib;

#pragma warning disable CS1584
#pragma warning disable CS1658
#pragma warning disable CS1711

public static class HarmonyExtensions
{
    public const char PATH_SEPARATOR = '.';

    public static Traverse GetTraverse(this object obj)
    {
        if (obj as Traverse != null)
        {
            return (Traverse)obj;
        }
        return Traverse.Create(obj);
    }

    #region Fields
    /// <summary>
    /// Get the value of a field as <typeparamref name="T" />
    /// </summary>
    /// <seealso cref="HarmonyLib.Traverse.Field(string).GetValue{T}()" />
    /// <typeparam name="T"></typeparam>
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <returns></returns>
    public static T GetFieldValue<T>(this object obj, string fieldName)
    {
        return obj.GetTraverse().Field(fieldName).GetValue<T>();
    }

    /// <summary>
    /// Get the value of a field
    /// </summary>
    /// <seealso cref="HarmonyLib.Traverse.Field(string).GetValue()" />
    /// <typeparam name="T"></typeparam>
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <returns></returns>
    public static object GetFieldValue(this object obj, string fieldName)
    {
        return obj.GetTraverse().Field(fieldName).GetValue();
    }

    /// <summary>
    /// Set the value of the field <paramref name="fieldName" /> with <paramref name="value" />
    /// </summary>
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <param name="value"></param>
    public static Traverse SetFieldValue(this object obj, string fieldName, object value)
    {
        return obj.GetTraverse().Field(fieldName).SetValue(value);
    }

    /// <summary>
    /// Set the value of the field <paramref name="fieldName" /> with <paramref name="value" />
    /// </summary>
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <param name="value"></param>
    public static Traverse SetFieldValue<T>(this object obj, string fieldName, T value)
    {
        return obj.GetTraverse().Field(fieldName).SetValue(value);
    }
    #endregion

    #region Methods
    /// <summary>
    /// Call a method then return value as <typeparamref name="T" />
    /// </summary>
    /// <seealso cref="HarmonyLib.Traverse.Method(string, object[]).GetValue{T}()" />
    /// <typeparam name="T"></typeparam>
    /// <param name="obj"></param>
    /// <param name="methodName"></param>
    /// <param name="arguments"></param>
    /// <returns></returns>
    public static T CallMethod<T>(this object obj, string methodName, params object[] arguments)
    {
        return obj.GetTraverse().Method(methodName, arguments).GetValue<T>();
    }

    /// <summary>
    /// Call a method then return value
    /// </summary>
    /// <seealso cref="HarmonyLib.Traverse.Method(string, object[]).GetValue()" />
    /// <typeparam name="T"></typeparam>
    /// <param name="obj"></param>
    /// <param name="methodName"></param>
    /// <param name="arguments"></param>
    /// <returns></returns>
    public static object CallMethod(this object obj, string methodName, params object[] arguments)
    {
        return obj.GetTraverse().Method(methodName, arguments).GetValue();
    }
    #endregion

    #region Specific Fields
    /// <summary>
    /// Get bool field value
    /// </summary>
    /// <seealso cref="GetFieldValue{bool}(object, string)" />
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <returns></returns>
    public static bool GetBool(this object obj, string fieldName)
    {
        return obj.GetFieldValue<bool>(fieldName);
    }

    /// <summary>
    /// Get float field value
    /// </summary>
    /// <seealso cref="GetFieldValue{float}(object, string)" />
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <returns></returns>
    public static float GetFloat(this object obj, string fieldName)
    {
        return obj.GetFieldValue<float>(fieldName);
    }

    /// <summary>
    /// Get int field value
    /// </summary>
    /// <seealso cref="GetFieldValue{float}(object, string)" />
    /// <param name="obj"></param>
    /// <param name="fieldName"></param>
    /// <returns></returns>
    public static int GetInt(this object obj, string fieldName)
    {
        return obj.GetFieldValue<int>(fieldName);
    }
    #endregion

    // Kept for backwards compatibility
    public static void DynamicFieldsValueSetter(this object obj, Dictionary<string, object> map, string[] skipTheseFields, Action<Traverse, string, object> setter)
    {
        obj.DynamicFieldsValueSetter(map, skipTheseFields, setter, null);
    }

    /// <summary>
    /// Set multiple fields on an object from a <see cref="Dictionary{string, object}" />
    /// Can navigate through instances from fields using the separator <see cref="PATH_SEPARATOR" /> in the <see cref="Dictionary{string, object}" /> key.
    /// <seealso cref="FindFieldWithPath(object, string)" />
    /// </summary>
    /// <param name="obj"></param>
    /// <param name="map">Key: Field Name | Value: the value to give to the field</param>
    /// <param name="skipTheseFields">Fields to ignore</param>
    /// <param name="setter">Custom action to set fields</param>
    /// <param name="context">Optional label included in "field not found" warnings to identify the caller (e.g., a config section name). Defaults to null.</param>
    /// <param name="onProblem">Optional callback taking (key, message, exception) for an unknown key, with a null exception, or a key that failed to set, called in place of the log unless it throws.</param>
    public static void DynamicFieldsValueSetter(this object obj, Dictionary<string, object> map, string[] skipTheseFields = null, Action<Traverse, string, object> setter = null, string context = null, Action<string, string, Exception> onProblem = null)
    {
        if (setter == null)
        {
            setter = (t, s, o) => t.SetValue(o);
        }

        if (skipTheseFields == null)
        {
            skipTheseFields = new string[0];
        }

        Traverse traverse = obj.GetTraverse();
        Traverse field = traverse;
        List<KeyValuePair<Traverse, object>> parents = new List<KeyValuePair<Traverse, object>>();
        foreach (KeyValuePair<string, object> kvp in map)
        {
            try
            {
                if (!skipTheseFields.Contains(kvp.Key))
                {
                    parents.Clear();
                    field = WalkFieldPath(traverse, kvp.Key, parents);
                    if (field.GetValueType() == null)
                    {
                        string ctx = context != null ? $" ({context})" : "";
                        string suggestion = FindSimilarField(obj.GetType(), kvp.Key);
                        string message = suggestion != null
                            ? $"Field '{kvp.Key}' not found on {obj.GetType().Name}{ctx}. Did you mean '{suggestion}'?"
                            : $"Field '{kvp.Key}' not found on {obj.GetType().Name}{ctx}";
                        ReportProblem(onProblem, kvp.Key, message, null);
                        continue;
                    }
                    setter(field, kvp.Key, kvp.Value);
                    WriteBackValueTypes(parents);
                }
            }
            catch (Exception e)
            {
                string message = $"Key: {kvp.Key} ; Value: {kvp.Value}\nAt type field {field.GetValueType()}";
                ReportProblem(onProblem, kvp.Key, message, e);
            }
        }
    }

    private static void ReportProblem(Action<string, string, Exception> onProblem, string key, string message, Exception problem)
    {
        if (onProblem != null)
        {
            try
            {
                onProblem(key, message, problem);
                return;
            }
            catch (Exception callbackException)
            {
                LogProblem(message, problem);
                RocketMain.Logger.Exception($"onProblem threw for key '{key}'", callbackException);
                return;
            }
        }

        LogProblem(message, problem);
    }

    private static void LogProblem(string message, Exception problem)
    {
        if (problem == null)
        {
            RocketMain.Logger.Warning(message);
        }
        else
        {
            RocketMain.Logger.Exception(message, problem);
        }
    }

    private static string FindSimilarField(Type type, string name)
    {
        string nameLower = name.ToLower();
        string bestMatch = null;
        int bestDistance = int.MaxValue;

        Type current = type;
        while (current != null && current != typeof(object))
        {
            foreach (FieldInfo f in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                string fieldLower = f.Name.ToLower();
                if (fieldLower == nameLower)
                {
                    return f.Name;
                }

                int dist = LevenshteinDistance(nameLower, fieldLower);
                if (dist < bestDistance && dist <= 3)
                {
                    bestDistance = dist;
                    bestMatch = f.Name;
                }
            }
            current = current.BaseType;
        }
        return bestMatch;
    }

    private static int LevenshteinDistance(string a, string b)
    {
        if (a.Length == 0)
        {
            return b.Length;
        }
        if (b.Length == 0)
        {
            return a.Length;
        }

        int[,] d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++)
        {
            d[i, 0] = i;
        }
        for (int j = 0; j <= b.Length; j++)
        {
            d[0, j] = j;
        }

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                int del = d[i - 1, j] + 1;
                int ins = d[i, j - 1] + 1;
                int sub = d[i - 1, j - 1] + cost;
                d[i, j] = del < ins ? del < sub ? del : sub : ins < sub ? ins : sub;
            }
        }
        return d[a.Length, b.Length];
    }

    /// <summary>
    /// Use <see cref="PATH_SEPARATOR" /> to navigate through the objects.
    /// </summary>
    /// <example>
    /// We have 2 classes
    /// <code>
    /// class A
    /// {
    ///     B b;
    /// }
    /// class B
    /// {
    ///     int number = 8;
    /// }
    /// </code>
    /// If we want to get 'B.Number' from A, <paramref name="fieldPath" /> should be 'b.number'
    /// </example>
    /// <param name="obj"></param>
    /// <param name="fieldPath"></param>
    /// <returns></returns>
    public static Traverse FindFieldWithPath(this object obj, string fieldPath)
    {
        return FindFieldWithPath(obj.GetTraverse(), fieldPath);
    }

    /// <summary>
    /// Use <see cref="PATH_SEPARATOR" /> to navigate through the objects.
    /// </summary>
    /// <example>
    /// We have 2 classes
    /// <code>
    /// class A
    /// {
    ///     B b;
    /// }
    /// class B
    /// {
    ///     int number = 8;
    /// }
    /// </code>
    /// If we want to get 'B.Number' from A, <paramref name="fieldPath" /> should be 'b.number'
    /// </example>
    /// <param name="traverse"></param>
    /// <param name="fieldPath"></param>
    /// <returns></returns>
    public static Traverse FindFieldWithPath(this Traverse traverse, string fieldPath)
    {
        return WalkFieldPath(traverse, fieldPath, null);
    }

    private static Traverse WalkFieldPath(Traverse traverse, string fieldPath, List<KeyValuePair<Traverse, object>> parents)
    {
        Traverse field = traverse;
        string[] path = fieldPath.Split(PATH_SEPARATOR);
        for (int i = 0; i < path.Length; i++)
        {
            if (i > 0)
            {
                // A struct value is a boxed copy: the next segment must write into this same box so it can be stored back.
                object value = field.GetValue();
                if (parents != null)
                {
                    parents.Add(new KeyValuePair<Traverse, object>(field, value));
                }
                field = Traverse.Create(value);
            }
            field = field.Field(path[i]);
        }
        return field;
    }

    private static void WriteBackValueTypes(List<KeyValuePair<Traverse, object>> parents)
    {
        for (int i = parents.Count - 1; i >= 0; i--)
        {
            object value = parents[i].Value;
            if (value == null || !value.GetType().IsValueType)
            {
                return;
            }
            parents[i].Key.SetValue(value);
        }
    }
}
