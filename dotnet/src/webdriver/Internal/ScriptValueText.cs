// <copyright file="ScriptValueText.cs" company="Selenium Committers">
// Licensed to the Software Freedom Conservancy (SFC) under one
// or more contributor license agreements.  See the NOTICE file
// distributed with this work for additional information
// regarding copyright ownership.  The SFC licenses this file
// to you under the Apache License, Version 2.0 (the
// "License"); you may not use this file except in compliance
// with the License.  You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing,
// software distributed under the License is distributed on an
// "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
// KIND, either express or implied.  See the License for the
// specific language governing permissions and limitations
// under the License.
// </copyright>

using System.Collections;
using System.Globalization;
using System.Text;

namespace OpenQA.Selenium.Internal;

/// <summary>
/// Writes a value that the browser returned as text, the way the Java bindings do, so that every binding gives the
/// same text for the same value.
/// </summary>
internal static class ScriptValueText
{
    /// <summary>
    /// Writes a value as text.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or <see langword="null"/> if the value is <see langword="null"/>.</returns>
    public static string? From(object? value)
    {
        if (value is null)
        {
            return null;
        }

        StringBuilder builder = new StringBuilder();
        Write(builder, value);
        return builder.ToString();
    }

    private static void Write(StringBuilder builder, object? value)
    {
        switch (value)
        {
            case null:
                builder.Append("null");
                break;
            case string text:
                builder.Append(text);
                break;
            case bool boolean:
                // Lowercase, as JavaScript writes them, rather than .NET's "True" and "False".
                builder.Append(boolean ? "true" : "false");
                break;
            case IFormattable number:
                // The same in every culture, so that a decimal point stays a point.
                builder.Append(number.ToString(null, CultureInfo.InvariantCulture));
                break;
            case IDictionary dictionary:
                builder.Append('{');
                string separator = string.Empty;
                foreach (DictionaryEntry entry in dictionary)
                {
                    builder.Append(separator);
                    Write(builder, entry.Key);
                    builder.Append('=');
                    Write(builder, entry.Value);
                    separator = ", ";
                }

                builder.Append('}');
                break;
            case IEnumerable items:
                builder.Append('[');
                string itemSeparator = string.Empty;
                foreach (object? item in items)
                {
                    builder.Append(itemSeparator);
                    Write(builder, item);
                    itemSeparator = ", ";
                }

                builder.Append(']');
                break;
            default:
                builder.Append(value);
                break;
        }
    }
}
