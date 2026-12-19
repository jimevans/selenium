// <copyright file="PageFunctions.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The names of the functions in the preload script, which is in the Scripts directory.
/// </summary>
internal static class PageFunctions
{
    /// <summary>
    /// Does nothing, which is enough to find out whether elements are still in the document.
    /// </summary>
    public const string CheckArguments = "checkArguments";

    /// <summary>
    /// Empties an element as Element Clear does.
    /// </summary>
    public const string Clear = "clear";

    /// <summary>
    /// Searches by XPath when the browser's own search fails.
    /// </summary>
    public const string FindByXPath = "findByXPath";

    /// <summary>
    /// Searches in ways that the browser cannot, such as by the text of a link.
    /// </summary>
    public const string FindElements = "findElements";

    /// <summary>
    /// Gets the element that has the focus.
    /// </summary>
    public const string GetActiveElement = "getActiveElement";

    /// <summary>
    /// Gets the computed value of a CSS property.
    /// </summary>
    public const string GetCssValue = "getCssValue";

    /// <summary>
    /// Gets an attribute as it is in the markup.
    /// </summary>
    public const string GetDomAttribute = "getDomAttribute";

    /// <summary>
    /// Gets the window that a frame element holds.
    /// </summary>
    public const string GetFrameByElement = "getFrameByElement";

    /// <summary>
    /// Gets the window of a frame by its position.
    /// </summary>
    public const string GetFrameByIndex = "getFrameByIndex";

    /// <summary>
    /// Finds where a frame's content starts in the document that holds it.
    /// </summary>
    public const string GetFrameOffset = "getFrameOffset";

    /// <summary>
    /// Returns nothing for the document that was marked, or how far a different one has loaded.
    /// </summary>
    public const string GetMarkedState = "getMarkedState";

    /// <summary>
    /// Gets the markup of the document.
    /// </summary>
    public const string GetPageSource = "getPageSource";

    /// <summary>
    /// Gets the position of an element in the document.
    /// </summary>
    public const string GetRect = "getRect";

    /// <summary>
    /// Gets the tag name of an element.
    /// </summary>
    public const string GetTagName = "getTagName";

    /// <summary>
    /// Gets the text of an element as it is displayed.
    /// </summary>
    public const string GetText = "getText";

    /// <summary>
    /// Gets the position of an element in the part of the document that is in view.
    /// </summary>
    public const string GetViewportRect = "getViewportRect";

    /// <summary>
    /// Gets the size of the part of the document that is in view.
    /// </summary>
    public const string GetViewportSize = "getViewportSize";

    /// <summary>
    /// Says whether a navigation has begun since the count was reset.
    /// </summary>
    public const string HasNavigated = "hasNavigated";

    /// <summary>
    /// Says whether an element is displayed.
    /// </summary>
    public const string IsDisplayed = "isDisplayed";

    /// <summary>
    /// Says whether an element is enabled.
    /// </summary>
    public const string IsEnabled = "isEnabled";

    /// <summary>
    /// Says whether an element is selected.
    /// </summary>
    public const string IsSelected = "isSelected";

    /// <summary>
    /// Marks the document, to tell it from another that takes its place.
    /// </summary>
    public const string MarkDocument = "markDocument";

    /// <summary>
    /// Gets ready for a sequence of actions, and finds where each element is.
    /// </summary>
    public const string PrepareActions = "prepareActions";

    /// <summary>
    /// Gets ready for a click, and finds where to click.
    /// </summary>
    public const string PrepareClick = "prepareClick";

    /// <summary>
    /// Gets ready for keys to be pressed.
    /// </summary>
    public const string PrepareSendKeys = "prepareSendKeys";

    /// <summary>
    /// Forgets navigations that were already under way.
    /// </summary>
    public const string ResetNavigations = "resetNavigations";

    /// <summary>
    /// Brings an element into view.
    /// </summary>
    public const string ScrollIntoView = "scrollIntoView";

    /// <summary>
    /// Selects an option as a click would.
    /// </summary>
    public const string SelectOption = "selectOption";
}
