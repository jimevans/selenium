// <copyright file="ITargetLocator.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Internal;

namespace OpenQA.Selenium;

/// <summary>
/// Defines the interface through which the user can locate a given frame or window.
/// </summary>
public interface ITargetLocator
{
    /// <summary>
    /// Select a frame by its (zero-based) index.
    /// </summary>
    /// <param name="frameIndex">The zero-based index of the frame to select.</param>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the frame cannot be found.</exception>
    [Obsolete("Use FrameAsync instead.")]
    IWebDriver Frame(int frameIndex);

    /// <summary>
    /// Select a frame by its (zero-based) index.
    /// </summary>
    /// <param name="frameIndex">The zero-based index of the frame to select.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the frame cannot be found.</exception>
    Task<IWebDriver> FrameAsync(int frameIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Select a frame by its name or ID.
    /// </summary>
    /// <param name="frameName">The name of the frame to select.</param>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the frame cannot be found.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="frameName"/> is <see langword="null"/>.</exception>
    [Obsolete("Use FrameAsync instead.")]
    IWebDriver Frame(string frameName);

    /// <summary>
    /// Select a frame by its name or ID.
    /// </summary>
    /// <param name="frameName">The name of the frame to select.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the frame cannot be found.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="frameName"/> is <see langword="null"/>.</exception>
    Task<IWebDriver> FrameAsync(string frameName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Select a frame using its previously located <see cref="IWebElement"/>
    /// </summary>
    /// <param name="frameElement">The frame element to switch to.</param>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the element is neither a FRAME nor an IFRAME element.</exception>
    /// <exception cref="StaleElementReferenceException">If the element is no longer valid.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="frameElement"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="frameElement"/> cannot be converted to an <see cref="IWebDriverObjectReference"/>.</exception>
    [Obsolete("Use FrameAsync instead.")]
    IWebDriver Frame(IWebElement frameElement);

    /// <summary>
    /// Select a frame using its previously located <see cref="IWebElement"/>.
    /// </summary>
    /// <param name="frameElement">The frame element to switch to.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    /// <exception cref="NoSuchFrameException">If the element is neither a FRAME nor an IFRAME element.</exception>
    /// <exception cref="StaleElementReferenceException">If the element is no longer valid.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="frameElement"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="frameElement"/> cannot be converted to an <see cref="IWebDriverObjectReference"/>.</exception>
    Task<IWebDriver> FrameAsync(IWebElement frameElement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Select the parent frame of the currently selected frame.
    /// </summary>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    [Obsolete("Use ParentFrameAsync instead.")]
    IWebDriver ParentFrame();

    /// <summary>
    /// Select the parent frame of the currently selected frame.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    Task<IWebDriver> ParentFrameAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Switches the focus of future commands for this driver to the window with the given name.
    /// </summary>
    /// <param name="windowName">The name of the window to select.</param>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the given window.</returns>
    /// <exception cref="NoSuchWindowException">If the window cannot be found.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="windowName"/> is <see langword="null"/>.</exception>
    [Obsolete("Use WindowAsync instead.")]
    IWebDriver Window(string windowName);

    /// <summary>
    /// Switches the focus of future commands for this driver to the window with the given name.
    /// </summary>
    /// <param name="windowHandleOrName">The name of the window to select.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the given window.</returns>
    /// <exception cref="NoSuchWindowException">If the window cannot be found.</exception>
    /// <exception cref="ArgumentNullException">If <paramref name="windowHandleOrName"/> is <see langword="null"/>.</exception>
    Task<IWebDriver> WindowAsync(string windowHandleOrName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new browser window and switches the focus for future commands
    /// of this driver to the new window.
    /// </summary>
    /// <param name="typeHint">The type of new browser window to be created.
    /// The created window is not guaranteed to be of the requested type; if
    /// the driver does not support the requested type, a new browser window
    /// will be created of whatever type the driver does support.</param>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the new browser.</returns>
    [Obsolete("Use NewWindowAsync instead.")]
    IWebDriver NewWindow(WindowType typeHint);

    /// <summary>
    /// Creates a new browser window and switches the focus for future commands
    /// of this driver to the new window.
    /// </summary>
    /// <param name="typeHint">The type of new browser window to be created.
    /// The created window is not guaranteed to be of the requested type; if
    /// the driver does not support the requested type, a new browser window
    /// will be created of whatever type the driver does support.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the new browser.</returns>
    Task<IWebDriver> NewWindowAsync(WindowType typeHint, CancellationToken cancellationToken = default);

    /// <summary>
    /// Selects either the first frame on the page or the main document when a page contains iFrames.
    /// </summary>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the default frame.</returns>
    [Obsolete("Use DefaultContentAsync instead.")]
    IWebDriver DefaultContent();

    /// <summary>
    /// Selects either the first frame on the page or the main document when a page contains iFrames.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the default frame.</returns>
    Task<IWebDriver> DefaultContentAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Switches to the element that currently has the focus, or the body element
    /// if no element with focus can be detected.
    /// </summary>
    /// <returns>An <see cref="IWebElement"/> instance representing the element
    /// with the focus, or the body element if no element with focus can be detected.</returns>
    [Obsolete("Use ActiveElementAsync instead.")]
    IWebElement ActiveElement();

    /// <summary>
    /// Switches to the element that currently has the focus, or the body element
    /// if no element with focus can be detected.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebElement"/> instance representing the element
    /// with the focus, or the body element if no element with focus can be detected.</returns>
    Task<IWebElement> ActiveElementAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Switches to the currently active modal dialog for this particular driver instance.
    /// </summary>
    /// <returns>A handle to the dialog.</returns>
    [Obsolete("Use AlertAsync instead.")]
    IAlert Alert();

    /// <summary>
    /// Switches to the currently active modal dialog for this particular driver instance.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A handle to the dialog.</returns>
    Task<IAlert> AlertAsync(CancellationToken cancellationToken = default);
}
