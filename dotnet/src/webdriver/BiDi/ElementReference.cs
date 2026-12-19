// <copyright file="ElementReference.cs" company="Selenium Committers">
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

using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Creates the references that classic WebDriver uses for elements and shadow roots.
/// </summary>
internal static class ElementReference
{
    /// <summary>
    /// Refers to the element that a command acts on.
    /// </summary>
    /// <param name="parameters">The parameters of the command.</param>
    /// <returns>The reference.</returns>
    public static Dictionary<string, object?> ForElement(Dictionary<string, object?> parameters)
    {
        return new Dictionary<string, object?> { [WebElement.ElementReferencePropertyName] = parameters["id"] };
    }

    /// <summary>
    /// Refers to the shadow root that a command acts on.
    /// </summary>
    /// <param name="parameters">The parameters of the command.</param>
    /// <returns>The reference.</returns>
    public static Dictionary<string, object?> ForShadowRoot(Dictionary<string, object?> parameters)
    {
        return new Dictionary<string, object?> { [ShadowRoot.ShadowRootReferencePropertyName] = parameters["id"] };
    }

    /// <summary>
    /// Refers over BiDi to the element that a command acts on.
    /// </summary>
    /// <param name="parameters">The parameters of the command.</param>
    /// <returns>The reference.</returns>
    public static SharedReference ToSharedReference(Dictionary<string, object?> parameters)
    {
        return new SharedReference(parameters["id"]!.ToString()!);
    }
}
