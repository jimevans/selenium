// <copyright file="RemoteWebDriver.cs" company="Selenium Committers">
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
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using OpenQA.Selenium.DevTools;

namespace OpenQA.Selenium.Remote;

/// <summary>
/// Provides a way to use the driver through
/// </summary>
/// /// <example>
/// <code>
/// [TestFixture]
/// public class Testing
/// {
///     private IWebDriver driver;
///     <para></para>
///     [SetUp]
///     public void SetUp()
///     {
///         driver = new RemoteWebDriver(new Uri("http://127.0.0.1:4444/wd/hub"),new FirefoxOptions());
///     }
///     <para></para>
///     [Test]
///     public void TestGoogle()
///     {
///         driver.Navigate().GoToUrl("http://www.google.co.uk");
///         /*
///         *   Rest of the test
///         */
///     }
///     <para></para>
///     [TearDown]
///     public void TearDown()
///     {
///         driver.Quit();
///     }
/// }
/// </code>
/// </example>
public class RemoteWebDriver : WebDriver, IDevTools, IHasDownloads
{
    /// <summary>
    /// The name of the Selenium grid remote DevTools end point capability.
    /// </summary>
    public readonly string RemoteDevToolsEndPointCapabilityName = "se:cdp";

    /// <summary>
    /// The name of the Selenium remote DevTools version capability.
    /// </summary>
    public readonly string RemoteDevToolsVersionCapabilityName = "se:cdpVersion";

    private const string DefaultRemoteServerUrl = "http://127.0.0.1:4444/wd/hub";

    private DevToolsSession? devToolsSession;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class. This constructor defaults proxy to http://127.0.0.1:4444/wd/hub
    /// </summary>
    /// <param name="options">An <see cref="DriverOptions"/> object containing the desired capabilities of the browser.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(DriverOptions options)
        : this(ConvertOptionsToCapabilities(options))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class. This constructor defaults proxy to http://127.0.0.1:4444/wd/hub
    /// </summary>
    /// <param name="capabilities">An <see cref="ICapabilities"/> object containing the desired capabilities of the browser.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(ICapabilities capabilities)
        : this(new Uri(DefaultRemoteServerUrl), capabilities)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class. This constructor defaults proxy to http://127.0.0.1:4444/wd/hub
    /// </summary>
    /// <param name="remoteAddress">URI containing the address of the WebDriver remote server (e.g. http://127.0.0.1:4444/wd/hub).</param>
    /// <param name="options">An <see cref="DriverOptions"/> object containing the desired capabilities of the browser.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(Uri remoteAddress, DriverOptions options)
        : this(remoteAddress, ConvertOptionsToCapabilities(options))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class
    /// </summary>
    /// <param name="remoteAddress">URI containing the address of the WebDriver remote server (e.g. http://127.0.0.1:4444/wd/hub).</param>
    /// <param name="capabilities">An <see cref="ICapabilities"/> object containing the desired capabilities of the browser.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(Uri remoteAddress, ICapabilities capabilities)
        : this(remoteAddress, capabilities, RemoteWebDriver.DefaultCommandTimeout)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class using the specified remote address, desired capabilities, and command timeout.
    /// </summary>
    /// <param name="remoteAddress">URI containing the address of the WebDriver remote server (e.g. http://127.0.0.1:4444/wd/hub).</param>
    /// <param name="capabilities">An <see cref="ICapabilities"/> object containing the desired capabilities of the browser.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for each command.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(Uri remoteAddress, ICapabilities capabilities, TimeSpan commandTimeout)
        : this(new BiDi.BiDiCommandExecutor(new HttpCommandExecutor(remoteAddress, commandTimeout), commandTimeout), capabilities)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class
    /// </summary>
    /// <param name="commandExecutor">An <see cref="ICommandExecutor"/> object which executes commands for the driver.</param>
    /// <param name="capabilities">An <see cref="ICapabilities"/> object containing the desired capabilities of the browser.</param>
    [Obsolete("Use CreateAsync instead.")]
    public RemoteWebDriver(ICommandExecutor commandExecutor, ICapabilities capabilities)
        : base(commandExecutor, capabilities)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoteWebDriver"/> class without starting a session.
    /// </summary>
    /// <param name="commandExecutor">An <see cref="ICommandExecutor"/> object which executes commands for the driver.</param>
    protected RemoteWebDriver(ICommandExecutor commandExecutor)
        : base(commandExecutor)
    {
    }

    /// <summary>
    /// Gets a value indicating whether a DevTools session is active.
    /// </summary>
    [MemberNotNullWhen(true, nameof(devToolsSession))]
    public bool HasActiveDevToolsSession => this.devToolsSession != null;

    /// <summary>
    /// Creates a session on a remote server and a <see cref="RemoteWebDriver"/> for it.
    /// </summary>
    /// <param name="remoteAddress">URI containing the address of the WebDriver remote server (e.g. http://127.0.0.1:4444/wd/hub).</param>
    /// <param name="options">An <see cref="DriverOptions"/> object containing the desired capabilities of the browser.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for each command, or <see langword="null"/> for the default.</param>
    /// <param name="cancellationToken">A token that cancels creating the session. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result is the new driver, with its session started.</returns>
    public static Task<RemoteWebDriver> CreateAsync(Uri remoteAddress, DriverOptions options, TimeSpan? commandTimeout = null, CancellationToken cancellationToken = default)
    {
        return CreateAsync(remoteAddress, ConvertOptionsToCapabilities(options), commandTimeout, cancellationToken);
    }

    /// <summary>
    /// Creates a session on a remote server and a <see cref="RemoteWebDriver"/> for it.
    /// </summary>
    /// <param name="remoteAddress">URI containing the address of the WebDriver remote server (e.g. http://127.0.0.1:4444/wd/hub).</param>
    /// <param name="capabilities">An <see cref="ICapabilities"/> object containing the desired capabilities of the browser.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for each command, or <see langword="null"/> for the default.</param>
    /// <param name="cancellationToken">A token that cancels creating the session. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result is the new driver, with its session started.</returns>
    public static async Task<RemoteWebDriver> CreateAsync(Uri remoteAddress, ICapabilities capabilities, TimeSpan? commandTimeout = null, CancellationToken cancellationToken = default)
    {
        TimeSpan timeout = commandTimeout ?? DefaultCommandTimeout;
        RemoteWebDriver driver = new RemoteWebDriver(new BiDi.BiDiCommandExecutor(new HttpCommandExecutor(remoteAddress, timeout), timeout));
        await driver.InitializeSessionAsync(capabilities, cancellationToken).ConfigureAwait(false);
        return driver;
    }

    /// <summary>
    /// Finds the first element in the page that matches the ID supplied
    /// </summary>
    /// <param name="id">ID of the element</param>
    /// <returns>IWebElement object so that you can interact with that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementById("id")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByIdAsync instead.")]
    public IWebElement FindElementById(string id)
    {
        return Task.Run(() => this.FindElementByIdAsync(id)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first element in the page that matches the ID supplied.
    /// </summary>
    /// <param name="id">ID of the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact with that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementById("id")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("css selector", "#" + By.EscapeCssSelector(id), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first element in the page that matches the ID supplied
    /// </summary>
    /// <param name="id">ID of the Element</param>
    /// <returns>ReadOnlyCollection of Elements that match the object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsById("id")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByIdAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsById(string id)
    {
        return Task.Run(() => this.FindElementsByIdAsync(id)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first element in the page that matches the ID supplied.
    /// </summary>
    /// <param name="id">ID of the Element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection of Elements that match the object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsById("id")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        string selector = By.EscapeCssSelector(id);
        if (string.IsNullOrEmpty(selector))
        {
            // Finding multiple elements with an empty ID will return
            // an empty list. However, finding by a CSS selector of '#'
            // throws an exception, even in the multiple elements case,
            // which means we need to short-circuit that behavior.
            return new List<IWebElement>().AsReadOnly();
        }

        return await this.FindElementsAsync("css selector", "#" + selector, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first element in the page that matches the CSS Class supplied
    /// </summary>
    /// <param name="className">className of the</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementByClassName("classname")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByClassNameAsync instead.")]
    public IWebElement FindElementByClassName(string className)
    {
        return Task.Run(() => this.FindElementByClassNameAsync(className)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first element in the page that matches the CSS Class supplied.
    /// </summary>
    /// <param name="className">className of the.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementByClassName("classname")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByClassNameAsync(string className, CancellationToken cancellationToken = default)
    {
        By.ThrowIfClassNameHasWhitespace(className);
        return await this.FindElementAsync("css selector", "." + By.EscapeCssSelector(className), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the class name supplied
    /// </summary>
    /// <param name="className">CSS class Name on the element</param>
    /// <returns>ReadOnlyCollection of IWebElement object so that you can interact with those objects</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByClassName("classname")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByClassNameAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByClassName(string className)
    {
        return Task.Run(() => this.FindElementsByClassNameAsync(className)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the class name supplied.
    /// </summary>
    /// <param name="className">CSS class Name on the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection of IWebElement object so that you can interact with those objects.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByClassName("classname")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByClassNameAsync(string className, CancellationToken cancellationToken = default)
    {
        By.ThrowIfClassNameHasWhitespace(className);
        return await this.FindElementsAsync("css selector", "." + By.EscapeCssSelector(className), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first of elements that match the link text supplied
    /// </summary>
    /// <param name="linkText">Link text of element </param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByLinkText("linktext")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByLinkTextAsync instead.")]
    public IWebElement FindElementByLinkText(string linkText)
    {
        return Task.Run(() => this.FindElementByLinkTextAsync(linkText)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first of elements that match the link text supplied.
    /// </summary>
    /// <param name="linkText">Link text of element </param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByLinkText("linktext")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByLinkTextAsync(string linkText, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("link text", linkText, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the link text supplied
    /// </summary>
    /// <param name="linkText">Link text of element</param>
    /// <returns>ReadOnlyCollection<![CDATA[<IWebElement>]]> object so that you can interact with those objects</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByClassName("classname")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByLinkTextAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByLinkText(string linkText)
    {
        return Task.Run(() => this.FindElementsByLinkTextAsync(linkText)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the link text supplied.
    /// </summary>
    /// <param name="linkText">Link text of element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection<![CDATA[<IWebElement>]]> object so that you can interact with those objects.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByClassName("classname")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByLinkTextAsync(string linkText, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("link text", linkText, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first of elements that match the part of the link text supplied
    /// </summary>
    /// <param name="partialLinkText">part of the link text</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByPartialLinkText("partOfLink")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByPartialLinkTextAsync instead.")]
    public IWebElement FindElementByPartialLinkText(string partialLinkText)
    {
        return Task.Run(() => this.FindElementByPartialLinkTextAsync(partialLinkText)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first of elements that match the part of the link text supplied.
    /// </summary>
    /// <param name="partialLinkText">part of the link text.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByPartialLinkText("partOfLink")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByPartialLinkTextAsync(string partialLinkText, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("partial link text", partialLinkText, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the class name supplied
    /// </summary>
    /// <param name="partialLinkText">part of the link text</param>
    /// <returns>ReadOnlyCollection<![CDATA[<IWebElement>]]> objects so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByPartialLinkText("partOfTheLink")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByPartialLinkTextAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByPartialLinkText(string partialLinkText)
    {
        return Task.Run(() => this.FindElementsByPartialLinkTextAsync(partialLinkText)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the class name supplied.
    /// </summary>
    /// <param name="partialLinkText">part of the link text.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection<![CDATA[<IWebElement>]]> objects so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByPartialLinkText("partOfTheLink")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByPartialLinkTextAsync(string partialLinkText, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("partial link text", partialLinkText, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first of elements that match the name supplied
    /// </summary>
    /// <param name="name">Name of the element on the page</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// elem = driver.FindElementsByName("name")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByNameAsync instead.")]
    public IWebElement FindElementByName(string name)
    {
        return Task.Run(() => this.FindElementByNameAsync(name)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first of elements that match the name supplied.
    /// </summary>
    /// <param name="name">Name of the element on the page.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// elem = driver.FindElementsByName("name")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("css selector", "*[name=\"" + name + "\"]", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the name supplied
    /// </summary>
    /// <param name="name">Name of element</param>
    /// <returns>ReadOnlyCollect of IWebElement objects so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByName("name")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByNameAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByName(string name)
    {
        return Task.Run(() => this.FindElementsByNameAsync(name)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the name supplied.
    /// </summary>
    /// <param name="name">Name of element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollect of IWebElement objects so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByName("name")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("css selector", "*[name=\"" + name + "\"]", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first of elements that match the DOM Tag supplied
    /// </summary>
    /// <param name="tagName">DOM tag Name of the element being searched</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByTagName("tag")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByTagNameAsync instead.")]
    public IWebElement FindElementByTagName(string tagName)
    {
        return Task.Run(() => this.FindElementByTagNameAsync(tagName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first of elements that match the DOM Tag supplied.
    /// </summary>
    /// <param name="tagName">DOM tag Name of the element being searched.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByTagName("tag")
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByTagNameAsync(string tagName, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("css selector", tagName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the DOM Tag supplied
    /// </summary>
    /// <param name="tagName">DOM tag Name of element being searched</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByTagName("tag")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByTagNameAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByTagName(string tagName)
    {
        return Task.Run(() => this.FindElementsByTagNameAsync(tagName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the DOM Tag supplied.
    /// </summary>
    /// <param name="tagName">DOM tag Name of element being searched.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByTagName("tag")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByTagNameAsync(string tagName, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("css selector", tagName, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first of elements that match the XPath supplied
    /// </summary>
    /// <param name="xpath">xpath to the element</param>
    /// <returns>IWebElement object so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByXPath("//table/tbody/tr/td/a");
    /// </code>
    /// </example>
    [Obsolete("Use FindElementByXPathAsync instead.")]
    public IWebElement FindElementByXPath(string xpath)
    {
        return Task.Run(() => this.FindElementByXPathAsync(xpath)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first of elements that match the XPath supplied.
    /// </summary>
    /// <param name="xpath">xpath to the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: IWebElement object so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// IWebElement elem = driver.FindElementsByXPath("//table/tbody/tr/td/a");
    /// </code>
    /// </example>
    public async Task<IWebElement> FindElementByXPathAsync(string xpath, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("xpath", xpath, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a list of elements that match the XPath supplied
    /// </summary>
    /// <param name="xpath">xpath to the element</param>
    /// <returns>ReadOnlyCollection of IWebElement objects so that you can interact that object</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByXpath("//tr/td/a")
    /// </code>
    /// </example>
    [Obsolete("Use FindElementsByXPathAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByXPath(string xpath)
    {
        return Task.Run(() => this.FindElementsByXPathAsync(xpath)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds a list of elements that match the XPath supplied.
    /// </summary>
    /// <param name="xpath">xpath to the element.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: ReadOnlyCollection of IWebElement objects so that you can interact that object.</returns>
    /// <example>
    /// <code>
    /// IWebDriver driver = new RemoteWebDriver(new FirefoxOptions());
    /// ReadOnlyCollection<![CDATA[<IWebElement>]]> elem = driver.FindElementsByXpath("//tr/td/a")
    /// </code>
    /// </example>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByXPathAsync(string xpath, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("xpath", xpath, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds the first element matching the specified CSS selector.
    /// </summary>
    /// <param name="cssSelector">The CSS selector to match.</param>
    /// <returns>The first <see cref="IWebElement"/> matching the criteria.</returns>
    [Obsolete("Use FindElementByCssSelectorAsync instead.")]
    public IWebElement FindElementByCssSelector(string cssSelector)
    {
        return Task.Run(() => this.FindElementByCssSelectorAsync(cssSelector)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds the first element matching the specified CSS selector.
    /// </summary>
    /// <param name="cssSelector">The CSS selector to match.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The first <see cref="IWebElement"/> matching the criteria.</returns>
    public async Task<IWebElement> FindElementByCssSelectorAsync(string cssSelector, CancellationToken cancellationToken = default)
    {
        return await this.FindElementAsync("css selector", cssSelector, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds all elements matching the specified CSS selector.
    /// </summary>
    /// <param name="cssSelector">The CSS selector to match.</param>
    /// <returns>A <see cref="ReadOnlyCollection{T}"/> containing all
    /// <see cref="IWebElement">IWebElements</see> matching the criteria.</returns>
    [Obsolete("Use FindElementsByCssSelectorAsync instead.")]
    public ReadOnlyCollection<IWebElement> FindElementsByCssSelector(string cssSelector)
    {
        return Task.Run(() => this.FindElementsByCssSelectorAsync(cssSelector)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Finds all elements matching the specified CSS selector.
    /// </summary>
    /// <param name="cssSelector">The CSS selector to match.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A <see cref="ReadOnlyCollection{T}"/> containing all
    /// <see cref="IWebElement">IWebElements</see> matching the criteria.</returns>
    public async Task<ReadOnlyCollection<IWebElement>> FindElementsByCssSelectorAsync(string cssSelector, CancellationToken cancellationToken = default)
    {
        return await this.FindElementsAsync("css selector", cssSelector, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates a session to communicate with a browser using a Developer Tools debugging protocol.
    /// </summary>
    /// <returns>The active session to use to communicate with the Developer Tools debugging protocol.</returns>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public DevToolsSession GetDevToolsSession()
    {
        if (this.Capabilities.GetCapability(CapabilityType.BrowserName) is "firefox")
        {
            throw new WebDriverException("CDP support for Firefox has been removed. Please switch to WebDriver BiDi.");
        }

        return GetDevToolsSession(new DevToolsOptions() { ProtocolVersion = DevToolsSession.AutoDetectDevToolsProtocolVersion });
    }

    /// <summary>
    /// Creates a session to communicate with a browser using a Developer Tools debugging protocol.
    /// </summary>
    /// <returns>The active session to use to communicate with the Developer Tools debugging protocol.</returns>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public DevToolsSession GetDevToolsSession(DevToolsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (this.Capabilities.GetCapability(CapabilityType.BrowserName) is "firefox")
        {
            throw new WebDriverException("CDP support for Firefox has been removed. Please switch to WebDriver BiDi.");
        }

        if (this.devToolsSession == null)
        {
            object? debuggerAddressObject = this.Capabilities.GetCapability(RemoteDevToolsEndPointCapabilityName);
            if (debuggerAddressObject is null)
            {
                throw new WebDriverException("Cannot find " + RemoteDevToolsEndPointCapabilityName + " capability for driver");
            }

            string debuggerAddress = debuggerAddressObject.ToString()!;

            if (!options.ProtocolVersion.HasValue || options.ProtocolVersion == DevToolsSession.AutoDetectDevToolsProtocolVersion)
            {
                object? versionObject = this.Capabilities.GetCapability(RemoteDevToolsVersionCapabilityName);
                if (versionObject is null)
                {
                    throw new WebDriverException("Cannot find " + RemoteDevToolsVersionCapabilityName + " capability for driver");
                }

                string version = versionObject.ToString()!;

                if (!int.TryParse(version.Substring(0, version.IndexOf(".")), out int devToolsProtocolVersion))
                {
                    throw new WebDriverException("Cannot parse protocol version from reported version string: " + version);
                }

                options.ProtocolVersion = devToolsProtocolVersion;
            }

            try
            {
                DevToolsSession session = new DevToolsSession(debuggerAddress, options);
                Task.Run(async () => await session.StartSession()).GetAwaiter().GetResult();
                this.devToolsSession = session;
            }
            catch (Exception e)
            {
                throw new WebDriverException("Unexpected error creating WebSocket DevTools session.", e);
            }
        }

        return this.devToolsSession;
    }

    /// <summary>
    /// Retrieves the downloadable files.
    /// </summary>
    /// <returns>A read-only list of file names available for download.</returns>
    [Obsolete("Use GetDownloadableFilesAsync instead.")]
    public IReadOnlyList<string> GetDownloadableFiles()
    {
        return Task.Run(() => this.GetDownloadableFilesAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Retrieves the downloadable files.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A read-only list of file names available for download.</returns>
    public async Task<IReadOnlyList<string>> GetDownloadableFilesAsync(CancellationToken cancellationToken = default)
    {
        var enableDownloads = this.Capabilities.GetCapability(CapabilityType.EnableDownloads);
        if (enableDownloads == null || !(bool)enableDownloads)
        {
            throw new WebDriverException("You must enable downloads in order to work with downloadable files.");
        }

        Response commandResponse = await this.ExecuteAsync(DriverCommand.GetDownloadableFiles, null, cancellationToken).ConfigureAwait(false);

        if (commandResponse.Value is not Dictionary<string, object?> value)
        {
            throw new WebDriverException("GetDownloadableFiles returned successfully, but response content was not an object: " + commandResponse.Value);
        }

        object?[] namesArray = (object?[])value["names"]!;
        return namesArray.Select(obj => obj!.ToString()!).ToList();
    }

    /// <summary>
    /// Downloads a file with the specified file name.
    /// </summary>
    /// <param name="fileName">The name of the file to be downloaded.</param>
    /// <param name="targetDirectory">The target directory where the file should be downloaded to.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="targetDirectory"/> is null.</exception>
    [Obsolete("Use DownloadFileAsync instead.")]
    public void DownloadFile(string fileName, string targetDirectory)
    {
        Task.Run(() => this.DownloadFileAsync(fileName, targetDirectory)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Downloads a file with the specified file name.
    /// </summary>
    /// <param name="fileName">The name of the file to be downloaded.</param>
    /// <param name="targetDirectory">The target directory where the file should be downloaded to.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="targetDirectory"/> is null.</exception>
    public async Task DownloadFileAsync(string fileName, string targetDirectory, CancellationToken cancellationToken = default)
    {
        var enableDownloads = this.Capabilities.GetCapability(CapabilityType.EnableDownloads);
        if (enableDownloads == null || !(bool)enableDownloads)
        {
            throw new WebDriverException("You must enable downloads in order to work with downloadable files.");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>
        {
            { "name", fileName }
        };

        Response commandResponse = await this.ExecuteAsync(DriverCommand.DownloadFile, parameters, cancellationToken).ConfigureAwait(false);
        if (commandResponse.Value is not Dictionary<string, object?> value)
        {
            throw new WebDriverException("DownloadFile returned successfully, but response content was not an object: " + commandResponse.Value);
        }

        string contents = value["contents"]!.ToString()!;
        byte[] fileData = Convert.FromBase64String(contents);

        Directory.CreateDirectory(targetDirectory);

        using (var memoryReader = new MemoryStream(fileData))
        {
            using (var zipArchive = new ZipArchive(memoryReader, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in zipArchive.Entries)
                {
                    string destinationPath = Path.Combine(targetDirectory, entry.FullName);

                    entry.ExtractToFile(destinationPath);
                }
            }
        }
    }

    /// <summary>
    /// Deletes all downloadable files.
    /// </summary>
    [Obsolete("Use DeleteDownloadableFilesAsync instead.")]
    public void DeleteDownloadableFiles()
    {
        Task.Run(() => this.DeleteDownloadableFilesAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Deletes all downloadable files.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task DeleteDownloadableFilesAsync(CancellationToken cancellationToken = default)
    {
        var enableDownloads = this.Capabilities.GetCapability(CapabilityType.EnableDownloads);
        if (enableDownloads == null || !(bool)enableDownloads)
        {
            throw new WebDriverException("You must enable downloads in order to work with downloadable files.");
        }

        await this.ExecuteAsync(DriverCommand.DeleteDownloadableFiles, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Fires a custom session event to the remote server event bus.
    /// This allows test code to trigger server-side utilities that subscribe to the event bus.
    /// </summary>
    /// <param name="eventType">The type of event (e.g., "test:failed", "log:collect", "marker:add").</param>
    /// <param name="payload">Optional data to include with the event.</param>
    /// <returns>A dictionary containing the response data including success status, event type, and timestamp.</returns>
    /// <exception cref="WebDriverException">If the event cannot be fired.</exception>
    /// <example>
    /// <code>
    /// // Fire a simple event
    /// driver.FireSessionEvent("test:started");
    ///
    /// // Fire an event with payload
    /// driver.FireSessionEvent("test:failed", new Dictionary&lt;string, object&gt;
    /// {
    ///     { "testName", "LoginTest" },
    ///     { "error", "Element not found" }
    /// });
    /// </code>
    /// </example>
    [Obsolete("Use FireSessionEventAsync instead.")]
    public IDictionary<string, object?> FireSessionEvent(string eventType, IDictionary<string, object?>? payload = null)
    {
        return Task.Run(() => this.FireSessionEventAsync(eventType, payload)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Fires a custom session event to the remote server event bus.
    /// This allows test code to trigger server-side utilities that subscribe to the event bus.
    /// </summary>
    /// <param name="eventType">The type of event (e.g., "test:failed", "log:collect", "marker:add").</param>
    /// <param name="payload">Optional data to include with the event.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A dictionary containing the response data including success status, event type, and timestamp.</returns>
    /// <exception cref="WebDriverException">If the event cannot be fired.</exception>
    /// <example>
    /// <code>
    /// // Fire a simple event
    /// driver.FireSessionEvent("test:started");
    ///
    /// // Fire an event with payload
    /// driver.FireSessionEvent("test:failed", new Dictionary&lt;string, object&gt;
    /// {
    ///     { "testName", "LoginTest" },
    ///     { "error", "Element not found" }
    /// });
    /// </code>
    /// </example>
    public async Task<IDictionary<string, object?>> FireSessionEventAsync(string eventType, IDictionary<string, object?>? payload = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(eventType))
        {
            throw new ArgumentException("Event type must not be null or empty", nameof(eventType));
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>
        {
            { "eventType", eventType }
        };

        if (payload != null && payload.Count > 0)
        {
            parameters.Add("payload", payload);
        }

        Response commandResponse = await this.ExecuteAsync(DriverCommand.FireSessionEvent, parameters, cancellationToken).ConfigureAwait(false);
        if (commandResponse.Value is not Dictionary<string, object?> value)
        {
            throw new WebDriverException("FireSessionEvent returned successfully, but response content was not an object: " + commandResponse.Value);
        }

        return value;
    }

    /// <summary>
    /// Closes a DevTools session.
    /// </summary>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public void CloseDevToolsSession()
    {
        if (this.devToolsSession != null)
        {
            Task.Run(async () => await this.devToolsSession.StopSession(true)).GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// Releases all resources associated with this <see cref="RemoteWebDriver"/>.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> if the Dispose method was explicitly called; otherwise, <see langword="false"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (this.devToolsSession != null)
            {
                this.devToolsSession.Dispose();
                this.devToolsSession = null;
            }
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Asynchronously releases all resources associated with this <see cref="RemoteWebDriver"/>.
    /// </summary>
    /// <returns>A task representing the asynchronous dispose operation.</returns>
    protected override async ValueTask DisposeAsyncCore()
    {
        if (this.devToolsSession != null)
        {
            this.devToolsSession.Dispose();
            this.devToolsSession = null;
        }

        await base.DisposeAsyncCore().ConfigureAwait(false);
    }

    private static ICapabilities ConvertOptionsToCapabilities(DriverOptions options)
    {
        if (options == null)
        {
            throw new ArgumentNullException(nameof(options), "Driver options must not be null");
        }

        return options.ToCapabilities();
    }
}
