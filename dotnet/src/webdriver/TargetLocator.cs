// <copyright file="TargetLocator.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;
using OpenQA.Selenium.Internal;

namespace OpenQA.Selenium;

/// <summary>
/// Provides a mechanism for finding elements on the page with locators.
/// </summary>
internal sealed class TargetLocator : ITargetLocator
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="TargetLocator"/> class
    /// </summary>
    /// <param name="driver">The driver that is currently in use</param>
    /// <exception cref="ArgumentNullException">If <paramref name="driver"/> is <see langword="null"/>.</exception>
    public TargetLocator(WebDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        this.driver = driver;
    }

    /// <summary>
    /// Move to a different frame using its index
    /// </summary>
    /// <param name="frameIndex">The index of the </param>
    /// <returns>A WebDriver instance that is currently in use</returns>
    [Obsolete("Use FrameAsync instead.")]
    public IWebDriver Frame(int frameIndex)
    {
        return Task.Run(() => this.FrameAsync(frameIndex)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Move to a different frame using its index.
    /// </summary>
    /// <param name="frameIndex">The index of the </param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A WebDriver instance that is currently in use.</returns>
    public async Task<IWebDriver> FrameAsync(int frameIndex, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("id", frameIndex);
        await this.driver.ExecuteAsync(DriverCommand.SwitchToFrame, parameters, cancellationToken).ConfigureAwait(false);
        return this.driver;
    }

    /// <summary>
    /// Move to different frame using its name
    /// </summary>
    /// <param name="frameName">name of the frame</param>
    /// <returns>A WebDriver instance that is currently in use</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="frameName"/> is <see langword="null"/>.</exception>
    [Obsolete("Use FrameAsync instead.")]
    public IWebDriver Frame(string frameName)
    {
        return Task.Run(() => this.FrameAsync(frameName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Move to different frame using its name.
    /// </summary>
    /// <param name="frameName">name of the frame.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A WebDriver instance that is currently in use.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="frameName"/> is <see langword="null"/>.</exception>
    public async Task<IWebDriver> FrameAsync(string frameName, CancellationToken cancellationToken = default)
    {
        if (frameName == null)
        {
            throw new ArgumentNullException(nameof(frameName), "Frame name cannot be null");
        }

        string name = By.EscapeCssSelector(frameName);
        ReadOnlyCollection<IWebElement> frameElements = await this.driver.FindElementsAsync(By.CssSelector("frame[name='" + name + "'],iframe[name='" + name + "']"), cancellationToken).ConfigureAwait(false);
        if (frameElements.Count == 0)
        {
            frameElements = await this.driver.FindElementsAsync(By.CssSelector("frame#" + name + ",iframe#" + name), cancellationToken).ConfigureAwait(false);
            if (frameElements.Count == 0)
            {
                throw new NoSuchFrameException("No frame element found with name or id " + frameName);
            }
        }

        return await this.FrameAsync(frameElements[0], cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Move to a frame element.
    /// </summary>
    /// <param name="frameElement">a previously found FRAME or IFRAME element.</param>
    /// <returns>A WebDriver instance that is currently in use.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="frameElement"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="frameElement"/> cannot be converted to an <see cref="IWebDriverObjectReference"/>.</exception>
    [Obsolete("Use FrameAsync instead.")]
    public IWebDriver Frame(IWebElement frameElement)
    {
        return Task.Run(() => this.FrameAsync(frameElement)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Move to a frame element.
    /// </summary>
    /// <param name="frameElement">a previously found FRAME or IFRAME element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A WebDriver instance that is currently in use.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="frameElement"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="frameElement"/> cannot be converted to an <see cref="IWebDriverObjectReference"/>.</exception>
    public async Task<IWebDriver> FrameAsync(IWebElement frameElement, CancellationToken cancellationToken = default)
    {
        if (frameElement == null)
        {
            throw new ArgumentNullException(nameof(frameElement), "Frame element cannot be null");
        }

        IWebDriverObjectReference? elementReference = frameElement as IWebDriverObjectReference;
        if (elementReference == null)
        {
            if (frameElement is IWrapsElement elementWrapper)
            {
                elementReference = elementWrapper.WrappedElement as IWebDriverObjectReference;
            }
        }

        if (elementReference == null)
        {
            throw new ArgumentException($"{nameof(frameElement)} cannot be converted to {nameof(IWebDriverObjectReference)}", nameof(frameElement));
        }

        Dictionary<string, object> elementDictionary = elementReference.ToDictionary();

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("id", elementDictionary);
        await this.driver.ExecuteAsync(DriverCommand.SwitchToFrame, parameters, cancellationToken).ConfigureAwait(false);
        return this.driver;
    }

    /// <summary>
    /// Select the parent frame of the currently selected frame.
    /// </summary>
    /// <returns>An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    [Obsolete("Use ParentFrameAsync instead.")]
    public IWebDriver ParentFrame()
    {
        return Task.Run(() => this.ParentFrameAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Select the parent frame of the currently selected frame.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An <see cref="IWebDriver"/> instance focused on the specified frame.</returns>
    public async Task<IWebDriver> ParentFrameAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        await this.driver.ExecuteAsync(DriverCommand.SwitchToParentFrame, parameters, cancellationToken).ConfigureAwait(false);
        return this.driver;
    }

    /// <summary>
    /// Change to the Window by passing in the name
    /// </summary>
    /// <param name="windowHandleOrName">Window handle or name of the window that you wish to move to</param>
    /// <returns>A WebDriver instance that is currently in use</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="windowHandleOrName"/> is <see langword="null"/>.</exception>
    [Obsolete("Use WindowAsync instead.")]
    public IWebDriver Window(string windowHandleOrName)
    {
        return Task.Run(() => this.WindowAsync(windowHandleOrName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Change to the Window by passing in the name.
    /// </summary>
    /// <param name="windowHandleOrName">Window handle or name of the window that you wish to move to.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A WebDriver instance that is currently in use.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="windowHandleOrName"/> is <see langword="null"/>.</exception>
    public async Task<IWebDriver> WindowAsync(string windowHandleOrName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(windowHandleOrName);

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("handle", windowHandleOrName);
        try
        {
            await this.driver.ExecuteAsync(DriverCommand.SwitchToWindow, parameters, cancellationToken).ConfigureAwait(false);
            return this.driver;
        }
        catch (NoSuchWindowException)
        {
            // simulate search by name
            string? original = null;
            try
            {
                original = await this.driver.GetCurrentWindowHandleAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (NoSuchWindowException)
            {
            }

            foreach (string handle in await this.driver.GetWindowHandlesAsync(cancellationToken).ConfigureAwait(false))
            {
                await this.WindowAsync(handle, cancellationToken).ConfigureAwait(false);
                if (windowHandleOrName == (await this.driver.ExecuteScriptAsync("return window.name", [], cancellationToken).ConfigureAwait(false))!.ToString())
                {
                    return this.driver; // found by name
                }
            }

            if (original != null)
            {
                await this.WindowAsync(original, cancellationToken).ConfigureAwait(false);
            }

            throw;
        }
    }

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
    public IWebDriver NewWindow(WindowType typeHint)
    {
        return Task.Run(() => this.NewWindowAsync(typeHint)).GetAwaiter().GetResult();
    }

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
    public async Task<IWebDriver> NewWindowAsync(WindowType typeHint, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("type", typeHint.ToString().ToLowerInvariant());

        Response response = await this.driver.ExecuteAsync(DriverCommand.NewWindow, parameters, cancellationToken).ConfigureAwait(false);

        Dictionary<string, object> result = (Dictionary<string, object>)response.Value!;
        string newWindowHandle = result["handle"].ToString()!;
        await this.WindowAsync(newWindowHandle, cancellationToken).ConfigureAwait(false);

        return this.driver;
    }

    /// <summary>
    /// Change the active frame to the default
    /// </summary>
    /// <returns>Element of the default</returns>
    [Obsolete("Use DefaultContentAsync instead.")]
    public IWebDriver DefaultContent()
    {
        return Task.Run(() => this.DefaultContentAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Change the active frame to the default.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: Element of the default.</returns>
    public async Task<IWebDriver> DefaultContentAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("id", null);
        await this.driver.ExecuteAsync(DriverCommand.SwitchToFrame, parameters, cancellationToken).ConfigureAwait(false);
        return this.driver;
    }

    /// <summary>
    /// Finds the active element on the page and returns it
    /// </summary>
    /// <returns>Element that is active</returns>
    [Obsolete("Use ActiveElementAsync instead.")]
    public IWebElement ActiveElement()
    {
        return Task.Run(() => this.ActiveElementAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the active element on the page and returns it.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: Element that is active.</returns>
    public async Task<IWebElement> ActiveElementAsync(CancellationToken cancellationToken = default)
    {
        Response response = await this.driver.ExecuteAsync(DriverCommand.GetActiveElement, null, cancellationToken).ConfigureAwait(false);
        return this.driver.GetElementFromResponse(response)!;
    }

    /// <summary>
    /// Switches to the currently active modal dialog for this particular driver instance.
    /// </summary>
    /// <returns>A handle to the dialog.</returns>
    [Obsolete("Use AlertAsync instead.")]
    public IAlert Alert()
    {
        return Task.Run(() => this.AlertAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Switches to the currently active modal dialog for this particular driver instance.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A handle to the dialog.</returns>
    public async Task<IAlert> AlertAsync(CancellationToken cancellationToken = default)
    {
        // N.B. We only execute the GetAlertText command to be able to throw
        // a NoAlertPresentException if there is no alert found.
        await this.driver.ExecuteAsync(DriverCommand.GetAlertText, null, cancellationToken).ConfigureAwait(false);
        return new Alert(this.driver);
    }
}
