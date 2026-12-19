// <copyright file="Timeouts.cs" company="Selenium Committers">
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

using System.Globalization;

namespace OpenQA.Selenium;

/// <summary>
/// Defines the interface through which the user can define timeouts.
/// </summary>
internal class Timeouts : ITimeouts
{
    private const string ImplicitTimeoutName = "implicit";
    private const string AsyncScriptTimeoutName = "script";
    private const string PageLoadTimeoutName = "pageLoad";
    private const string LegacyPageLoadTimeoutName = "page load";

    private static readonly TimeSpan DefaultImplicitWaitTimeout = TimeSpan.FromSeconds(0);
    private static readonly TimeSpan DefaultAsyncScriptTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DefaultPageLoadTimeout = TimeSpan.FromSeconds(300);

    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="Timeouts"/> class
    /// </summary>
    /// <param name="driver">The driver that is currently in use</param>
    public Timeouts(WebDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        this.driver = driver;
    }

    /// <summary>
    /// Gets or sets the implicit wait timeout, which is the  amount of time the
    /// driver should wait when searching for an element if it is not immediately
    /// present.
    /// </summary>
    /// <remarks>
    /// When searching for a single element, the driver should poll the page
    /// until the element has been found, or this timeout expires before throwing
    /// a <see cref="NoSuchElementException"/>. When searching for multiple elements,
    /// the driver should poll the page until at least one element has been found
    /// or this timeout has expired.
    /// <para>
    /// Increasing the implicit wait timeout should be used judiciously as it
    /// will have an adverse effect on test run time, especially when used with
    /// slower location strategies like XPath.
    /// </para>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ImplicitWaitTimeout"/> option.
    /// </para>
    /// </remarks>
    [Obsolete("Use GetImplicitWaitAsync or SetImplicitWaitAsync instead.")]
    public TimeSpan ImplicitWait
    {
        get => Task.Run(() => this.GetImplicitWaitAsync()).GetAwaiter().GetResult();
        set => Task.Run(() => this.SetImplicitWaitAsync(value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets or sets the asynchronous script timeout, which is the amount
    /// of time the driver should wait when executing JavaScript asynchronously.
    /// This timeout only affects the <see cref="IJavaScriptExecutor.ExecuteAsyncScript(string, object[])"/>
    /// method.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ScriptTimeout"/> option.
    /// </para>
    /// </remarks>
    [Obsolete("Use GetAsynchronousJavaScriptAsync or SetAsynchronousJavaScriptAsync instead.")]
    public TimeSpan AsynchronousJavaScript
    {
        get => Task.Run(() => this.GetAsynchronousJavaScriptAsync()).GetAwaiter().GetResult();
        set => Task.Run(() => this.SetAsynchronousJavaScriptAsync(value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets or sets the page load timeout, which is the amount of time the driver
    /// should wait for a page to load when setting the <see cref="IWebDriver.Url"/>
    /// property.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.PageLoadTimeout"/> option.
    /// </para>
    /// </remarks>
    [Obsolete("Use GetPageLoadAsync or SetPageLoadAsync instead.")]
    public TimeSpan PageLoad
    {
        get => Task.Run(() => this.GetPageLoadAsync()).GetAwaiter().GetResult();
        set => Task.Run(() => this.SetPageLoadAsync(value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the implicit wait timeout, which is the  amount of time the
    /// driver should wait when searching for an element if it is not immediately
    /// present.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// When searching for a single element, the driver should poll the page
    /// until the element has been found, or this timeout expires before throwing
    /// a <see cref="NoSuchElementException"/>. When searching for multiple elements,
    /// the driver should poll the page until at least one element has been found
    /// or this timeout has expired.
    /// <para>
    /// Increasing the implicit wait timeout should be used judiciously as it
    /// will have an adverse effect on test run time, especially when used with
    /// slower location strategies like XPath.
    /// </para>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ImplicitWaitTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TimeSpan> GetImplicitWaitAsync(CancellationToken cancellationToken = default)
    {
        return await this.ExecuteGetTimeoutAsync(ImplicitTimeoutName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the implicit wait timeout, which is the  amount of time the
    /// driver should wait when searching for an element if it is not immediately
    /// present.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// When searching for a single element, the driver should poll the page
    /// until the element has been found, or this timeout expires before throwing
    /// a <see cref="NoSuchElementException"/>. When searching for multiple elements,
    /// the driver should poll the page until at least one element has been found
    /// or this timeout has expired.
    /// <para>
    /// Increasing the implicit wait timeout should be used judiciously as it
    /// will have an adverse effect on test run time, especially when used with
    /// slower location strategies like XPath.
    /// </para>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ImplicitWaitTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task SetImplicitWaitAsync(TimeSpan value, CancellationToken cancellationToken = default)
    {
        await this.ExecuteSetTimeoutAsync(ImplicitTimeoutName, value, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the asynchronous script timeout, which is the amount
    /// of time the driver should wait when executing JavaScript asynchronously.
    /// This timeout only affects the <see cref="IJavaScriptExecutor.ExecuteAsyncScript(string, object[])"/>
    /// method.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ScriptTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TimeSpan> GetAsynchronousJavaScriptAsync(CancellationToken cancellationToken = default)
    {
        return await this.ExecuteGetTimeoutAsync(AsyncScriptTimeoutName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the asynchronous script timeout, which is the amount
    /// of time the driver should wait when executing JavaScript asynchronously.
    /// This timeout only affects the <see cref="IJavaScriptExecutor.ExecuteAsyncScript(string, object[])"/>
    /// method.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.ScriptTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task SetAsynchronousJavaScriptAsync(TimeSpan value, CancellationToken cancellationToken = default)
    {
        await this.ExecuteSetTimeoutAsync(AsyncScriptTimeoutName, value, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the page load timeout, which is the amount of time the driver
    /// should wait for a page to load when setting the <see cref="IWebDriver.Url"/>
    /// property.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.PageLoadTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<TimeSpan> GetPageLoadAsync(CancellationToken cancellationToken = default)
    {
        return await this.ExecuteGetTimeoutAsync(PageLoadTimeoutName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the page load timeout, which is the amount of time the driver
    /// should wait for a page to load when setting the <see cref="IWebDriver.Url"/>
    /// property.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>
    /// <para>
    /// Also can be managed via driver <see cref="DriverOptions.PageLoadTimeout"/> option.
    /// </para>
    /// </remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task SetPageLoadAsync(TimeSpan value, CancellationToken cancellationToken = default)
    {
        await this.ExecuteSetTimeoutAsync(PageLoadTimeoutName, value, cancellationToken).ConfigureAwait(false);
    }

    private async Task<TimeSpan> ExecuteGetTimeoutAsync(string timeoutType, CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.driver.ExecuteAsync(DriverCommand.GetTimeouts, null, cancellationToken).ConfigureAwait(false);

        Dictionary<string, object?> responseValue = (Dictionary<string, object?>)commandResponse.Value!;
        if (!responseValue.TryGetValue(timeoutType, out object? timeout))
        {
            throw new WebDriverException("Specified timeout type not defined");
        }

        return TimeSpan.FromMilliseconds(Convert.ToDouble(timeout, CultureInfo.InvariantCulture));
    }

    private async Task ExecuteSetTimeoutAsync(string timeoutType, TimeSpan timeToWait, CancellationToken cancellationToken = default)
    {
        double milliseconds = timeToWait.TotalMilliseconds;
        if (timeToWait == TimeSpan.MinValue)
        {
            if (timeoutType == ImplicitTimeoutName)
            {
                milliseconds = DefaultImplicitWaitTimeout.TotalMilliseconds;
            }
            else if (timeoutType == AsyncScriptTimeoutName)
            {
                milliseconds = DefaultAsyncScriptTimeout.TotalMilliseconds;
            }
            else
            {
                milliseconds = DefaultPageLoadTimeout.TotalMilliseconds;
            }
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add(timeoutType, Convert.ToInt64(milliseconds));

        await this.driver.ExecuteAsync(DriverCommand.SetTimeouts, parameters, cancellationToken).ConfigureAwait(false);
    }
}
