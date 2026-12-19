// <copyright file="PointerTracker.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Knows where each pointer is in the window, and works out where its next actions happen.
/// </summary>
internal sealed class PointerTracker
{
    private readonly Dictionary<string, ViewportPoint> positions = [];

    /// <summary>
    /// Moves a pointer.
    /// </summary>
    /// <param name="pointerId">The ID of the pointer.</param>
    /// <param name="position">Its new position.</param>
    /// <returns><see langword="false"/> if it was already there.</returns>
    public bool MoveTo(string pointerId, ViewportPoint position)
    {
        bool isSamePosition = this.positions.TryGetValue(pointerId, out ViewportPoint last) && last == position;
        this.positions[pointerId] = position;
        return !isSamePosition;
    }

    /// <summary>
    /// Forgets where every pointer is.
    /// </summary>
    public void Reset()
    {
        this.positions.Clear();
    }

    /// <summary>
    /// Works out where in the window each pointer and wheel action happens.
    /// </summary>
    /// <remarks>
    /// Chrome accepts positions beyond the edge of the window, so they are checked here. In a window, elements stay as
    /// they are for the browser to find, because one action can move the element that the next one uses.
    /// </remarks>
    /// <param name="sources">The input sources, in their classic shape.</param>
    /// <param name="elements">Where each element that an action starts from is, by its ID.</param>
    /// <param name="isInFrame">Whether the actions were written for a frame.</param>
    /// <param name="frame">Where the content of that frame starts in the window.</param>
    /// <param name="viewport">The size of the window's page.</param>
    /// <returns>The input sources, with positions that fit the window.</returns>
    /// <exception cref="BiDiCommandException">If a position is outside the window.</exception>
    public List<Dictionary<string, object>> Place(
        List<Dictionary<string, object>> sources,
        Dictionary<string, ViewportPoint> elements,
        bool isInFrame,
        ViewportPoint frame,
        ViewportSize viewport)
    {
        bool hasScrolled = false;
        List<Dictionary<string, object>> placedSources = [];
        foreach (Dictionary<string, object> source in sources)
        {
            string id = source["id"].ToString()!;
            List<object> actions = [];
            foreach (Dictionary<string, object> action in ((IEnumerable)source["actions"]).Cast<Dictionary<string, object>>())
            {
                if (action["type"] is not ("pointerMove" or "scroll"))
                {
                    actions.Add(action);
                    continue;
                }

                double x = ScriptValues.ReadDouble(action!, "x");
                double y = ScriptValues.ReadDouble(action!, "y");
                Dictionary<string, object> placed = new(action);
                object? origin = action.TryGetValue("origin", out object? value) ? value : null;
                if (origin is IDictionary reference)
                {
                    ViewportPoint center = elements[reference[WebElement.ElementReferencePropertyName]!.ToString()!];
                    x += center.X + frame.X;
                    y += center.Y + frame.Y;
                }
                else if (origin is "pointer")
                {
                    this.positions.TryGetValue(id, out ViewportPoint last);
                    x += last.X;
                    y += last.Y;
                }
                else
                {
                    x += frame.X;
                    y += frame.Y;
                }

                // Classic drivers let a pointer move to an element that is out of view.
                bool mustBeInView = !hasScrolled && (action["type"] is "scroll" || origin is not IDictionary);
                if (mustBeInView && (x < 0 || y < 0 || x > viewport.Width || y > viewport.Height))
                {
                    string place = string.Format(CultureInfo.InvariantCulture, "({0}, {1})", x, y);
                    throw new BiDiCommandException(WebDriverError.MoveTargetOutOfBounds, $"move target out of bounds: {place} is outside the window");
                }

                if (isInFrame && origin is not "pointer")
                {
                    placed["x"] = x;
                    placed["y"] = y;
                    placed["origin"] = "viewport";
                }

                hasScrolled |= action["type"] is "scroll" && (ScriptValues.ReadDouble(action!, "deltaX") != 0 || ScriptValues.ReadDouble(action!, "deltaY") != 0);
                if (action["type"] is "pointerMove")
                {
                    this.positions[id] = new ViewportPoint(x, y);
                }

                actions.Add(placed);
            }

            placedSources.Add(new(source) { ["actions"] = actions });
        }

        return placedSources;
    }
}
