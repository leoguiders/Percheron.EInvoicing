/*
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;


namespace Percheron.EInvoicing
{
    internal static class EnumExtensions
    {
        internal static string EnumToString<T>(this T value) where T : Enum
        {
            if (typeof(T) == typeof(Profile))
            {
                throw new InvalidOperationException("This method is not allowed for Profile enum. Please use Profile extension functions instead.");
            }

            // EnumStringValue if set, member name otherwise; undefined values fall back to the number
            if (EnumCodeCache<T>.ToCode.TryGetValue(value, out string code))
            {
                return code;
            }

            return value.ToString("g");
        } // !EnumToString()


        internal static string EnumToString<T>(this T? value) where T : struct, Enum
        {
            if (typeof(T) == typeof(Profile))
            {
                throw new InvalidOperationException("This method is not allowed for Profile enum. Please use Profile extension functions instead.");
            }

            if (!value.HasValue)
            {
                return String.Empty;
            }

            return EnumToString(value.Value);
        } // !EnumToString()


        internal static T IntToEnum<T>(this int value) where T : Enum
        {
            if (Enum.IsDefined(typeof(T), value))
            {
                return (T)Enum.ToObject(typeof(T), value);
            }
            else
            {
                return default;
            }
        } // !IntToEnum()

        internal static T StringToEnum<T>(this string value) where T : struct, Enum
        {
            T? result = StringToNullableEnum<T>(value);
            if (result.HasValue)
            {
                return result.Value;
            }
            else
            {
                return default;
            }
        } // !StringToEnum()


        internal static T? StringToNullableEnum<T>(this string value) where T : struct, Enum
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            // EnumStringValue, its legacy values, or the member name (case-insensitive).
            // Numeric strings are deliberately not parsed as enum values: an unknown code such as "999"
            // must not turn into whatever member happens to have that number.
            if (EnumCodeCache<T>.FromCode.TryGetValue(value, out T result))
            {
                return result;
            }

            return null;
        } // !StringToNullableEnum()


        internal static int EnumToInt<T>(this T value) where T : Enum
        {
            return (int)(object)value;
        } // !EnumToInt()


/*
        internal static string GetDescriptionAttribute<T>(this T value) where T : Enum
        {
            FieldInfo field = value.GetType().GetField(value.ToString());
            if (field == null)
            {
                return null;
            }
            DescriptionAttribute attribute = field.GetCustomAttribute<DescriptionAttribute>();
            return attribute?.Description;
        } // !GetDescriptionAttribute()


        internal static T FromDescription<T>(string code) where T : Enum
        {
            if (string.IsNullOrEmpty(code))
            {
                return default;
            }
            foreach (T value in Enum.GetValues(typeof(T)))
            {
                var description = value.GetDescriptionAttribute();
                if (description != null && description.Equals(code, StringComparison.OrdinalIgnoreCase))
                {
                    return value;
                }
            }
            return default;
        } // !FromDescription()
        */


        internal static bool In<T>(this T? input, params T[] allowedValues) where T : struct, Enum
        {
            if (input == null)
            {
                return false;
            }

            return allowedValues.Contains(input.Value);
        } // !In()
    }


    /// <summary>
    /// Per enum type: member -> code and code -> member, built once via reflection.
    /// The code list enums have thousands of members, scanning the attributes on every call is too slow.
    /// </summary>
    internal static class EnumCodeCache<T> where T : Enum
    {
        internal static readonly Dictionary<T, string> ToCode;
        internal static readonly Dictionary<string, T> FromCode;

        static EnumCodeCache()
        {
            ToCode = new Dictionary<T, string>();
            FromCode = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
            List<KeyValuePair<string, T>> legacy = new List<KeyValuePair<string, T>>();
            List<KeyValuePair<string, T>> names = new List<KeyValuePair<string, T>>();

            foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                T member = (T)field.GetValue(null);
                EnumStringValueAttribute attribute = field.GetCustomAttribute<EnumStringValueAttribute>();
                string code = attribute?.Value ?? field.Name;

                if (!ToCode.ContainsKey(member)) // first member wins for duplicate values
                {
                    ToCode[member] = code;
                }
                if (!FromCode.ContainsKey(code))
                {
                    FromCode[code] = member;
                }
                if (attribute != null)
                {
                    legacy.AddRange(attribute.LegacyValues.Select(v => new KeyValuePair<string, T>(v, member)));
                }
                names.Add(new KeyValuePair<string, T>(field.Name, member));
            }

            // official codes win over legacy values, legacy values over member names
            foreach (KeyValuePair<string, T> pair in legacy.Concat(names))
            {
                if (!FromCode.ContainsKey(pair.Key))
                {
                    FromCode[pair.Key] = pair.Value;
                }
            }
        } // !EnumCodeCache()
    }
}
