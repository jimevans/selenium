// <copyright file="ScriptValues.cs" company="Selenium Committers">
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
using System.Text.Json;
using OpenQA.Selenium.Internal;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Converts script arguments and results between the shapes of classic WebDriver and those that <see cref="PageScripts.CallInPage"/> uses.
/// </summary>
internal static class ScriptValues
{
    /// <summary>
    /// The key that marks a reference to a window or frame.
    /// </summary>
    public const string WindowReferenceKey = "window-fcc6-11e5-b4f8-330a88ab9d7f";

    // The status, whether the script navigated, and the JSON text come before the nodes.
    private const int FirstNode = 3;

    /// <summary>
    /// Writes arguments as JSON text, with references to elements replaced by their position in a list of nodes.
    /// </summary>
    /// <param name="arguments">The arguments, in classic shapes.</param>
    /// <param name="nodes">The list to add the nodes to.</param>
    /// <returns>The JSON text.</returns>
    public static string WriteArguments(object?[] arguments, List<SharedReference> nodes)
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream))
        {
            WriteArgument(writer, arguments, nodes);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// Reads a result from JSON text, with positions in a list of nodes replaced by classic references.
    /// </summary>
    /// <param name="text">The JSON text.</param>
    /// <param name="values">Everything the script returned, which includes the nodes.</param>
    /// <returns>The result, in classic shapes.</returns>
    public static object? ReadResult(string text, RemoteValueList values)
    {
        using JsonDocument json = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = 1000 });
        return ReadResult(json.RootElement, values);
    }

    /// <summary>
    /// Converts a value that the browser sent of its own accord, such as an argument of a console method or a value a
    /// page emitted, into the shapes of a classic script result: elements, shadow roots and windows as references,
    /// arrays and objects as arrays and dictionaries, and whole numbers as <see cref="long"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="context">The browsing context the value came from, if known, where any element it holds is.</param>
    /// <param name="state">The state of the session, which learns where the elements are.</param>
    /// <returns>The value in classic shapes. Something with no classic shape, such as a text node, is <see langword="null"/>.</returns>
    public static object? FromRemoteValue(RemoteValue value, string? context, BrowserState state)
    {
        switch (value)
        {
            case StringRemoteValue text:
                return text.Value;
            case BooleanRemoteValue boolean:
                return boolean.Value;
            case NumberRemoteValue number:
                return ReadNumber(number.Value);
            case DateRemoteValue date:
                return date.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            case NodeRemoteValue node:
                return ReadNode(node, context, state);
            case WindowProxyRemoteValue window:
                return ToReference(window, false);
            case CollectionRemoteValue { Value: { } items }:
                return items.Select(item => FromRemoteValue(item, context, state)).ToArray();
            case KeyValuePairCollectionRemoteValue { Value: { } pairs }:
                Dictionary<string, object?> result = [];
                foreach (KeyValuePair<object, RemoteValue> pair in pairs)
                {
                    string key = pair.Key is RemoteValue remoteKey ? Convert.ToString(FromRemoteValue(remoteKey, context, state), CultureInfo.InvariantCulture) ?? string.Empty : pair.Key.ToString() ?? string.Empty;
                    result[key] = FromRemoteValue(pair.Value, context, state);
                }

                return result;
            default:
                return null;
        }
    }

    /// <summary>
    /// Creates a classic reference to a node or window.
    /// </summary>
    /// <param name="value">The node or window.</param>
    /// <param name="isShadow">Whether the node is a shadow root.</param>
    /// <returns>The reference.</returns>
    public static Dictionary<string, object?> ToReference(RemoteValue value, bool isShadow)
    {
        if (value is WindowProxyRemoteValue window)
        {
            return new() { [WindowReferenceKey] = window.Value.BrowsingContextId };
        }

        string id = (value as NodeRemoteValue)?.SharedId
            ?? throw new WebDriverException("The browser returned an element without an ID.");
        return new() { [isShadow ? ShadowRoot.ShadowRootReferencePropertyName : WebElement.ElementReferencePropertyName] = id };
    }

    /// <summary>
    /// Reads a number from an object that a script returned.
    /// </summary>
    /// <param name="values">The object.</param>
    /// <param name="name">The name of the property that holds the number.</param>
    /// <returns>The number.</returns>
    public static double ReadDouble(object? values, string name)
    {
        return Convert.ToDouble(((Dictionary<string, object?>)values!)[name], CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Writes a value as JSON, replacing references to elements with their position in a list of nodes.
    /// </summary>
    private static void WriteArgument(Utf8JsonWriter writer, object? value, List<SharedReference> nodes)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string text:
                writer.WriteStringValue(text);
                break;
            case bool boolean:
                writer.WriteBooleanValue(boolean);
                break;
            case float single when !float.IsNaN(single) && !float.IsInfinity(single):
                writer.WriteNumberValue(ResponseValueJsonConverter.ToDouble(single));
                break;
            case float or double:
                double number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (double.IsNaN(number) || double.IsInfinity(number))
                {
                    writer.WriteNullValue();
                }
                else
                {
                    writer.WriteNumberValue(number);
                }

                break;
            case decimal exact:
                writer.WriteNumberValue(exact);
                break;
            case int or long or short or byte or sbyte or ushort or uint:
                writer.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
                break;
            case IDictionary dictionary:
                writer.WriteStartObject();
                bool isShadow = dictionary.Contains(ShadowRoot.ShadowRootReferencePropertyName);
                if (isShadow || dictionary.Contains(WebElement.ElementReferencePropertyName))
                {
                    string id = dictionary[isShadow ? ShadowRoot.ShadowRootReferencePropertyName : WebElement.ElementReferencePropertyName]!.ToString()!;
                    writer.WriteNumber("__seleniumRef", nodes.Count);
                    writer.WriteBoolean("shadow", isShadow);
                    nodes.Add(new SharedReference(id));
                }
                else
                {
                    foreach (DictionaryEntry entry in dictionary)
                    {
                        writer.WritePropertyName(entry.Key.ToString()!);
                        WriteArgument(writer, entry.Value, nodes);
                    }
                }

                writer.WriteEndObject();
                break;
            case IEnumerable items:
                writer.WriteStartArray();
                foreach (object? item in items)
                {
                    WriteArgument(writer, item, nodes);
                }

                writer.WriteEndArray();
                break;
            default:
                writer.WriteStringValue(value.ToString());
                break;
        }
    }

    /// <summary>
    /// Reads a value written by the page, replacing positions in a list of nodes with classic references.
    /// </summary>
    private static object? ReadResult(JsonElement json, RemoteValueList values)
    {
        switch (json.ValueKind)
        {
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.String:
                return json.GetString();
            case JsonValueKind.Number:
                return json.TryGetInt64(out long integer) ? (object)integer : json.GetDouble();
            case JsonValueKind.Array:
                return json.EnumerateArray().Select(item => ReadResult(item, values)).ToArray();
            case JsonValueKind.Object:
                if (json.TryGetProperty("__seleniumRef", out JsonElement position))
                {
                    return ToReference(values[position.GetInt32() + FirstNode], json.GetProperty("kind").GetString() == "shadow");
                }

                Dictionary<string, object?> result = [];
                foreach (JsonProperty property in json.EnumerateObject())
                {
                    result[property.Name] = ReadResult(property.Value, values);
                }

                return result;
            default:
                return null;
        }
    }

    private static object ReadNumber(double number)
    {
        // A classic result has whole numbers as integers, as JSON would.
        if (!double.IsNaN(number) && !double.IsInfinity(number) && Math.Floor(number) == number && Math.Abs(number) < long.MaxValue)
        {
            return (long)number;
        }

        return number;
    }

    private static Dictionary<string, object?>? ReadNode(NodeRemoteValue node, string? context, BrowserState state)
    {
        const uint ElementNode = 1;
        const uint FragmentNode = 11;
        if (node.SharedId is not { } id)
        {
            return null;
        }

        bool isShadow = node.Value?.NodeType == FragmentNode && node.Value.Mode is not null;
        if (node.Value?.NodeType != ElementNode && !isShadow)
        {
            // Only elements and shadow roots have classic references.
            return null;
        }

        if (context is not null)
        {
            state.ElementFound(context, id);
        }

        return ToReference(node, isShadow);
    }
}
