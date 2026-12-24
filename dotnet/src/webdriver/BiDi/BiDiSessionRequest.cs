// <copyright file="BiDiSessionRequest.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// A New Session request that asks for a BiDi connection.
/// </summary>
internal sealed class BiDiSessionRequest
{
    /// <summary>
    /// The unhandled prompt behavior that leaves prompts open.
    /// </summary>
    public const string IgnorePrompts = "ignore";

    /// <summary>
    /// The unhandled prompt behavior that classic WebDriver uses when the user does not ask for one.
    /// </summary>
    public const string DefaultPromptBehavior = "dismiss and notify";

    private BiDiSessionRequest(Dictionary<string, object?> parameters, object promptBehavior)
    {
        this.Parameters = parameters;
        this.PromptBehavior = promptBehavior;
    }

    /// <summary>
    /// Gets the parameters to send.
    /// </summary>
    public Dictionary<string, object?> Parameters { get; }

    /// <summary>
    /// Gets the unhandled prompt behavior the user asked for: a name, or a name for each type of prompt.
    /// </summary>
    public object PromptBehavior { get; }

    /// <summary>
    /// Adds what a BiDi session needs to a New Session request.
    /// </summary>
    /// <param name="parameters">The parameters of the New Session command.</param>
    /// <returns>The request, or <see langword="null"/> if the session should not use BiDi.</returns>
    public static BiDiSessionRequest? TryCreate(Dictionary<string, object?> parameters)
    {
        object? promptBehavior = null;
        if (!parameters.TryGetValue("capabilities", out object? value) || value is not Dictionary<string, object?> capabilities)
        {
            if (value is not Dictionary<string, object> nonNullable)
            {
                return null;
            }

            capabilities = nonNullable!;
        }

        List<Dictionary<string, object>> candidates = [.. GetCandidates(capabilities)];
        foreach (Dictionary<string, object> candidate in candidates)
        {
            // Only Chrome, Edge and Firefox have been tested. Others, including Safari, stay on HTTP.
            bool isSupported = candidate.TryGetValue(CapabilityType.BrowserName, out object? name) && name is "chrome" or "MicrosoftEdge" or "firefox";
            if (!isSupported || (candidate.TryGetValue(CapabilityType.WebSocketUrl, out object? requested) && requested is false))
            {
                return null;
            }

            // Prompts are left open for the client to deal with, which is what classic WebDriver does: it only acts on
            // a prompt when the next command finds it. The behavior the user asked for is applied by PromptCommands,
            // and alert handlers replace it. "ignore" alone does not cover beforeunload prompts, which both browsers
            // then accept themselves, so the map names them too. Chromedriver and geckodriver both take a map here.
            promptBehavior ??= candidate.TryGetValue(CapabilityType.UnhandledPromptBehavior, out object? behavior) ? behavior : null;
            candidate[CapabilityType.UnhandledPromptBehavior] = new Dictionary<string, object> { ["default"] = IgnorePrompts, ["beforeUnload"] = IgnorePrompts };
            candidate[CapabilityType.WebSocketUrl] = true;
        }

        Dictionary<string, object?> request = new(capabilities) { ["firstMatch"] = candidates.Cast<object>().ToList() };
        request.Remove("alwaysMatch");
        return new BiDiSessionRequest(new(parameters) { ["capabilities"] = request }, promptBehavior ?? DefaultPromptBehavior);
    }

    private static IEnumerable<Dictionary<string, object>> GetCandidates(Dictionary<string, object?> capabilities)
    {
        Dictionary<string, object> always = CopyCapabilities(capabilities.TryGetValue("alwaysMatch", out object? alwaysMatch) ? alwaysMatch : null);
        IEnumerable first = capabilities.TryGetValue("firstMatch", out object? firstMatch) && firstMatch is IEnumerable list ? list : Array.Empty<object>();
        bool isEmpty = true;
        foreach (object? entry in first)
        {
            isEmpty = false;
            Dictionary<string, object> merged = new(always);
            foreach (KeyValuePair<string, object> pair in CopyCapabilities(entry))
            {
                merged[pair.Key] = pair.Value;
            }

            yield return merged;
        }

        if (isEmpty)
        {
            yield return always;
        }
    }

    private static Dictionary<string, object> CopyCapabilities(object? source)
    {
        return source is IDictionary<string, object> dictionary ? new(dictionary) : [];
    }
}
