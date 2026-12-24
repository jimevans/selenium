// <copyright file="WebDriver.cs" company="Selenium Committers">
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
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.FederatedCredentialManagement;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Internal;
using OpenQA.Selenium.VirtualAuth;

namespace OpenQA.Selenium;

/// <summary>
/// A base class representing a driver for a web browser.
/// </summary>
public class WebDriver : IWebDriver, ISearchContext, IJavaScriptExecutor, IFindsElement, ITakesScreenshot, ISupportsPrint, IActionExecutor, IAllowsFileDetection, IHasCapabilities, IHasCommandExecutor, IHasSessionId, ICustomDriverCommandExecutor, IHasVirtualAuthenticator, IHasWebExtensions, IHasNetwork, ITakesFullPageScreenshot, IHasPermissions, IHasScript, IHasFederatedCredentialManagement, IHasAlerts
{
    /// <summary>
    /// The default command timeout for HTTP requests in a RemoteWebDriver instance.
    /// </summary>
    protected static readonly TimeSpan DefaultCommandTimeout = TimeSpan.FromSeconds(60);
    private IFileDetector fileDetector = new DefaultFileDetector();
    private NetworkManager? network;
    private FederatedCredentialManagementManager? federatedCredentialManagement;
    private ScriptManager? script;
    private AlertManager? alerts;
    private WebElementFactory elementFactory;

    private readonly List<string> registeredCommands = new List<string>();

    /// <summary>
    /// Initializes a new instance of the <see cref="WebDriver"/> class.
    /// </summary>
    /// <param name="executor">The <see cref="ICommandExecutor"/> object used to execute commands.</param>
    /// <param name="capabilities">The <see cref="ICapabilities"/> object used to configure the driver session.</param>
    protected WebDriver(ICommandExecutor executor, ICapabilities capabilities)
        : this(executor)
    {
        Task.Run(() => this.InitializeSessionAsync(capabilities, CancellationToken.None)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WebDriver"/> class without starting a session.
    /// </summary>
    /// <param name="executor">The <see cref="ICommandExecutor"/> object used to execute commands.</param>
    /// <remarks>
    /// The instance cannot be used until <see cref="InitializeSessionAsync"/> has completed. Static factory methods use
    /// this constructor, because a constructor cannot wait for a session without blocking.
    /// </remarks>
    protected WebDriver(ICommandExecutor executor)
    {
        this.CommandExecutor = executor;
        this.elementFactory = new WebElementFactory(this);
        this.registeredCommands.AddRange(DriverCommand.KnownCommands);

        if (this is ISupportsLogs)
        {
            // Only add the legacy log commands if the driver supports
            // retrieving the logs via the extension end points.
            this.RegisterDriverCommand(DriverCommand.GetAvailableLogTypes, new HttpCommandInfo(HttpCommandInfo.GetCommand, "/session/{sessionId}/se/log/types"), true);
            this.RegisterDriverCommand(DriverCommand.GetLog, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/se/log"), true);
        }
    }

    /// <summary>
    /// Gets the <see cref="ICommandExecutor"/> which executes commands for this driver.
    /// </summary>
    public ICommandExecutor CommandExecutor { get; }

    /// <summary>
    /// Gets the <see cref="ICapabilities"/> that the driver session was created with, which may be different from those requested.
    /// </summary>
    public ICapabilities Capabilities { get; private set; } = null!;

    /// <summary>
    /// Gets or sets the URL the browser is currently displaying.
    /// </summary>
    /// <seealso cref="IWebDriver.Url"/>
    /// <seealso cref="INavigation.GoToUrl(string)"/>
    /// <seealso cref="INavigation.GoToUrl(System.Uri)"/>
    [Obsolete("Use GetUrlAsync or Navigate().GoToUrlAsync instead.")]
    public string Url
    {
        get => Task.Run(() => this.GetUrlAsync()).GetAwaiter().GetResult();
        set => Task.Run(() => this.Navigate().GoToUrlAsync(value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the title of the current browser window.
    /// </summary>
    [Obsolete("Use GetTitleAsync instead.")]
    public string Title => Task.Run(() => this.GetTitleAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the source of the page last loaded by the browser.
    /// </summary>
    [Obsolete("Use GetPageSourceAsync instead.")]
    public string PageSource => Task.Run(() => this.GetPageSourceAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the current window handle, which is an opaque handle to this
    /// window that uniquely identifies it within this driver instance.
    /// </summary>
    [Obsolete("Use GetCurrentWindowHandleAsync instead.")]
    public string CurrentWindowHandle => Task.Run(() => this.GetCurrentWindowHandleAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the window handles of open browser windows.
    /// </summary>
    [Obsolete("Use GetWindowHandlesAsync instead.")]
    public ReadOnlyCollection<string> WindowHandles => Task.Run(() => this.GetWindowHandlesAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets a value indicating whether this object is a valid action executor.
    /// </summary>
    public bool IsActionExecutor => true;

    /// <summary>
    /// Gets the <see cref="Selenium.SessionId"/> for the current session of this driver.
    /// </summary>
    public SessionId SessionId { get; private set; } = null!;

    /// <summary>
    /// Gets or sets the <see cref="IFileDetector"/> responsible for detecting
    /// sequences of keystrokes representing file paths and names.
    /// </summary>
    /// <exception cref="ArgumentNullException">If value is set to <see langword="null"/>.</exception>
    public virtual IFileDetector FileDetector
    {
        get => this.fileDetector;
        set => this.fileDetector = value ?? throw new ArgumentNullException(nameof(value), "FileDetector cannot be null");
    }

    /// <summary>
    /// Gets the cached virtual authenticator ID, or <see langword="null"/> if no authenticator ID is set.
    /// </summary>
    public string? AuthenticatorId { get; private set; }

    /// <inheritdoc/>
    public INetwork Network => this.network ??= new NetworkManager(this);

    /// <summary>
    /// Gets the commands for the dialogs of the Federated Credential Management API (FedCM). Browsers offer these only
    /// over classic WebDriver, so they use HTTP even in a WebDriver BiDi session.
    /// </summary>
    public IFederatedCredentialManagement FederatedCredentialManagement => this.federatedCredentialManagement ??= new FederatedCredentialManagementManager(this);

    /// <inheritdoc/>
    public IScript Script => this.script ??= new ScriptManager(this);

    /// <inheritdoc/>
    public IAlerts Alerts => this.alerts ??= new AlertManager(this);

    /// <summary>
    /// Gets a value indicating whether the session uses WebDriver BiDi.
    /// </summary>
    internal bool UsesBiDi => this.CommandExecutor is BiDi.BiDiCommandExecutor { Connection: not null };

    /// <summary>
    /// Creates an element from its ID.
    /// </summary>
    /// <param name="id">The ID.</param>
    /// <returns>The element.</returns>
    internal IWebElement CreateElement(string id)
    {
        return this.ElementFactory.CreateElement(new() { [WebElement.ElementReferencePropertyName] = id });
    }

    /// <summary>
    /// Gets or sets the factory object used to create instances of <see cref="WebElement"/>
    /// or its subclasses.
    /// </summary>
    /// <exception cref="ArgumentNullException">If value is set to <see langword="null"/>.</exception>
    protected WebElementFactory ElementFactory
    {
        get => this.elementFactory;
        set => this.elementFactory = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Closes the Browser
    /// </summary>
    [Obsolete("Use CloseAsync instead.")]
    public void Close()
    {
        Task.Run(() => this.CloseAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Closes the Browser.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        await this.ExecuteAsync(DriverCommand.Close, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Dispose the WebDriver Instance
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Asynchronously disposes the WebDriver Instance
    /// </summary>
    /// <returns>A task representing the asynchronous dispose operation.</returns>
    public async ValueTask DisposeAsync()
    {
        await this.DisposeAsyncCore().ConfigureAwait(false);
        this.Dispose(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Executes JavaScript "asynchronously" in the context of the currently selected frame or window,
    /// executing the callback function specified as the last argument in the list of arguments.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>The value returned by the script.</returns>
    [Obsolete("Use ExecuteAsyncScriptAsync instead.")]
    public object? ExecuteAsyncScript([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[]? args)
    {
        return Task.Run(() => this.ExecuteAsyncScriptAsync(script, args)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes JavaScript "asynchronously" in the context of the currently selected frame or window,
    /// executing the callback function specified as the last argument in the list of arguments.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    public Task<object?> ExecuteAsyncScriptAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[]? args)
    {
        return this.ExecuteAsyncScriptAsync(script, args, CancellationToken.None);
    }

    /// <summary>
    /// Executes JavaScript "asynchronously" in the context of the currently selected frame or window,
    /// executing the callback function specified as the last argument in the list of arguments.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    public async Task<object?> ExecuteAsyncScriptAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, object?[]? args, CancellationToken cancellationToken)
    {
        return await this.ExecuteScriptCommandAsync(script, DriverCommand.ExecuteAsyncScript, args, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>The value returned by the script.</returns>
    [Obsolete("Use ExecuteScriptAsync instead.")]
    public object? ExecuteScript([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[]? args)
    {
        return Task.Run(() => this.ExecuteScriptAsync(script, args)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    public Task<object?> ExecuteScriptAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[]? args)
    {
        return this.ExecuteScriptAsync(script, args, CancellationToken.None);
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    public async Task<object?> ExecuteScriptAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, object?[]? args, CancellationToken cancellationToken)
    {
        return await this.ExecuteScriptCommandAsync(script, DriverCommand.ExecuteScript, args, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window
    /// </summary>
    /// <param name="script">A <see cref="PinnedScript"/> object containing the JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>The value returned by the script.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script" /> is <see langword="null"/>.</exception>
    [Obsolete("Use ExecuteScriptAsync instead.")]
    public object? ExecuteScript(PinnedScript script, params object?[]? args)
    {
        return Task.Run(() => this.ExecuteScriptAsync(script, args)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window.
    /// </summary>
    /// <param name="script">A <see cref="PinnedScript"/> object containing the JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script" /> is <see langword="null"/>.</exception>
    public Task<object?> ExecuteScriptAsync(PinnedScript script, params object?[]? args)
    {
        return this.ExecuteScriptAsync(script, args, CancellationToken.None);
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window.
    /// </summary>
    /// <param name="script">A <see cref="PinnedScript"/> object containing the JavaScript code to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script" /> is <see langword="null"/>.</exception>
    public async Task<object?> ExecuteScriptAsync(PinnedScript script, object?[]? args, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(script);
        if (script.Sandbox is not null)
        {
            throw new ArgumentException("The script was pinned in a sandbox, which Execute Script cannot reach. Run it with Script.ExecuteAsync instead.", nameof(script));
        }

        return await this.ExecuteScriptAsync(script.MakeExecutionScript(), args, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first element in the page that matches the <see cref="By"/> object
    /// </summary>
    /// <param name="by">By mechanism to find the object</param>
    /// <returns>IWebElement object so that you can interact with that object</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="by" /> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// IWebDriver driver = new InternetExplorerDriver();
    /// IWebElement elem = driver.FindElement(By.Name("q"));
    /// </code>
    /// </example>
    [Obsolete("Use FindElementAsync instead.")]
    public IWebElement FindElement(By by)
    {
        return Task.Run(() => this.FindElementAsync(by)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first element in the page that matches the <see cref="By"/> object.
    /// </summary>
    /// <param name="by">By mechanism to find the object.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact with that object.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="by" /> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// IWebDriver driver = new InternetExplorerDriver();
    /// IWebElement elem = driver.FindElement(By.Name("q"));
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementAsync(By by, CancellationToken cancellationToken = default)
    {
        if (by == null)
        {
            throw new ArgumentNullException(nameof(@by), "by cannot be null");
        }

        return await by.FindElementAsync(this, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds an element matching the given mechanism and value.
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
    /// Finds an element matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the element.</param>
    /// <param name="value">The value to use to search for the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The first <see cref="IWebElement"/> matching the given criteria.</returns>
    public virtual async Task<IWebElement> FindElementAsync(string mechanism, string value, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("using", mechanism);
        parameters.Add("value", value);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.FindElement, parameters, cancellationToken).ConfigureAwait(false);

        return this.GetElementFromResponse(commandResponse)!;
    }

    /// <summary>
    /// Finds the elements on the page by using the <see cref="By"/> object and returns a ReadOnlyCollection of the Elements on the page
    /// </summary>
    /// <param name="by">By mechanism to find the element</param>
    /// <returns>ReadOnlyCollection of IWebElement</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new InternetExplorerDriver();
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> classList = driver.FindElements(By.ClassName("class"));
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElements(By by)
    {
        return Task.Run(() => this.FindElementsAsync(by)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the elements on the page by using the <see cref="By"/> object and returns a ReadOnlyCollection of the Elements on the page.
    /// </summary>
    /// <param name="by">By mechanism to find the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection of IWebElement.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new InternetExplorerDriver();
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> classList = driver.FindElements(By.ClassName("class"));
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsAsync(By by, CancellationToken cancellationToken = default)
    {
        if (by == null)
        {
            throw new ArgumentNullException(nameof(@by), "by cannot be null");
        }

        return await by.FindElementsAsync(this, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds all elements matching the given mechanism and value.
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
    /// Finds all elements matching the given mechanism and value.
    /// </summary>
    /// <param name="mechanism">The mechanism by which to find the elements.</param>
    /// <param name="value">The value to use to search for the elements.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A collection of all of the <see cref="IWebElement">IWebElements</see> matching the given criteria.</returns>
    public virtual async Task<ReadOnlyCollection<IWebElement>> FindElementsAsync(string mechanism, string value, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("using", mechanism);
        parameters.Add("value", value);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.FindElements, parameters, cancellationToken).ConfigureAwait(false);

        return this.GetElementsFromResponse(commandResponse);
    }

    /// <summary>
    /// Gets a <see cref="Screenshot"/> object representing the image of the page on the screen.
    /// </summary>
    /// <returns>A <see cref="Screenshot"/> object containing the image.</returns>
    [Obsolete("Use GetScreenshotAsync instead.")]
    public Screenshot GetScreenshot()
    {
        return Task.Run(() => this.GetScreenshotAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets a <see cref="Screenshot"/> object representing the image of the page on the screen.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A <see cref="Screenshot"/> object containing the image.</returns>
    public async Task<Screenshot> GetScreenshotAsync(CancellationToken cancellationToken = default)
    {
        Response screenshotResponse = await this.ExecuteAsync(DriverCommand.Screenshot, null, cancellationToken).ConfigureAwait(false);

        screenshotResponse.EnsureValueIsNotNull();
        string base64 = screenshotResponse.Value.ToString()!;
        return new Screenshot(base64);
    }

    /// <summary>
    /// Gets a <see cref="PrintDocument"/> object representing a PDF-formatted print representation of the page.
    /// </summary>
    /// <param name="printOptions">A <see cref="PrintOptions"/> object describing the options of the printed document.</param>
    /// <returns>The <see cref="PrintDocument"/> object containing the PDF-formatted print representation of the page.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="printOptions"/> is <see langword="null"/>.</exception>
    [Obsolete("Use PrintAsync instead.")]
    public PrintDocument Print(PrintOptions printOptions)
    {
        return Task.Run(() => this.PrintAsync(printOptions)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets a <see cref="PrintDocument"/> object representing a PDF-formatted print representation of the page.
    /// </summary>
    /// <param name="printOptions">A <see cref="PrintOptions"/> object describing the options of the printed document.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The <see cref="PrintDocument"/> object containing the PDF-formatted print representation of the page.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="printOptions"/> is <see langword="null"/>.</exception>
    public async Task<PrintDocument> PrintAsync(PrintOptions printOptions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(printOptions);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.Print, printOptions.ToDictionary(), cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        string base64 = commandResponse.Value.ToString()!;
        return new PrintDocument(base64);
    }

    /// <summary>
    /// Performs the specified list of actions with this action executor.
    /// </summary>
    /// <param name="actionSequenceList">The list of action sequences to perform.</param>
    [Obsolete("Use PerformActionsAsync instead.")]
    public void PerformActions(IList<ActionSequence> actionSequenceList)
    {
        Task.Run(() => this.PerformActionsAsync(actionSequenceList)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Performs the specified list of actions with this action executor.
    /// </summary>
    /// <param name="actionSequenceList">The list of action sequences to perform.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task PerformActionsAsync(IList<ActionSequence> actionSequenceList, CancellationToken cancellationToken = default)
    {
        if (actionSequenceList == null)
        {
            throw new ArgumentNullException(nameof(actionSequenceList), "List of action sequences must not be null");
        }

        List<object> objectList = new List<object>();
        foreach (ActionSequence sequence in actionSequenceList)
        {
            objectList.Add(sequence.ToDictionary());
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["actions"] = objectList;

        await this.ExecuteAsync(DriverCommand.Actions, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Resets the input state of the action executor.
    /// </summary>
    [Obsolete("Use ResetInputStateAsync instead.")]
    public void ResetInputState()
    {
        Task.Run(() => this.ResetInputStateAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Resets the input state of the action executor.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task ResetInputStateAsync(CancellationToken cancellationToken = default)
    {
        await this.ExecuteAsync(DriverCommand.CancelActions, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Close the Browser and Dispose of WebDriver
    /// </summary>
    [Obsolete("Use QuitAsync instead.")]
    public void Quit()
    {
        this.Dispose();
    }

    /// <summary>
    /// Closes every window associated with this driver and ends the session.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels quitting before it starts. Once started, quitting always runs to completion, so that no browser or driver process is left behind.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="WebDriverException">
    /// If a network handler threw an exception that no command has reported yet. It is the inner exception. The session
    /// has ended by then. Disposing the driver instead does not throw.
    /// </exception>
    public async Task QuitAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Ending the session can make a handler that is still running fail, which is not worth reporting.
        WebDriverException? handlerError = (this.CommandExecutor as BiDi.BiDiCommandExecutor)?.Network?.Errors.Take();
        await this.DisposeAsync().ConfigureAwait(false);
        if (handlerError is not null)
        {
            throw handlerError;
        }
    }

    /// <summary>
    /// Method to give you access to switch frames and windows
    /// </summary>
    /// <returns>Returns an Object that allows you to Switch Frames and Windows</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new InternetExplorerDriver();
    /// driver.SwitchTo().Frame("FrameName");
    /// </code>
    /// </example>
    public ITargetLocator SwitchTo()
    {
        return new TargetLocator(this);
    }

    /// <inheritdoc/>
    public Task<WebExtension> InstallWebExtensionAsync(string path, WebExtensionOptions? options = null, CancellationToken cancellationToken = default)
    {
        return new WebExtensionManager(this).InstallAsync(path, options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<WebExtension> InstallWebExtensionFromBase64Async(string base64EncodedExtension, WebExtensionOptions? options = null, CancellationToken cancellationToken = default)
    {
        return new WebExtensionManager(this).InstallFromBase64Async(base64EncodedExtension, options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task UninstallWebExtensionAsync(WebExtension extension, CancellationToken cancellationToken = default)
    {
        return new WebExtensionManager(this).UninstallAsync(extension, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Screenshot> GetFullPageScreenshotAsync(CancellationToken cancellationToken = default)
    {
        if (!this.UsesBiDi)
        {
            if (this.Capabilities.GetCapability(CapabilityType.BrowserName) is not "firefox")
            {
                throw new WebDriverException("This session cannot take a full-page screenshot, because it does not use WebDriver BiDi.");
            }

            // Only FirefoxDriver registers the command itself, but a remote Firefox has it too.
            this.RegisterDriverCommand(FirefoxDriver.GetFullPageScreenshotCommand, FirefoxDriver.CustomCommandDefinitions[FirefoxDriver.GetFullPageScreenshotCommand], true);
        }

        Response response = await this.ExecuteAsync(FirefoxDriver.GetFullPageScreenshotCommand, null, cancellationToken).ConfigureAwait(false);
        response.EnsureValueIsNotNull();
        return new Screenshot(response.Value.ToString()!);
    }

    /// <inheritdoc/>
    public async Task SetPermissionAsync(string name, PermissionState state, string? origin = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        Dictionary<string, object?> parameters = new()
        {
            ["descriptor"] = new Dictionary<string, object?> { ["name"] = name },
            ["state"] = ToProtocolName(state),
        };
        if (this.UsesBiDi)
        {
            parameters[PermissionCommands.OriginParameter] = origin;
        }
        else
        {
            if (origin is not null)
            {
                throw new WebDriverException("This session cannot set a permission for a named origin, because it does not use WebDriver BiDi.");
            }

            // The Permissions specification defines this end point, but only Chrome's driver registers it.
            this.RegisterDriverCommand(PermissionCommands.SetCommand, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/permissions"), true);
        }

        await this.ExecuteAsync(PermissionCommands.SetCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Instructs the driver to change its settings.
    /// </summary>
    /// <returns>An <see cref="IOptions"/> object allowing the user to change
    /// the settings of the driver.</returns>
    public IOptions Manage()
    {
        return new OptionsManager(this);
    }

    /// <summary>
    /// Instructs the driver to navigate the browser to another location.
    /// </summary>
    /// <returns>An <see cref="INavigation"/> object allowing the user to access
    /// the browser's history and to navigate to a given URL.</returns>
    public INavigation Navigate()
    {
        return new Navigator(this);
    }

    /// <summary>
    /// Executes a command with this driver.
    /// </summary>
    /// <param name="driverCommandToExecute">The name of the command to execute. The command name must be registered with the command executor, and must not be a command name known to this driver type.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing the names and values of the parameters of the command.</param>
    /// <returns>A <see cref="Response"/> containing information about the success or failure of the command and any data returned by the command.</returns>
    /// <exception cref="WebDriverException">The command returned an exceptional value.</exception>
    [Obsolete("Use ExecuteCustomDriverCommandAsync instead.")]
    public object? ExecuteCustomDriverCommand(string driverCommandToExecute, Dictionary<string, object?> parameters)
    {
        return Task.Run(() => this.ExecuteCustomDriverCommandAsync(driverCommandToExecute, parameters)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes a command with this driver.
    /// </summary>
    /// <param name="driverCommandToExecute">The name of the command to execute. The command name must be registered with the command executor, and must not be a command name known to this driver type.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing the names and values of the parameters of the command.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A <see cref="Response"/> containing information about the success or failure of the command and any data returned by the command.</returns>
    /// <exception cref="WebDriverException">The command returned an exceptional value.</exception>
    public async Task<object?> ExecuteCustomDriverCommandAsync(string driverCommandToExecute, Dictionary<string, object?> parameters, CancellationToken cancellationToken = default)
    {
        if (this.registeredCommands.Contains(driverCommandToExecute))
        {
            throw new WebDriverException(string.Format(CultureInfo.InvariantCulture, "A command named '{0}' is predefined by the driver class and cannot be executed with ExecuteCustomDriverCommand. It should be executed using a named method instead.", driverCommandToExecute));
        }

        return (await this.ExecuteAsync(driverCommandToExecute, parameters, cancellationToken).ConfigureAwait(false)).Value;
    }

    /// <summary>
    /// Registers a set of commands to be executed with this driver instance.
    /// </summary>
    /// <param name="commands">An <see cref="IReadOnlyDictionary{String, CommandInfo}"/> where the keys are the names of the commands to register, and the values are the <see cref="CommandInfo"/> objects describing the commands.</param>
    public void RegisterCustomDriverCommands(IReadOnlyDictionary<string, CommandInfo> commands)
    {
        foreach (KeyValuePair<string, CommandInfo> entry in commands)
        {
            this.RegisterCustomDriverCommand(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// Registers a command to be executed with this driver instance.
    /// </summary>
    /// <param name="commandName">The unique name of the command to register.</param>
    /// <param name="commandInfo">The <see cref="CommandInfo"/> object describing the command.</param>
    /// <returns><see langword="true"/> if the command was registered; otherwise, <see langword="false"/>.</returns>
    public bool RegisterCustomDriverCommand(string commandName, [NotNullWhen(true)] CommandInfo? commandInfo)
    {
        return this.RegisterDriverCommand(commandName, commandInfo, false);
    }

    /// <summary>
    /// Registers a command to be executed with this driver instance.
    /// </summary>
    /// <param name="commandName">The unique name of the command to register.</param>
    /// <param name="commandInfo">The <see cref="CommandInfo"/> object describing the command.</param>
    /// <param name="isInternalCommand"><see langword="true"/> if the registered command is internal to the driver; otherwise <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if the command was registered; otherwise, <see langword="false"/>.</returns>
    internal bool RegisterDriverCommand(string commandName, [NotNullWhen(true)] CommandInfo? commandInfo, bool isInternalCommand)
    {
        if (this.CommandExecutor.TryAddCommand(commandName, commandInfo))
        {
            if (isInternalCommand)
            {
                this.registeredCommands.Add(commandName);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Find the element in the response
    /// </summary>
    /// <param name="response">Response from the browser</param>
    /// <returns>Element from the page, or <see langword="null"/> if the response does not contain a dictionary.</returns>
    internal IWebElement? GetElementFromResponse(Response response)
    {
        if (response.Value is Dictionary<string, object?> elementDictionary)
        {
            return this.elementFactory.CreateElement(elementDictionary);
        }

        return null;
    }

    /// <summary>
    /// Finds the elements that are in the response
    /// </summary>
    /// <param name="response">Response from the browser</param>
    /// <returns>Collection of elements</returns>
    internal ReadOnlyCollection<IWebElement> GetElementsFromResponse(Response response)
    {
        List<IWebElement> toReturn = new List<IWebElement>();
        if (response.Value is object?[] elements)
        {
            foreach (object? elementObject in elements)
            {
                if (elementObject is Dictionary<string, object?> elementDictionary)
                {
                    WebElement element = this.elementFactory.CreateElement(elementDictionary);
                    toReturn.Add(element);
                }
            }
        }

        return toReturn.AsReadOnly();
    }

    /// <summary>
    /// Executes a command with this driver.
    /// </summary>
    /// <param name="driverCommandToExecute">A <see cref="DriverCommand"/> value representing the command to execute.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing the names and values of the parameters of the command.</param>
    /// <returns>A <see cref="Response"/> containing information about the success or failure of the command and any data returned by the command.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="driverCommandToExecute"/> is <see langword="null"/>.</exception>
    [Obsolete("Use ExecuteAsync instead.")]
    protected internal virtual Response Execute(string driverCommandToExecute, Dictionary<string, object?>? parameters)
    {
        return Task.Run(() => this.ExecuteAsync(driverCommandToExecute, parameters)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes a command with this driver.
    /// </summary>
    /// <param name="driverCommandToExecute">A <see cref="DriverCommand"/> value representing the command to execute.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing the names and values of the parameters of the command.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation.</param>
    /// <returns>A <see cref="Response"/> containing information about the success or failure of the command and any data returned by the command.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="driverCommandToExecute"/> is <see langword="null"/>.</exception>
    protected internal virtual async Task<Response> ExecuteAsync(string driverCommandToExecute, Dictionary<string, object?>? parameters, CancellationToken cancellationToken)
    {
        Command commandToExecute = new Command(SessionId, driverCommandToExecute, parameters);

        Response commandResponse = await this.CommandExecutor.ExecuteAsync(commandToExecute, cancellationToken).ConfigureAwait(false);

        if (commandResponse.Status != WebDriverResult.Success)
        {
            UnpackAndThrowOnError(commandResponse, driverCommandToExecute);
        }

        return commandResponse;
    }

    /// <summary>
    /// Executes a command with this driver.
    /// </summary>
    /// <param name="driverCommandToExecute">A <see cref="DriverCommand"/> value representing the command to execute.</param>
    /// <param name="parameters">A <see cref="Dictionary{K, V}"/> containing the names and values of the parameters of the command.</param>
    /// <returns>A <see cref="Response"/> containing information about the success or failure of the command and any data returned by the command.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="driverCommandToExecute"/> is <see langword="null"/>.</exception>
    protected internal virtual Task<Response> ExecuteAsync(string driverCommandToExecute, Dictionary<string, object?>? parameters)
    {
        return this.ExecuteAsync(driverCommandToExecute, parameters, CancellationToken.None);
    }

    /// <summary>
    /// Starts a session with the driver
    /// </summary>
    /// <param name="capabilities">Capabilities of the browser</param>
    [Obsolete("Use StartSessionAsync instead.")]
    protected void StartSession(ICapabilities capabilities)
    {
        Task.Run(() => this.StartSessionAsync(capabilities)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Starts a session with the driver.
    /// </summary>
    /// <param name="capabilities">Capabilities of the browser.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected async Task StartSessionAsync(ICapabilities capabilities, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        ICommandExecutor httpExecutor = (this.CommandExecutor as BiDi.BiDiCommandExecutor)?.HttpExecutor ?? this.CommandExecutor;

        // If the object passed into the RemoteWebDriver constructor is a
        // RemoteSessionSettings object, it is expected that all intermediate
        // and end nodes are compliant with the W3C WebDriver Specification,
        // and therefore will already contain all of the appropriate values
        // for establishing a session.
        if (capabilities is not RemoteSessionSettings remoteSettings)
        {
            Dictionary<string, object> matchCapabilities = this.GetCapabilitiesDictionary(capabilities);

            if (httpExecutor is Remote.HttpCommandExecutor remoteHttpExecutor)
            {
                matchCapabilities["se:remoteUrl"] = remoteHttpExecutor.RemoteServerUri.AbsoluteUri;
            }

            List<object> firstMatchCapabilitiesList = new List<object>();
            firstMatchCapabilitiesList.Add(matchCapabilities);

            Dictionary<string, object> specCompliantCapabilitiesDictionary = new Dictionary<string, object>();
            specCompliantCapabilitiesDictionary["firstMatch"] = firstMatchCapabilitiesList;

            parameters.Add("capabilities", specCompliantCapabilitiesDictionary);
        }
        else
        {
            Dictionary<string, object?> remoteSettingsDictionary = remoteSettings.ToDictionary();

            // Advertise se:remoteUrl on the caller's behalf, as every other binding does. It must be
            // nested in alwaysMatch (the Grid drops top-level metadata), built into a fresh copy so
            // the caller-owned RemoteSessionSettings is not mutated. Only a matched capability counts
            // as explicit here: a se:remoteUrl set via AddMetadataSetting stays top-level, is ignored
            // by the Grid, and does not suppress this injection (the executor URL stays authoritative).
            // Skip only when se:remoteUrl already lives in alwaysMatch/firstMatch, to preserve that
            // value and avoid an alwaysMatch/firstMatch overlap. If only one of several firstMatch
            // alternatives sets it explicitly, injection is suppressed for all of them; that
            // multi-alternative case is intentionally not supported.
            if (httpExecutor is Remote.HttpCommandExecutor settingsHttpExecutor
                && !ContainsMatchCapability(remoteSettingsDictionary, "se:remoteUrl"))
            {
                Dictionary<string, object?> alwaysMatch = new Dictionary<string, object?>();
                if (remoteSettingsDictionary.TryGetValue("alwaysMatch", out object? existingAlwaysMatch)
                    && existingAlwaysMatch is IDictionary<string, object> existingCapabilities)
                {
                    foreach (KeyValuePair<string, object> capability in existingCapabilities)
                    {
                        alwaysMatch[capability.Key] = capability.Value;
                    }
                }

                alwaysMatch["se:remoteUrl"] = settingsHttpExecutor.RemoteServerUri.AbsoluteUri;
                remoteSettingsDictionary["alwaysMatch"] = alwaysMatch;
            }

            parameters.Add("capabilities", remoteSettingsDictionary);
        }

        Response response = await this.ExecuteAsync(DriverCommand.NewSession, parameters, cancellationToken).ConfigureAwait(false);

        response.EnsureValueIsNotNull();
        if (response.Value is not Dictionary<string, object> rawCapabilities)
        {
            string errorMessage = string.Format(CultureInfo.InvariantCulture, "The new session command returned a value ('{0}') that is not a valid JSON object.", response.Value);
            throw new WebDriverException(errorMessage);
        }

        this.Capabilities = new ReturnedCapabilities(rawCapabilities);

        string sessionId = response.SessionId ?? throw new WebDriverException($"The remote end did not respond with ID of a session when it was required. {response.Value}");
        this.SessionId = new SessionId(sessionId);
    }

    private static bool ContainsMatchCapability(Dictionary<string, object?> capabilitiesDictionary, string capabilityName)
    {
        if (capabilitiesDictionary.TryGetValue("alwaysMatch", out object? alwaysMatch)
            && alwaysMatch is IDictionary<string, object> alwaysMatchCapabilities
            && alwaysMatchCapabilities.ContainsKey(capabilityName))
        {
            return true;
        }

        if (capabilitiesDictionary.TryGetValue("firstMatch", out object? firstMatch)
            && firstMatch is IEnumerable<object> firstMatchCandidates)
        {
            foreach (object candidate in firstMatchCandidates)
            {
                if (candidate is IDictionary<string, object> firstMatchCapabilities
                    && firstMatchCapabilities.ContainsKey(capabilityName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the capabilities as a dictionary.
    /// </summary>
    /// <param name="capabilitiesToConvert">The dictionary to return.</param>
    /// <returns>A Dictionary consisting of the capabilities requested.</returns>
    /// <remarks>This method is only transitional. Do not rely on it. It will be removed
    /// once browser driver capability formats stabilize.</remarks>
    /// <exception cref="ArgumentNullException">If <paramref name="capabilitiesToConvert"/> is <see langword="null"/>.</exception>
    protected virtual Dictionary<string, object> GetCapabilitiesDictionary(ICapabilities capabilitiesToConvert)
    {
        ArgumentNullException.ThrowIfNull(capabilitiesToConvert);

        Dictionary<string, object> capabilitiesDictionary = new Dictionary<string, object>();

        foreach (KeyValuePair<string, object> entry in ((IHasCapabilitiesDictionary)capabilitiesToConvert).CapabilitiesDictionary)
        {
            if (CapabilityType.IsSpecCompliantCapabilityName(entry.Key))
            {
                capabilitiesDictionary.Add(entry.Key, entry.Value);
            }
        }

        return capabilitiesDictionary;
    }

    /// <summary>
    /// Registers a command to be executed with this driver instance as an internally known driver command.
    /// </summary>
    /// <param name="commandName">The unique name of the command to register.</param>
    /// <param name="commandInfo">The <see cref="CommandInfo"/> object describing the command.</param>
    /// <returns><see langword="true"/> if the command was registered; otherwise, <see langword="false"/>.</returns>
    protected bool RegisterInternalDriverCommand(string commandName, [NotNullWhen(true)] CommandInfo? commandInfo)
    {
        return this.RegisterDriverCommand(commandName, commandInfo, true);
    }

    /// <summary>
    /// Stops the client from running
    /// </summary>
    /// <param name="disposing">if its in the process of disposing</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (this.SessionId is not null)
            {
                try
                {
                    Task.Run(() => this.ExecuteAsync(DriverCommand.Quit, null, CancellationToken.None)).GetAwaiter().GetResult();

                }
                catch (NotImplementedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (WebDriverException)
                {
                }
                finally
                {
                    this.SessionId = null!;
                }
            }

            this.CommandExecutor.Dispose();
        }
    }

    /// <summary>
    /// Asynchronously performs the core dispose logic.
    /// </summary>
    /// <returns>A task representing the asynchronous dispose operation.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (this.SessionId is not null)
        {
            try
            {
                await this.ExecuteAsync(DriverCommand.Quit, null).ConfigureAwait(false);
            }
            catch (NotImplementedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            catch (WebDriverException)
            {
            }
            finally
            {
                this.SessionId = null!;
            }
        }

        this.CommandExecutor.Dispose();
    }

    private static void UnpackAndThrowOnError(Response errorResponse, string commandToExecute)
    {
        // Check the status code of the error, and only handle if not success.
        if (errorResponse.Status != WebDriverResult.Success)
        {
            if (errorResponse.Value is Dictionary<string, object?> errorAsDictionary)
            {
                ErrorResponse errorResponseObject = new ErrorResponse(errorAsDictionary);
                string errorMessage = errorResponseObject.Message;
                switch (errorResponse.Status)
                {
                    case WebDriverResult.NoSuchElement:
                        throw new NoSuchElementException(errorMessage);

                    case WebDriverResult.NoSuchFrame:
                        throw new NoSuchFrameException(errorMessage);

                    case WebDriverResult.UnknownCommand:
                        throw new NotImplementedException(errorMessage);

                    case WebDriverResult.ObsoleteElement:
                        throw new StaleElementReferenceException(errorMessage);

                    case WebDriverResult.ElementClickIntercepted:
                        throw new ElementClickInterceptedException(errorMessage);

                    case WebDriverResult.ElementNotInteractable:
                        throw new ElementNotInteractableException(errorMessage);

                    case WebDriverResult.InvalidElementState:
                        throw new InvalidElementStateException(errorMessage);

                    case WebDriverResult.Timeout:
                        throw new WebDriverTimeoutException(errorMessage);

                    case WebDriverResult.NoSuchWindow:
                        throw new NoSuchWindowException(errorMessage);

                    case WebDriverResult.InvalidCookieDomain:
                        throw new InvalidCookieDomainException(errorMessage);

                    case WebDriverResult.UnableToSetCookie:
                        throw new UnableToSetCookieException(errorMessage);

                    case WebDriverResult.AsyncScriptTimeout:
                        throw new WebDriverTimeoutException(errorMessage);

                    case WebDriverResult.UnexpectedAlertOpen:
                        // TODO(JimEvans): Handle the case where the unexpected alert setting
                        // has been set to "ignore", so there is still a valid alert to be
                        // handled.
                        string? alertText = null;
                        if (errorAsDictionary.TryGetValue("alert", out object? alert))
                        {
                            if (alert is Dictionary<string, object?> alertDescription
                                && alertDescription.TryGetValue("text", out object? text))
                            {
                                alertText = text?.ToString();
                            }
                        }
                        else if (errorAsDictionary.TryGetValue("data", out object? data))
                        {
                            if (data is Dictionary<string, object?> alertData
                                && alertData.TryGetValue("text", out object? dataText))
                            {
                                alertText = dataText?.ToString();
                            }
                        }

                        throw new UnhandledAlertException(errorMessage, alertText ?? string.Empty);

                    case WebDriverResult.NoAlertPresent:
                        throw new NoAlertPresentException(errorMessage);

                    case WebDriverResult.InvalidSelector:
                        throw new InvalidSelectorException(errorMessage);

                    case WebDriverResult.NoSuchDriver:
                        throw new NoSuchSessionException(errorMessage);

                    case WebDriverResult.InvalidArgument:
                        throw new WebDriverArgumentException(errorMessage);

                    case WebDriverResult.UnexpectedJavaScriptError:
                        throw new JavaScriptException(errorMessage, errorResponseObject.StackTrace);

                    case WebDriverResult.MoveTargetOutOfBounds:
                        throw new MoveTargetOutOfBoundsException(errorMessage);

                    case WebDriverResult.NoSuchShadowRoot:
                        throw new NoSuchShadowRootException(errorMessage);

                    case WebDriverResult.DetachedShadowRoot:
                        throw new DetachedShadowRootException(errorMessage);

                    case WebDriverResult.InsecureCertificate:
                        throw new InsecureCertificateException(errorMessage);

                    case WebDriverResult.UnknownError:
                        throw new UnknownErrorException(errorMessage);

                    case WebDriverResult.UnknownMethod:
                        throw new UnknownMethodException(errorMessage);

                    case WebDriverResult.UnsupportedOperation:
                        throw new UnsupportedOperationException(errorMessage);

                    case WebDriverResult.NoSuchCookie:
                        throw new NoSuchCookieException(errorMessage);

                    default:
                        throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "{0} ({1})", errorMessage, errorResponse.Status));
                }
            }

            throw new WebDriverException($"The {commandToExecute} command returned an unexpected error. {errorResponse.Value}");
        }
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window using a specific command.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="commandName">The name of the command to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>The value returned by the script.</returns>
    [Obsolete("Use ExecuteScriptCommandAsync instead.")]
    protected object? ExecuteScriptCommand([StringSyntax(StringSyntaxConstants.JavaScript)] string script, string commandName, params object?[]? args)
    {
        return Task.Run(() => this.ExecuteScriptCommandAsync(script, commandName, args)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window using a specific command.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="commandName">The name of the command to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    protected Task<object?> ExecuteScriptCommandAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, string commandName, params object?[]? args)
    {
        return this.ExecuteScriptCommandAsync(script, commandName, args, CancellationToken.None);
    }

    /// <summary>
    /// Executes JavaScript in the context of the currently selected frame or window using a specific command.
    /// </summary>
    /// <param name="script">The JavaScript code to execute.</param>
    /// <param name="commandName">The name of the command to execute.</param>
    /// <param name="args">The arguments to the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The value returned by the script.</returns>
    protected async Task<object?> ExecuteScriptCommandAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, string commandName, object?[]? args, CancellationToken cancellationToken)
    {
        object?[] convertedArgs = ConvertArgumentsToJavaScriptObjects(args);

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("script", script);

        if (convertedArgs != null && convertedArgs.Length > 0)
        {
            parameters.Add("args", convertedArgs);
        }
        else
        {
            parameters.Add("args", new object[] { });
        }

        Response commandResponse = await this.ExecuteAsync(commandName, parameters, cancellationToken).ConfigureAwait(false);
        return this.ParseJavaScriptReturnValue(commandResponse.Value);
    }

    private static object? ConvertObjectToJavaScriptObject(object? arg)
    {
        IWebDriverObjectReference? argAsObjectReference = arg as IWebDriverObjectReference;

        if (argAsObjectReference == null && arg is IWrapsElement argAsWrapsElement)
        {
            argAsObjectReference = argAsWrapsElement.WrappedElement as IWebDriverObjectReference;
        }

        object? converted;

        if (arg is string || arg is float || arg is double || arg is int || arg is long || arg is bool || arg == null)
        {
            converted = arg;
        }
        else if (argAsObjectReference != null)
        {
            Dictionary<string, object> webDriverObjectReferenceDictionary = argAsObjectReference.ToDictionary();
            converted = webDriverObjectReferenceDictionary;
        }
        else if (arg is IDictionary argAsDictionary)
        {
            // Note that we must check for the argument being a dictionary before
            // checking for IEnumerable, since dictionaries also implement IEnumerable.
            // Additionally, JavaScript objects have property names as strings, so all
            // keys will be converted to strings.
            Dictionary<string, object?> dictionary = new Dictionary<string, object?>();
            foreach (DictionaryEntry argEntry in argAsDictionary)
            {
                dictionary.Add(argEntry.Key.ToString()!, ConvertObjectToJavaScriptObject(argEntry.Value));
            }

            converted = dictionary;
        }
        else if (arg is IEnumerable argAsEnumerable)
        {
            List<object?> objectList = new List<object?>();
            foreach (object? item in argAsEnumerable)
            {
                objectList.Add(ConvertObjectToJavaScriptObject(item));
            }

            converted = objectList.ToArray();
        }
        else
        {
            throw new ArgumentException("Argument is of an illegal type: " + arg.ToString(), nameof(arg));
        }

        return converted;
    }

    /// <summary>
    /// Converts the arguments to JavaScript objects.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <returns>The list of the arguments converted to JavaScript objects.</returns>
    internal static object?[] ConvertArgumentsToJavaScriptObjects(object?[]? args)
    {
        if (args == null)
        {
            return new object?[] { null };
        }

        for (int i = 0; i < args.Length; i++)
        {
            args[i] = ConvertObjectToJavaScriptObject(args[i]);
        }

        return args;
    }

    internal object? ParseJavaScriptReturnValue(object? responseValue)
    {
        object? returnValue;

        if (responseValue is Dictionary<string, object?> resultAsDictionary)
        {
            if (this.elementFactory.ContainsElementReference(resultAsDictionary))
            {
                returnValue = this.elementFactory.CreateElement(resultAsDictionary);
            }
            else if (ShadowRoot.TryCreate(this, resultAsDictionary, out ShadowRoot? shadowRoot))
            {
                returnValue = shadowRoot;
            }
            else
            {
                // Recurse through the dictionary, re-parsing each value.
                string[] keyCopy = new string[resultAsDictionary.Keys.Count];
                resultAsDictionary.Keys.CopyTo(keyCopy, 0);
                foreach (string key in keyCopy)
                {
                    resultAsDictionary[key] = this.ParseJavaScriptReturnValue(resultAsDictionary[key]);
                }

                returnValue = resultAsDictionary;
            }
        }
        else if (responseValue is object?[] resultAsArray)
        {
            bool allElementsAreWebElements = true;
            List<object?> toReturn = new List<object?>(resultAsArray.Length);
            foreach (object? item in resultAsArray)
            {
                object? parsedItem = this.ParseJavaScriptReturnValue(item);
                if (parsedItem is not IWebElement)
                {
                    allElementsAreWebElements = false;
                }

                toReturn.Add(parsedItem);
            }

            if (toReturn.Count > 0 && allElementsAreWebElements)
            {
                List<IWebElement> elementList = new List<IWebElement>(resultAsArray.Length);
                foreach (object? listItem in toReturn)
                {
                    elementList.Add((IWebElement)listItem!);
                }

                returnValue = elementList.AsReadOnly();
            }
            else
            {
                returnValue = toReturn.AsReadOnly();
            }
        }
        else
        {
            returnValue = responseValue;
        }

        return returnValue;
    }

    /// <summary>
    /// Creates a Virtual Authenticator.
    /// </summary>
    /// <param name="options"><see href="https://w3c.github.io/webauthn/#sctn-automation-virtual-authenticators">Virtual Authenticator Options</see>.</param>
    /// <returns> Authenticator id as string </returns>
    /// <exception cref="ArgumentNullException">If <paramref name="options"/> is <see langword="null"/>.</exception>
    [Obsolete("Use AddVirtualAuthenticatorAsync instead.")]
    public string AddVirtualAuthenticator(VirtualAuthenticatorOptions options)
    {
        return Task.Run(() => this.AddVirtualAuthenticatorAsync(options)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Creates a Virtual Authenticator.
    /// </summary>
    /// <param name="options"><see href="https://w3c.github.io/webauthn/#sctn-automation-virtual-authenticators">Virtual Authenticator Options</see>.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: Authenticator id as string </returns>
    /// <exception cref="ArgumentNullException">If <paramref name="options"/> is <see langword="null"/>.</exception>
    public async Task<string> AddVirtualAuthenticatorAsync(VirtualAuthenticatorOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        Response commandResponse = await this.ExecuteAsync(DriverCommand.AddVirtualAuthenticator, options.ToDictionary(), cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        string id = (string)commandResponse.Value;
        this.AuthenticatorId = id;
        return id;
    }

    /// <summary>
    /// Removes the Virtual Authenticator
    /// </summary>
    /// <param name="authenticatorId">Id as string that uniquely identifies a Virtual Authenticator.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="authenticatorId"/> is <see langword="null"/>.</exception>
    [Obsolete("Use RemoveVirtualAuthenticatorAsync instead.")]
    public void RemoveVirtualAuthenticator(string authenticatorId)
    {
        Task.Run(() => this.RemoveVirtualAuthenticatorAsync(authenticatorId)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Removes the Virtual Authenticator.
    /// </summary>
    /// <param name="authenticatorId">Id as string that uniquely identifies a Virtual Authenticator.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="authenticatorId"/> is <see langword="null"/>.</exception>
    public async Task RemoveVirtualAuthenticatorAsync(string authenticatorId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatorId);

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("authenticatorId", authenticatorId);

        await this.ExecuteAsync(DriverCommand.RemoveVirtualAuthenticator, parameters, cancellationToken).ConfigureAwait(false);
        this.AuthenticatorId = null;
    }

    /// <summary>
    /// Gets the URL the browser is currently displaying.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <seealso cref="IWebDriver.Url"/>
    /// <seealso cref="INavigation.GoToUrl(string)"/>
    /// <seealso cref="INavigation.GoToUrl(System.Uri)"/>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<string> GetUrlAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetCurrentUrl, null, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets the title of the current browser window.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<string> GetTitleAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetTitle, null, cancellationToken).ConfigureAwait(false);

        return commandResponse.Value?.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Gets the source of the page last loaded by the browser.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<string> GetPageSourceAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetPageSource, null, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets the current window handle, which is an opaque handle to this
    /// window that uniquely identifies it within this driver instance.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<string> GetCurrentWindowHandleAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetCurrentWindowHandle, null, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        return commandResponse.Value.ToString()!;
    }

    /// <summary>
    /// Gets the window handles of open browser windows.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<ReadOnlyCollection<string>> GetWindowHandlesAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetWindowHandles, null, cancellationToken).ConfigureAwait(false);

        commandResponse.EnsureValueIsNotNull();
        object?[] handles = (object?[])commandResponse.Value;
        List<string> handleList = new List<string>(handles.Length);
        foreach (object? handle in handles)
        {
            handleList.Add(handle!.ToString()!);
        }

        return handleList.AsReadOnly();
    }

    /// <summary>
    /// Starts the session, disposing of this driver if it cannot be started.
    /// </summary>
    /// <param name="capabilities">Capabilities of the browser.</param>
    /// <param name="cancellationToken">A token that cancels starting the session.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected async Task InitializeSessionAsync(ICapabilities capabilities, CancellationToken cancellationToken = default)
    {
        try
        {
            await this.StartSessionAsync(capabilities, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            try
            {
                // Failed to start driver session, disposing of driver
                await this.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                // Ignore the clean-up exception. We'll propagate the original failure.
            }

            throw;
        }
    }

    /// <summary>
    /// Add a credential to the Virtual Authenticator/.
    /// </summary>
    /// <param name="credential"> The credential to be stored in the Virtual Authenticator.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="credential"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    [Obsolete("Use AddCredentialAsync instead.")]
    public void AddCredential(Credential credential)
    {
        Task.Run(() => this.AddCredentialAsync(credential)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Add a credential to the Virtual Authenticator/.
    /// </summary>
    /// <param name="credential"> The credential to be stored in the Virtual Authenticator.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="credential"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    public async Task AddCredentialAsync(Credential credential, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);

        string authenticatorId = this.AuthenticatorId ?? throw new InvalidOperationException("Virtual Authenticator needs to be added before it can perform operations");

        Dictionary<string, object?> parameters = new Dictionary<string, object?>(credential.ToDictionary());
        parameters.Add("authenticatorId", authenticatorId);

        await this.ExecuteAsync(driverCommandToExecute: DriverCommand.AddCredential, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Retrieves all the credentials stored in the Virtual Authenticator.
    /// </summary>
    /// <returns> List of credentials </returns>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    [Obsolete("Use GetCredentialsAsync instead.")]
    public List<Credential> GetCredentials()
    {
        return Task.Run(() => this.GetCredentialsAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Retrieves all the credentials stored in the Virtual Authenticator.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: List of credentials </returns>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    public async Task<List<Credential>> GetCredentialsAsync(CancellationToken cancellationToken = default)
    {
        string authenticatorId = this.AuthenticatorId ?? throw new InvalidOperationException("Virtual Authenticator needs to be added before it can perform operations");

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("authenticatorId", authenticatorId);

        Response getCredentialsResponse = await this.ExecuteAsync(driverCommandToExecute: DriverCommand.GetCredentials, parameters, cancellationToken).ConfigureAwait(false);

        getCredentialsResponse.EnsureValueIsNotNull();
        if (getCredentialsResponse.Value is not object?[] credentialsList)
        {
            throw new WebDriverException($"Get credentials call succeeded, but the response was not a list of credentials: {getCredentialsResponse.Value}");
        }

        List<Credential> credentials = new List<Credential>(credentialsList.Length);
        foreach (object? dictionary in credentialsList)
        {
            Credential credential = Credential.FromDictionary((Dictionary<string, object>)dictionary!);
            credentials.Add(credential);
        }

        return credentials;
    }

    /// <summary>
    /// Removes the credential identified by the credentialId from the Virtual Authenticator.
    /// </summary>
    /// <param name="credentialId"> The id as byte array that uniquely identifies a credential </param>
    /// <exception cref="ArgumentNullException">If <paramref name="credentialId"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    [Obsolete("Use RemoveCredentialAsync instead.")]
    public void RemoveCredential(byte[] credentialId)
    {
        Task.Run(() => this.RemoveCredentialAsync(credentialId)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Removes the credential identified by the credentialId from the Virtual Authenticator.
    /// </summary>
    /// <param name="credentialId"> The id as byte array that uniquely identifies a credential </param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="credentialId"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    public async Task RemoveCredentialAsync(byte[] credentialId, CancellationToken cancellationToken = default)
    {
        await RemoveCredentialAsync(Base64UrlEncoder.Encode(credentialId), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the credential identified by the credentialId from the Virtual Authenticator.
    /// </summary>
    /// <param name="credentialId"> The id as string that uniquely identifies a credential </param>
    /// <exception cref="ArgumentNullException">If <paramref name="credentialId"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    [Obsolete("Use RemoveCredentialAsync instead.")]
    public void RemoveCredential(string credentialId)
    {
        Task.Run(() => this.RemoveCredentialAsync(credentialId)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Removes the credential identified by the credentialId from the Virtual Authenticator.
    /// </summary>
    /// <param name="credentialId"> The id as string that uniquely identifies a credential </param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="credentialId"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    public async Task RemoveCredentialAsync(string credentialId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentialId);

        string authenticatorId = this.AuthenticatorId ?? throw new InvalidOperationException("Virtual Authenticator needs to be added before it can perform operations");

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("authenticatorId", authenticatorId);
        parameters.Add("credentialId", credentialId);

        await this.ExecuteAsync(driverCommandToExecute: DriverCommand.RemoveCredential, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes all the credentials stored in the Virtual Authenticator.
    /// </summary>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    [Obsolete("Use RemoveAllCredentialsAsync instead.")]
    public void RemoveAllCredentials()
    {
        Task.Run(() => this.RemoveAllCredentialsAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Removes all the credentials stored in the Virtual Authenticator.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException">If a Virtual Authenticator has not been added yet.</exception>
    public async Task RemoveAllCredentialsAsync(CancellationToken cancellationToken = default)
    {
        string authenticatorId = this.AuthenticatorId ?? throw new InvalidOperationException("Virtual Authenticator needs to be added before it can perform operations");

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("authenticatorId", authenticatorId);

        await this.ExecuteAsync(driverCommandToExecute: DriverCommand.RemoveAllCredentials, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///  Sets the isUserVerified property for the Virtual Authenticator.
    /// </summary>
    /// <param name="verified">The boolean value representing value to be set </param>
    [Obsolete("Use SetUserVerifiedAsync instead.")]
    public void SetUserVerified(bool verified)
    {
        Task.Run(() => this.SetUserVerifiedAsync(verified)).GetAwaiter().GetResult();
    }

    /// <summary>
    ///  Sets the isUserVerified property for the Virtual Authenticator.
    /// </summary>
    /// <param name="verified">The boolean value representing value to be set </param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task SetUserVerifiedAsync(bool verified, CancellationToken cancellationToken = default)
    {
        string authenticatorId = this.AuthenticatorId ?? throw new InvalidOperationException("Virtual Authenticator needs to be added before it can perform operations");

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("authenticatorId", authenticatorId);
        parameters.Add("isUserVerified", verified);

        await this.ExecuteAsync(driverCommandToExecute: DriverCommand.SetUserVerified, parameters, cancellationToken).ConfigureAwait(false);
    }

    private static string ToProtocolName(PermissionState state)
    {
        return state switch
        {
            PermissionState.Granted => "granted",
            PermissionState.Denied => "denied",
            PermissionState.Prompt => "prompt",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The permission state is not one of the values of PermissionState"),
        };
    }
}
