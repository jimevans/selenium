// <copyright file="FrameLocator.cs" company="Selenium Committers">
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

using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Finds where frames are in the pages that hold them.
/// </summary>
internal sealed class FrameLocator
{
    private readonly BiDiSession session;
    private readonly ScriptRunner scripts;

    public FrameLocator(BiDiSession session, ScriptRunner scripts)
    {
        this.session = session;
        this.scripts = scripts;
    }

    /// <summary>
    /// Finds the element that holds a frame.
    /// </summary>
    /// <param name="frame">The ID of the frame.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The element.</returns>
    public async Task<SharedReference> FindFrameElementAsync(string frame, CancellationToken cancellationToken)
    {
        string parent = this.session.State.GetParentId(frame) ?? throw new BiDiCommandException(WebDriverError.NoSuchWindow, "no such window: the frame has been removed");
        LocateNodesCommandParameters command = new(parent, new ContextLocator(frame)) { MaxNodeCount = 1 };
        LocateNodesCommandResult result = await this.session.Connection.BrowsingContext.LocateNodesAsync(command, null, cancellationToken).ConfigureAwait(false);
        return result.Nodes[0].ToSharedReference();
    }

    /// <summary>
    /// Finds where the current frame starts in its window.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The position of the frame's content, which is zero for a window.</returns>
    public async Task<ViewportPoint> GetFramePositionAsync(CancellationToken cancellationToken)
    {
        double left = 0;
        double top = 0;
        for (string frame = this.session.CurrentContext; this.session.State.GetParentId(frame) is { } parent; frame = parent)
        {
            SharedReference holder = await this.FindFrameElementAsync(frame, cancellationToken).ConfigureAwait(false);
            Dictionary<string, object?> reference = new() { [WebElement.ElementReferencePropertyName] = holder.SharedId };
            object? offset = await this.scripts.CallAsync(PageFunctions.GetFrameOffset, [reference], cancellationToken, parent).ConfigureAwait(false);
            left += ScriptValues.ReadDouble(offset, "x");
            top += ScriptValues.ReadDouble(offset, "y");
        }

        return new ViewportPoint(left, top);
    }
}
