// <copyright file="WebElement.cs" company="Selenium Committers">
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
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using OpenQA.Selenium.Interactions.Internal;
using OpenQA.Selenium.Internal;

namespace OpenQA.Selenium;

/// <summary>
/// A base class representing an HTML element on a page.
/// </summary>
public class WebElement : IWebElement, IFindsElement, IWrapsDriver, ILocatable, ITakesScreenshot, IWebDriverObjectReference, IEquatable<IWebElement>
{
    /// <summary>
    /// The property name that represents a web element in the wire protocol.
    /// </summary>
    public const string ElementReferencePropertyName = "element-6066-11e4-a52e-4f735466cecf";

    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="WebElement"/> class.
    /// </summary>
    /// <param name="parentDriver">The <see cref="WebDriver"/> instance that is driving this element.</param>
    /// <param name="id">The ID value provided to identify the element.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="parentDriver"/> or <paramref name="id"/> are <see langword="null"/>.</exception>
    public WebElement(WebDriver parentDriver, string id)
    {
        ArgumentNullException.ThrowIfNull(parentDriver);
        ArgumentNullException.ThrowIfNull(id);
        this.driver = parentDriver;
        this.Id = id;
    }

    /// <summary>
    /// Gets the <see cref="IWebDriver"/> driving this element.
    /// </summary>
    public IWebDriver WrappedDriver => this.driver;

    /// <summary>
    /// Gets the tag name of this element.
    /// </summary>
    /// <remarks>
    /// The <see cref="TagName"/> property returns the tag name of the
    /// element, not the value of the name attribute. For example, it will return
    /// "input" for an element specified by the HTML markup &lt;input name="foo" /&gt;.
    /// </remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetTagNameAsync instead.")]
    public virtual string TagName => Task.Run(() => this.GetTagNameAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the innerText of this element, without any leading or trailing whitespace,
    /// and with other whitespace collapsed.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetTextAsync instead.")]
    public virtual string Text => Task.Run(() => this.GetTextAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a value indicating whether or not this element is enabled.
    /// </summary>
    /// <remarks>The <see cref="Enabled"/> property will generally
    /// return <see langword="true"/> for everything except explicitly disabled input elements.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use IsEnabledAsync instead.")]
    public virtual bool Enabled => Task.Run(() => this.IsEnabledAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a value indicating whether or not this element is selected.
    /// </summary>
    /// <remarks>This operation only applies to input elements such as checkboxes,
    /// options in a select element and radio buttons.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use IsSelectedAsync instead.")]
    public virtual bool Selected => Task.Run(() => this.IsSelectedAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a <see cref="Point"/> object containing the coordinates of the upper-left corner
    /// of this element relative to the upper-left corner of the page.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetLocationAsync instead.")]
    public virtual Point Location => Task.Run(() => this.GetLocationAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a <see cref="Size"/> object containing the height and width of this element.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetSizeAsync instead.")]
    public virtual Size Size => Task.Run(() => this.GetSizeAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a value indicating whether or not this element is displayed.
    /// </summary>
    /// <remarks>The <see cref="Displayed"/> property avoids the problem
    /// of having to parse an element's "style" attribute to determine
    /// visibility of an element.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use IsDisplayedAsync instead.")]
    public virtual bool Displayed => Task.Run(() => this.IsDisplayedAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the point where the element would be when scrolled into view.
    /// </summary>
    [Obsolete("Use GetLocationOnScreenOnceScrolledIntoViewAsync instead.")]
    public virtual Point LocationOnScreenOnceScrolledIntoView => Task.Run(() => this.GetLocationOnScreenOnceScrolledIntoViewAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the computed accessible label of this element.
    /// </summary>
    [Obsolete("Use GetComputedAccessibleLabelAsync instead.")]
    public virtual string ComputedAccessibleLabel => Task.Run(() => this.GetComputedAccessibleLabelAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the computed ARIA role for this element.
    /// </summary>
    [Obsolete("Use GetComputedAccessibleRoleAsync instead.")]
    public virtual string ComputedAccessibleRole => Task.Run(() => this.GetComputedAccessibleRoleAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the coordinates identifying the location of this element using
    /// various frames of reference.
    /// </summary>
    public virtual ICoordinates Coordinates => new ElementCoordinates(this);

    /// <summary>
    /// Gets the internal ID of the element.
    /// </summary>
    string IWebDriverObjectReference.ObjectReferenceId => this.Id;

    /// <summary>
    /// Gets the ID of the element.
    /// </summary>
    /// <remarks>This property is internal to the WebDriver instance, and is
    /// not intended to be used in your code. The element's ID has no meaning
    /// outside of internal WebDriver usage, so it would be improper to scope
    /// it as public. However, both subclasses of <see cref="WebElement"/>
    /// and the parent driver hosting the element have a need to access the
    /// internal element ID. Therefore, we have two properties returning the
    /// same value, one scoped as internal, the other as protected.</remarks>
    protected string Id { get; }

    /// <summary>
    /// Gets the tag name of this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// The <see cref="TagName"/> property returns the tag name of the
    /// element, not the value of the name attribute. For example, it will return
    /// "input" for an element specified by the HTML markup &lt;input name="foo" /&gt;.
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<string> GetTagNameAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementTagName, parameters, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets the innerText of this element, without any leading or trailing whitespace,
    /// and with other whitespace collapsed.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<string> GetTextAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementText, parameters, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets a value indicating whether or not this element is enabled.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>The <see cref="Enabled"/> property will generally
    /// return <see langword="true"/> for everything except explicitly disabled input elements.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<bool> IsEnabledAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.IsElementEnabled, parameters, cancellationToken).ConfigureAwait(false);

        return Convert.ToBoolean(commandResponse.Value);
    }

    /// <summary>
    /// Gets a value indicating whether or not this element is selected.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>This operation only applies to input elements such as checkboxes,
    /// options in a select element and radio buttons.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<bool> IsSelectedAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.IsElementSelected, parameters, cancellationToken).ConfigureAwait(false);

        return Convert.ToBoolean(commandResponse.Value);
    }

    /// <summary>
    /// Gets a <see cref="Point"/> object containing the coordinates of the upper-left corner
    /// of this element relative to the upper-left corner of the page.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<Point> GetLocationAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementRect, parameters, cancellationToken).ConfigureAwait(false);

        if (commandResponse.Value is not Dictionary<string, object?> rawPoint)
        {
            throw new WebDriverException($"GetElementRect command was successful, but response was not an object: {commandResponse.Value}");
        }

        int x = Convert.ToInt32(rawPoint["x"], CultureInfo.InvariantCulture);
        int y = Convert.ToInt32(rawPoint["y"], CultureInfo.InvariantCulture);
        return new Point(x, y);
    }

    /// <summary>
    /// Gets a <see cref="Size"/> object containing the height and width of this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<Size> GetSizeAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementRect, parameters, cancellationToken).ConfigureAwait(false);

        if (commandResponse.Value is not Dictionary<string, object?> rawSize)
        {
            throw new WebDriverException($"GetElementRect command was successful, but response was not an object: {commandResponse.Value}");
        }

        int width = Convert.ToInt32(rawSize["width"], CultureInfo.InvariantCulture);
        int height = Convert.ToInt32(rawSize["height"], CultureInfo.InvariantCulture);
        return new Size(width, height);
    }

    /// <summary>
    /// Gets a value indicating whether or not this element is displayed.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>The <see cref="Displayed"/> property avoids the problem
    /// of having to parse an element's "style" attribute to determine
    /// visibility of an element.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<bool> IsDisplayedAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        Response commandResponse;
        if (this.driver.UsesBiDi)
        {
            // The browser already has the script.
            parameters.Add("id", this.Id);
            commandResponse = await this.ExecuteAsync(DriverCommand.IsElementDisplayed, parameters, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            string atom = GetWrappedAtom("is_displayed", ResourceUtilities.IsDisplayedAtom);
            parameters.Add("script", atom);
            parameters.Add("args", new object[] { ((IWebDriverObjectReference)this).ToDictionary() });
            commandResponse = await this.ExecuteAsync(DriverCommand.ExecuteScript, parameters, cancellationToken).ConfigureAwait(false);
        }

        return Convert.ToBoolean(commandResponse.Value);
    }

    /// <summary>
    /// Gets the point where the element would be when scrolled into view.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public virtual async Task<Point> GetLocationOnScreenOnceScrolledIntoViewAsync(CancellationToken cancellationToken = default)
    {
        object scriptResponse = (await this.driver.ExecuteScriptAsync("var rect = arguments[0].getBoundingClientRect(); return {'x': rect.left, 'y': rect.top};", [this], cancellationToken).ConfigureAwait(false))!;

        Dictionary<string, object> rawLocation = (Dictionary<string, object>)scriptResponse;

        int x = Convert.ToInt32(rawLocation["x"], CultureInfo.InvariantCulture);
        int y = Convert.ToInt32(rawLocation["y"], CultureInfo.InvariantCulture);
        return new Point(x, y);
    }

    /// <summary>
    /// Gets the computed accessible label of this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public virtual async Task<string> GetComputedAccessibleLabelAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetComputedAccessibleLabel, parameters, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets the computed ARIA role for this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public virtual async Task<string> GetComputedAccessibleRoleAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetComputedAccessibleRole, parameters, cancellationToken).ConfigureAwait(false);

#nullable disable
        // TODO: Returning this as a string is incorrect. The W3C WebDriver Specification
        // needs to be updated to more thoroughly document the structure of what is returned
        // by this command. Once that is done, a type-safe class will be created, and will
        // be returned by this property.
        return commandResponse.Value.ToString();
#nullable enable
    }

    /// <summary>
    /// Clears the content of this element.
    /// </summary>
    /// <remarks>If this element is a text entry element, the <see cref="Clear"/>
    /// method will clear the value. It has no effect on other elements. Text entry elements
    /// are defined as elements with INPUT or TEXTAREA tags.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use ClearAsync instead.")]
    public virtual void Clear()
    {
        Task.Run(() => this.ClearAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Clears the content of this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>If this element is a text entry element, the <see cref="Clear"/>
    /// method will clear the value. It has no effect on other elements. Text entry elements
    /// are defined as elements with INPUT or TEXTAREA tags.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        await this.ExecuteAsync(DriverCommand.ClearElement, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Clicks this element.
    /// </summary>
    /// <remarks>
    /// Click this element. If the click causes a new page to load, the <see cref="Click"/>
    /// method will attempt to block until the page has loaded. After calling the
    /// <see cref="Click"/> method, you should discard all references to this
    /// element unless you know that the element and the page will still be present.
    /// Otherwise, any further operations performed on this element will have an undefined
    /// behavior.
    /// </remarks>
    /// <exception cref="InvalidElementStateException">Thrown when the target element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use ClickAsync instead.")]
    public virtual void Click()
    {
        Task.Run(() => this.ClickAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Clicks this element.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// Click this element. If the click causes a new page to load, the <see cref="Click"/>
    /// method will attempt to block until the page has loaded. After calling the
    /// <see cref="Click"/> method, you should discard all references to this
    /// element unless you know that the element and the page will still be present.
    /// Otherwise, any further operations performed on this element will have an undefined
    /// behavior.
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="InvalidElementStateException">Thrown when the target element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task ClickAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        await this.ExecuteAsync(DriverCommand.ClickElement, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first <see cref="IWebElement"/> using the given method.
    /// </summary>
    /// <param name="by">The locating mechanism to use.</param>
    /// <returns>The first matching <see cref="IWebElement"/> on the current context.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="by"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchElementException">If no element matches the criteria.</exception>
    [Obsolete("Use FindElementAsync instead.")]
    public virtual IWebElement FindElement(By by)
    {
        return Task.Run(() => this.FindElementAsync(by)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first <see cref="IWebElement"/> using the given method.
    /// </summary>
    /// <param name="by">The locating mechanism to use.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The first matching <see cref="IWebElement"/> on the current context.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="by"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchElementException">If no element matches the criteria.</exception>
    public virtual async Task<IWebElement> FindElementAsync(By by, CancellationToken cancellationToken = default)
    {
        if (by == null)
        {
            throw new ArgumentNullException(nameof(@by), "by cannot be null");
        }

        return await by.FindElementAsync(this, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a child element matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the element.</param>
    /// <param name="value">The value to use to search for the element.</param>
    /// <returns>The first <see cref="IWebElement"/> matching the given criteria.</returns>
    [Obsolete("Use FindElementAsync instead.")]
    public virtual IWebElement FindElement(string mechanism, string value)
    {
        return Task.Run(() => this.FindElementAsync(mechanism, value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a child element matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the element.</param>
    /// <param name="value">The value to use to search for the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The first <see cref="IWebElement"/> matching the given criteria.</returns>
    public virtual async Task<IWebElement> FindElementAsync(string mechanism, string value, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("using", mechanism);
        parameters.Add("value", value);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.FindChildElement, parameters, cancellationToken).ConfigureAwait(false);

        return this.driver.GetElementFromResponse(commandResponse)!;
    }

    /// <summary>
    /// Finds all <see cref="IWebElement">IWebElements</see> within the current context
    /// using the given mechanism.
    /// </summary>
    /// <param name="by">The locating mechanism to use.</param>
    /// <returns>A <see cref="ReadOnlyCollection{T}"/> of all <see cref="IWebElement">WebElements</see>
    /// matching the current criteria, or an empty list if nothing matches.</returns>
    [Obsolete("Use FindElementsAsync instead.")]
    public virtual ReadOnlyCollection<IWebElement> FindElements(By by)
    {
        return Task.Run(() => this.FindElementsAsync(by)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds all <see cref="IWebElement">IWebElements</see> within the current context
    /// using the given mechanism.
    /// </summary>
    /// <param name="by">The locating mechanism to use.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A <see cref="ReadOnlyCollection{T}"/> of all <see cref="IWebElement">WebElements</see>
    /// matching the current criteria, or an empty list if nothing matches.</returns>
    public virtual async Task<ReadOnlyCollection<IWebElement>> FindElementsAsync(By by, CancellationToken cancellationToken = default)
    {
        if (by == null)
        {
            throw new ArgumentNullException(nameof(@by), "by cannot be null");
        }

        return await by.FindElementsAsync(this, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds all child elements matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the elements.</param>
    /// <param name="value">The value to use to search for the elements.</param>
    /// <returns>A collection of all of the <see cref="IWebElement">IWebElements</see> matching the given criteria.</returns>
    [Obsolete("Use FindElementsAsync instead.")]
    public virtual ReadOnlyCollection<IWebElement> FindElements(string mechanism, string value)
    {
        return Task.Run(() => this.FindElementsAsync(mechanism, value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds all child elements matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the elements.</param>
    /// <param name="value">The value to use to search for the elements.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A collection of all of the <see cref="IWebElement">IWebElements</see> matching the given criteria.</returns>
    public virtual async Task<ReadOnlyCollection<IWebElement>> FindElementsAsync(string mechanism, string value, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("using", mechanism);
        parameters.Add("value", value);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.FindChildElements, parameters, cancellationToken).ConfigureAwait(false);

        return this.driver.GetElementsFromResponse(commandResponse);
    }

    /// <summary>
    /// Gets the value of the specified attribute or property for this element.
    /// </summary>
    /// <param name="attributeName">The name of the attribute or property.</param>
    /// <returns>The attribute's or property's current value. Returns a <see langword="null"/>
    /// if the value is not set.</returns>
    /// <remarks>The <see cref="GetAttribute"/> method will return the current value
    /// of the attribute or property, even if the value has been modified after the page
    /// has been loaded. Note that the value of the following attributes will be returned
    /// even if there is no explicit attribute on the element:
    /// <list type="table">
    /// <listheader>
    /// <term>Attribute name</term>
    /// <term>Value returned if not explicitly specified</term>
    /// <term>Valid element types</term>
    /// </listheader>
    /// <item>
    /// <description>checked</description>
    /// <description>checked</description>
    /// <description>Check Box</description>
    /// </item>
    /// <item>
    /// <description>selected</description>
    /// <description>selected</description>
    /// <description>Options in Select elements</description>
    /// </item>
    /// <item>
    /// <description>disabled</description>
    /// <description>disabled</description>
    /// <description>Input and other UI elements</description>
    /// </item>
    /// </list>
    /// The method looks both in declared attributes in the HTML markup of the page, and
    /// in the properties of the element as found when accessing the element's properties
    /// via JavaScript.
    /// </remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetAttributeAsync instead.")]
    public virtual string? GetAttribute(string attributeName)
    {
        return Task.Run(() => this.GetAttributeAsync(attributeName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the value of the specified attribute or property for this element.
    /// </summary>
    /// <param name="attributeName">The name of the attribute or property.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The attribute's or property's current value. Returns a <see langword="null"/>
    /// if the value is not set.</returns>
    /// <remarks>The <see cref="GetAttribute"/> method will return the current value
    /// of the attribute or property, even if the value has been modified after the page
    /// has been loaded. Note that the value of the following attributes will be returned
    /// even if there is no explicit attribute on the element:
    /// <list type="table">
    /// <listheader>
    /// <term>Attribute name</term>
    /// <term>Value returned if not explicitly specified</term>
    /// <term>Valid element types</term>
    /// </listheader>
    /// <item>
    /// <description>checked</description>
    /// <description>checked</description>
    /// <description>Check Box</description>
    /// </item>
    /// <item>
    /// <description>selected</description>
    /// <description>selected</description>
    /// <description>Options in Select elements</description>
    /// </item>
    /// <item>
    /// <description>disabled</description>
    /// <description>disabled</description>
    /// <description>Input and other UI elements</description>
    /// </item>
    /// </list>
    /// The method looks both in declared attributes in the HTML markup of the page, and
    /// in the properties of the element as found when accessing the element's properties
    /// via JavaScript.
    /// </remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<string?> GetAttributeAsync(string attributeName, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        string atom = GetWrappedAtom("get_attribute", ResourceUtilities.GetAttributeAtom);
        parameters.Add("script", atom);
        parameters.Add("args", new object[] { ((IWebDriverObjectReference)this).ToDictionary(), attributeName });

        Response commandResponse = await ExecuteAsync(DriverCommand.ExecuteScript, parameters, cancellationToken).ConfigureAwait(false);

        // Normalize string values of boolean results as lowercase.
        if (commandResponse.Value is bool b)
        {
            return b ? "true" : "false";
        }

        return commandResponse.Value?.ToString();
    }

    /// <summary>
    /// Gets the value of a declared HTML attribute of this element.
    /// </summary>
    /// <param name="attributeName">The name of the HTML attribute to get the value of.</param>
    /// <returns>The HTML attribute's current value. Returns a <see langword="null"/> if the
    /// value is not set or the declared attribute does not exist.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <remarks>
    /// As opposed to the <see cref="GetAttribute(string)"/> method, this method
    /// only returns attributes declared in the element's HTML markup. To access the value
    /// of an IDL property of the element, either use the <see cref="GetAttribute(string)"/>
    /// method or the <see cref="GetDomProperty(string)"/> method.
    /// </remarks>
    [Obsolete("Use GetDomAttributeAsync instead.")]
    public virtual string? GetDomAttribute(string attributeName)
    {
        return Task.Run(() => this.GetDomAttributeAsync(attributeName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the value of a declared HTML attribute of this element.
    /// </summary>
    /// <param name="attributeName">The name of the HTML attribute to get the value of.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The HTML attribute's current value. Returns a <see langword="null"/> if the
    /// value is not set or the declared attribute does not exist.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <remarks>
    /// As opposed to the <see cref="GetAttribute(string)"/> method, this method
    /// only returns attributes declared in the element's HTML markup. To access the value
    /// of an IDL property of the element, either use the <see cref="GetAttribute(string)"/>
    /// method or the <see cref="GetDomProperty(string)"/> method.
    /// </remarks>
    public virtual async Task<string?> GetDomAttributeAsync(string attributeName, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("name", attributeName);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementAttribute, parameters, cancellationToken).ConfigureAwait(false);

        return ScriptValueText.From(commandResponse.Value);
    }

    /// <summary>
    /// Gets the value of a JavaScript property of this element.
    /// </summary>
    /// <param name="propertyName">The name of the JavaScript property to get the value of.</param>
    /// <returns>The JavaScript property's current value. Returns a <see langword="null"/> if the
    /// value is not set or the property does not exist.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <remarks>
    /// The value is returned as text: booleans as <c>true</c> or <c>false</c>, numbers in the invariant culture,
    /// lists as <c>[a, b]</c> and objects as <c>{name=value, other=value}</c>, as the Java bindings write them.
    /// </remarks>
    [Obsolete("Use GetDomPropertyAsync instead.")]
    public virtual string? GetDomProperty(string propertyName)
    {
        return Task.Run(() => this.GetDomPropertyAsync(propertyName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the value of a JavaScript property of this element.
    /// </summary>
    /// <param name="propertyName">The name of the JavaScript property to get the value of.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The JavaScript property's current value. Returns a <see langword="null"/> if the
    /// value is not set or the property does not exist.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <remarks>
    /// The value is returned as text: booleans as <c>true</c> or <c>false</c>, numbers in the invariant culture,
    /// lists as <c>[a, b]</c> and objects as <c>{name=value, other=value}</c>, as the Java bindings write them.
    /// </remarks>
    public virtual async Task<string?> GetDomPropertyAsync(string propertyName, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("name", propertyName);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementProperty, parameters, cancellationToken).ConfigureAwait(false);

        return ScriptValueText.From(commandResponse.Value);
    }

    /// <summary>
    /// Gets the representation of an element's shadow root for accessing the shadow DOM of a web component.
    /// </summary>
    /// <returns>A shadow root representation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <exception cref="NoSuchShadowRootException">Thrown when this element does not have a shadow root.</exception>
    [Obsolete("Use GetShadowRootAsync instead.")]
    public virtual ISearchContext GetShadowRoot()
    {
        return Task.Run(() => this.GetShadowRootAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the representation of an element's shadow root for accessing the shadow DOM of a web component.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A shadow root representation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <exception cref="NoSuchShadowRootException">Thrown when this element does not have a shadow root.</exception>
    public virtual async Task<ISearchContext> GetShadowRootAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementShadowRoot, parameters, cancellationToken).ConfigureAwait(false);
        if (commandResponse.Value is not Dictionary<string, object?> shadowRootDictionary)
        {
            throw new WebDriverException("Get shadow root command succeeded, but response value does not represent a shadow root.");
        }

        if (!ShadowRoot.TryCreate(this.driver, shadowRootDictionary, out ShadowRoot? shadowRoot))
        {
            throw new WebDriverException("Get shadow root command succeeded, but response value does not have a shadow root key value.");
        }

        return shadowRoot;
    }

    /// <summary>
    /// Gets the value of a CSS property of this element.
    /// </summary>
    /// <param name="propertyName">The name of the CSS property to get the value of.</param>
    /// <returns>The value of the specified CSS property.</returns>
    /// <remarks>The value returned by the <see cref="GetCssValue"/>
    /// method is likely to be unpredictable in a cross-browser environment.
    /// Color values should be returned as hex strings. For example, a
    /// "background-color" property set as "green" in the HTML source, will
    /// return "#008000" for its value.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use GetCssValueAsync instead.")]
    public virtual string GetCssValue(string propertyName)
    {
        return Task.Run(() => this.GetCssValueAsync(propertyName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the value of a CSS property of this element.
    /// </summary>
    /// <param name="propertyName">The name of the CSS property to get the value of.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value of the specified CSS property.</returns>
    /// <remarks>The value returned by the <see cref="GetCssValue"/>
    /// method is likely to be unpredictable in a cross-browser environment.
    /// Color values should be returned as hex strings. For example, a
    /// "background-color" property set as "green" in the HTML source, will
    /// return "#008000" for its value.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task<string> GetCssValueAsync(string propertyName, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("name", propertyName);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetElementValueOfCssProperty, parameters, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets a <see cref="Screenshot"/> object representing the image of this element on the screen.
    /// </summary>
    /// <returns>A <see cref="Screenshot"/> object containing the image.</returns>
    [Obsolete("Use GetScreenshotAsync instead.")]
    public virtual Screenshot GetScreenshot()
    {
        return Task.Run(() => this.GetScreenshotAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets a <see cref="Screenshot"/> object representing the image of this element on the screen.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A <see cref="Screenshot"/> object containing the image.</returns>
    public virtual async Task<Screenshot> GetScreenshotAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);

        // Get the screenshot as base64.
        Response screenshotResponse = await this.ExecuteAsync(DriverCommand.ElementScreenshot, parameters, cancellationToken).ConfigureAwait(false);

        screenshotResponse.EnsureValueIsNotNull();
        string base64 = screenshotResponse.Value.ToString()!;

        // ... and convert it.
        return new Screenshot(base64);
    }

    /// <summary>
    /// Simulates typing text into the element.
    /// </summary>
    /// <param name="text">The text to type into the element.</param>
    /// <remarks>The text to be typed may include special characters like arrow keys,
    /// backspaces, function keys, and so on. Valid special keys are defined in
    /// <see cref="Keys"/>.</remarks>
    /// <seealso cref="Keys"/>
    /// <exception cref="InvalidElementStateException">Thrown when the target element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    [Obsolete("Use SendKeysAsync instead.")]
    public virtual void SendKeys(string text)
    {
        Task.Run(() => this.SendKeysAsync(text)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Simulates typing text into the element.
    /// </summary>
    /// <param name="text">The text to type into the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>The text to be typed may include special characters like arrow keys,
    /// backspaces, function keys, and so on. Valid special keys are defined in
    /// <see cref="Keys"/>.</remarks>
    /// <seealso cref="Keys"/>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="InvalidElementStateException">Thrown when the target element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    public virtual async Task SendKeysAsync(string text, CancellationToken cancellationToken = default)
    {
        if (text == null)
        {
            throw new ArgumentNullException(nameof(text), "text cannot be null");
        }

        var fileNames = text.Split('\n');
        if (fileNames.All(this.driver.FileDetector.IsFile))
        {
            var uploadResults = new List<string>();
            foreach (var fileName in fileNames)
            {
                uploadResults.Add(await this.UploadFileAsync(fileName, cancellationToken).ConfigureAwait(false));
            }
            text = string.Join("\n", uploadResults);
        }

        // N.B. The Java remote server expects a CharSequence as the value input to
        // SendKeys. In JSON, these are serialized as an array of strings, with a
        // single character to each element of the array. Thus, we must use ToCharArray()
        // to get the same effect.
        // TODO: Remove either "keysToSend" or "value" property, whichever is not the
        // appropriate one for spec compliance.
        Dictionary<string, object> parameters = new Dictionary<string, object>();
        parameters.Add("id", this.Id);
        parameters.Add("text", text);
        parameters.Add("value", text.ToCharArray());

        await this.ExecuteAsync(DriverCommand.SendKeysToElement, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Submits this element to the web server.
    /// </summary>
    /// <remarks>If this current element is a form, or an element within a form,
    /// then this will be submitted to the web server. If this causes the current
    /// page to change, then this method will attempt to block until the new page
    /// is loaded.</remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <exception cref="UnsupportedOperationException">Thrown when the element is not inside a form.</exception>
    [Obsolete("Use SubmitAsync instead.")]
    public virtual void Submit()
    {
        Task.Run(() => this.SubmitAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Submits this element to the web server.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>If this current element is a form, or an element within a form,
    /// then this will be submitted to the web server. If this causes the current
    /// page to change, then this method will attempt to block until the new page
    /// is loaded.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="StaleElementReferenceException">Thrown when the target element is no longer valid in the document DOM.</exception>
    /// <exception cref="UnsupportedOperationException">Thrown when the element is not inside a form.</exception>
    public virtual async Task SubmitAsync(CancellationToken cancellationToken = default)
    {
        string? elementType = await this.GetAttributeAsync("type", cancellationToken).ConfigureAwait(false);
        if (elementType != null && elementType == "submit")
        {
            await this.ClickAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            string script = "/* submitForm */var form = arguments[0];\n" +
                            "while (form.nodeName != \"FORM\" && form.parentNode) {\n" +
                            "  form = form.parentNode;\n" +
                            "}\n" +
                            "if (!form) { throw Error('Unable to find containing form element'); }\n" +
                            "if (!form.ownerDocument) { throw Error('Unable to find owning document'); }\n" +
                            "var e = form.ownerDocument.createEvent('Event');\n" +
                            "e.initEvent('submit', true, true);\n" +
                            "if (form.dispatchEvent(e)) { HTMLFormElement.prototype.submit.call(form) }\n";

            try
            {
                await this.driver.ExecuteScriptAsync(script, [this], cancellationToken).ConfigureAwait(false);
            }
            catch (JavaScriptException ex)
            {
                // The script fails when it climbs past the document without finding a form.
                throw new UnsupportedOperationException("To submit an element, it must be nested inside a form element", ex);
            }
        }
    }

    /// <summary>
    /// Returns a string that represents the current <see cref="WebElement"/>.
    /// </summary>
    /// <returns>A string that represents the current <see cref="WebElement"/>.</returns>
    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture, "Element (id = {0})", this.Id);
    }

    /// <summary>
    /// Method to get the hash code of the element
    /// </summary>
    /// <returns>Integer of the hash code for the element</returns>
    public override int GetHashCode()
    {
        return this.Id.GetHashCode();
    }

    /// <summary>
    /// Indicates whether the current <see cref="WebElement"/> is equal to another object.
    /// </summary>
    /// <param name="obj">An object to compare with this <see cref="WebElement"/>.</param>
    /// <returns><see langword="true"/> if the current <see cref="WebElement"/> is equal to the other parameter; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj)
    {
        return Equals(obj as IWebElement);
    }

    /// <summary>
    /// Indicates whether the current <see cref="WebElement"/> is equal to another <see cref="IWebElement"/>.
    /// </summary>
    /// <param name="other">An <see cref="IWebElement"/> to compare with this <see cref="WebElement"/>.</param>
    /// <returns><see langword="true"/> if the current <see cref="WebElement"/> is equal to the <paramref name="other"/> parameter; otherwise, <see langword="false"/>.</returns>
    /// <remarks>This method only returns <see langword="true"/> if <paramref name="other"/> is or wraps a <see cref="WebElement"/>.</remarks>
    public bool Equals(IWebElement? other)
    {
        if (other is IWrapsElement objAsWrapsElement)
        {
            other = objAsWrapsElement.WrappedElement;
        }

        if (other is not WebElement otherAsElement)
        {
            return false;
        }

        if (this.Id == otherAsElement.Id)
        {
            // For drivers that implement ID equality, we can check for equal IDs
            // here, and expect them to be equal. There is a potential danger here
            // where two different elements are assigned the same ID.
            return true;
        }

        return false;
    }

    Dictionary<string, object> IWebDriverObjectReference.ToDictionary()
    {
        Dictionary<string, object> elementDictionary = new Dictionary<string, object>();
        elementDictionary.Add(ElementReferencePropertyName, this.Id);
        return elementDictionary;
    }

    /// <summary>
    /// Executes a command on this element using the specified parameters.
    /// </summary>
    /// <param name="commandToExecute">The <see cref="DriverCommand"/> to execute against this element.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing names and values of the parameters for the command.</param>
    /// <returns>The <see cref="Response"/> object containing the result of the command execution.</returns>
    [Obsolete("Use ExecuteAsync instead.")]
    protected virtual Response Execute(string commandToExecute, Dictionary<string,
#nullable disable
        object
#nullable enable
            >? parameters)
    {
        return Task.Run(() => this.ExecuteAsync(commandToExecute, parameters)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes a command on this element using the specified parameters.
    /// </summary>
    /// <param name="commandToExecute">The <see cref="DriverCommand"/> to execute against this element.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing names and values of the parameters for the command.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The <see cref="Response"/> object containing the result of the command execution.</returns>
    protected virtual async Task<Response> ExecuteAsync(string commandToExecute, Dictionary<string,
#nullable disable
        object
#nullable enable
            >? parameters, CancellationToken cancellationToken = default)
    {
        return await this.driver.ExecuteAsync(commandToExecute, parameters, cancellationToken).ConfigureAwait(false);
    }

    private static string GetWrappedAtom(string name, string content)
    {
        return string.Format(CultureInfo.InvariantCulture, "/* {0} */return ({1}).apply(null, arguments);", name, content);
    }

    private async Task<string> UploadFileAsync(string localFile, CancellationToken cancellationToken = default)
    {
        string base64zip;
        try
        {
            using (MemoryStream fileUploadMemoryStream = new MemoryStream())
            {
                using (ZipArchive zipArchive = new ZipArchive(fileUploadMemoryStream, ZipArchiveMode.Create))
                {
                    string fileName = Path.GetFileName(localFile);
                    zipArchive.CreateEntryFromFile(localFile, fileName);
                }
                base64zip = Convert.ToBase64String(fileUploadMemoryStream.ToArray());
            }

            Dictionary<string, object> parameters = new Dictionary<string, object>();
            parameters.Add("file", base64zip);
            Response response = await this.ExecuteAsync(DriverCommand.UploadFile, parameters, cancellationToken).ConfigureAwait(false);

            response.EnsureValueIsNotNull();
            return response.Value.ToString()!;
        }
        catch (IOException e)
        {
            throw new WebDriverException("Cannot upload " + localFile, e);
        }
    }
}
