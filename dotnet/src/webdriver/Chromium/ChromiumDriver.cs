// <copyright file="ChromiumDriver.cs" company="Selenium Committers">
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
using OpenQA.Selenium.DevTools;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Chromium;

/// <summary>
/// Provides an abstract way to access Chromium-based browsers to run tests.
/// </summary>
public class ChromiumDriver : WebDriver, ISupportsLogs, IDevTools
{
    /// <summary>
    /// Accept untrusted SSL Certificates
    /// </summary>
    protected static readonly bool AcceptUntrustedCertificates = true;

    /// <summary>
    /// Command for executing a Chrome DevTools Protocol command in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string ExecuteCdp = "executeCdpCommand";

    /// <summary>
    /// Command for getting cast sinks in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string GetCastSinksCommand = "getCastSinks";

    /// <summary>
    /// Command for selecting a cast sink in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string SelectCastSinkCommand = "selectCastSink";

    /// <summary>
    /// Command for starting cast tab mirroring in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string StartCastTabMirroringCommand = "startCastTabMirroring";

    /// <summary>
    /// Command for starting cast desktop mirroring in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string StartCastDesktopMirroringCommand = "startCastDesktopMirroring";

    /// <summary>
    /// Command for getting a cast issued message in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string GetCastIssueMessageCommand = "getCastIssueMessage";

    /// <summary>
    /// Command for stopping casting in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string StopCastingCommand = "stopCasting";

    /// <summary>
    /// Command for getting the simulated network conditions in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string GetNetworkConditionsCommand = "getNetworkConditions";

    /// <summary>
    /// Command for setting the simulated network conditions in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string SetNetworkConditionsCommand = "setNetworkConditions";

    /// <summary>
    /// Command for deleting the simulated network conditions in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string DeleteNetworkConditionsCommand = "deleteNetworkConditions";

    /// <summary>
    /// Command for executing a Chrome DevTools Protocol command in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string SendChromeCommand = "sendChromeCommand";

    /// <summary>
    /// Command for executing a Chrome DevTools Protocol command that returns a result in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string SendChromeCommandWithResult = "sendChromeCommandWithResult";

    /// <summary>
    /// Command for launching an app in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string LaunchAppCommand = "launchAppCommand";

    /// <summary>
    /// Command for setting permissions in a driver for a Chromium-based browser.
    /// </summary>
    protected static readonly string SetPermissionCommand = "setPermission";

    private readonly string optionsCapabilityName;
    private DevToolsSession? devToolsSession;

    private static readonly Dictionary<string, CommandInfo> chromiumCustomCommands = new Dictionary<string, CommandInfo>()
    {
        { GetNetworkConditionsCommand, new HttpCommandInfo(HttpCommandInfo.GetCommand, "/session/{sessionId}/chromium/network_conditions") },
        { SetNetworkConditionsCommand, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/chromium/network_conditions") },
        { DeleteNetworkConditionsCommand, new HttpCommandInfo(HttpCommandInfo.DeleteCommand, "/session/{sessionId}/chromium/network_conditions") },
        { SendChromeCommand, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/chromium/send_command") },
        { SendChromeCommandWithResult, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/chromium/send_command_and_get_result") },
        { LaunchAppCommand, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/chromium/launch_app") },
        { SetPermissionCommand, new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/permissions") }
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="ChromiumDriver"/> class using the specified <see cref="ChromiumDriverService"/>.
    /// </summary>
    /// <param name="service">The <see cref="ChromiumDriverService"/> to use.</param>
    /// <param name="options">The <see cref="ChromiumOptions"/> to be used with the ChromiumDriver.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for each command.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="service"/> or <paramref name="options"/> are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If the Chromium options capability name is <see langword="null"/>.</exception>
    protected ChromiumDriver(ChromiumDriverService service, ChromiumOptions options, TimeSpan commandTimeout)
        : base(GenerateDriverServiceCommandExecutor(service, options, commandTimeout), ConvertOptionsToCapabilities(options))
    {
        this.optionsCapabilityName = options.CapabilityName ?? throw new ArgumentException("No chromium options capability name specified", nameof(options));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ChromiumDriver"/> class without starting a session.
    /// </summary>
    /// <param name="executor">The <see cref="ICommandExecutor"/> object used to execute commands.</param>
    /// <param name="options">The <see cref="ChromiumOptions"/> the session will be started with.</param>
    private protected ChromiumDriver(ICommandExecutor executor, ChromiumOptions options)
        : base(executor)
    {
        this.optionsCapabilityName = options.CapabilityName ?? throw new ArgumentException("No chromium options capability name specified", nameof(options));
    }

    /// <summary>
    /// Gets the dictionary of custom Chromium commands registered with the driver.
    /// </summary>
    protected static IReadOnlyDictionary<string, CommandInfo> ChromiumCustomCommands => new ReadOnlyDictionary<string, CommandInfo>(chromiumCustomCommands);

    /// <summary>
    /// Gets or sets the <see cref="IFileDetector"/> responsible for detecting
    /// sequences of keystrokes representing file paths and names.
    /// </summary>
    /// <remarks>The Chromium driver does not allow a file detector to be set,
    /// as the server component of the Chromium driver only
    /// allows uploads from the local computer environment. Attempting to set
    /// this property has no effect, but does not throw an exception. If you
    /// are attempting to run the Chromium driver remotely, use <see cref="RemoteWebDriver"/>
    /// in conjunction with a standalone WebDriver server.</remarks>
    public override IFileDetector FileDetector
    {
        get => base.FileDetector;
        set { }
    }

    /// <summary>
    /// Gets a value indicating whether a DevTools session is active.
    /// </summary>
    [MemberNotNullWhen(true, nameof(devToolsSession))]
    public bool HasActiveDevToolsSession => this.devToolsSession != null;

    /// <summary>
    /// Gets or sets the network condition emulation for Chromium.
    /// </summary>
    /// <exception cref="ArgumentNullException">If the value is set to <see langword="null"/>.</exception>
    [Obsolete("Use GetNetworkConditionsAsync or SetNetworkConditionsAsync instead.")]
    public ChromiumNetworkConditions NetworkConditions
    {
        get => Task.Run(() => this.GetNetworkConditionsAsync()).GetAwaiter().GetResult();
        set => Task.Run(() => this.SetNetworkConditionsAsync(value)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the network condition emulation for Chromium.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If the value is set to <see langword="null"/>.</exception>
    public async Task<ChromiumNetworkConditions> GetNetworkConditionsAsync(CancellationToken cancellationToken = default)
    {
        Response response = await this.ExecuteAsync(GetNetworkConditionsCommand, null, cancellationToken).ConfigureAwait(false);
        if (response.Value is not Dictionary<string, object?> responseDictionary)
        {
            throw new WebDriverException($"GetNetworkConditions command returned successfully, but data was not an object: {response.Value}");
        }

        return ChromiumNetworkConditions.FromDictionary(responseDictionary);
    }

    /// <summary>
    /// Sets the network condition emulation for Chromium.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If the value is set to <see langword="null"/>.</exception>
    public async Task SetNetworkConditionsAsync(ChromiumNetworkConditions value, CancellationToken cancellationToken = default)
    {
        if (value == null)
        {
            throw new ArgumentNullException(nameof(value), "value must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["network_conditions"] = value;

        await this.ExecuteAsync(SetNetworkConditionsCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Launches a Chromium based application.
    /// </summary>
    /// <param name="id">ID of the chromium app to launch.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="id"/> is <see langword="null"/>.</exception>
    [Obsolete("Use LaunchAppAsync instead.")]
    public void LaunchApp(string id)
    {
        Task.Run(() => this.LaunchAppAsync(id)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Launches a Chromium based application.
    /// </summary>
    /// <param name="id">ID of the chromium app to launch.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="id"/> is <see langword="null"/>.</exception>
    public async Task LaunchAppAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id == null)
        {
            throw new ArgumentNullException(nameof(id), "id must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["id"] = id;

        await this.ExecuteAsync(LaunchAppCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Set supported permission on browser.
    /// </summary>
    /// <param name="permissionName">Name of item to set the permission on.</param>
    /// <param name="permissionValue">Value to set the permission to.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="permissionName"/> or <paramref name="permissionValue"/> are <see langword="null"/>.</exception>
    [Obsolete("Use SetPermissionAsync instead.")]
    public void SetPermission(string permissionName, string permissionValue)
    {
        Task.Run(() => this.SetPermissionAsync(permissionName, permissionValue)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Set supported permission on browser.
    /// </summary>
    /// <param name="permissionName">Name of item to set the permission on.</param>
    /// <param name="permissionValue">Value to set the permission to.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="permissionName"/> or <paramref name="permissionValue"/> are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="permissionValue"/> is not "granted", "denied" or "prompt".</exception>
    [Obsolete("Use SetPermissionAsync(string, PermissionState, string?, CancellationToken) instead, which works in every browser.")]
    public async Task SetPermissionAsync(string permissionName, string permissionValue, CancellationToken cancellationToken = default)
    {
        if (permissionName == null)
        {
            throw new ArgumentNullException(nameof(permissionName), "name must not be null");
        }

        if (permissionValue == null)
        {
            throw new ArgumentNullException(nameof(permissionValue), "value must not be null");
        }

        PermissionState state = permissionValue.ToLowerInvariant() switch
        {
            "granted" => PermissionState.Granted,
            "denied" => PermissionState.Denied,
            "prompt" => PermissionState.Prompt,
            _ => throw new ArgumentException($"'{permissionValue}' is not a permission state: it must be \"granted\", \"denied\" or \"prompt\".", nameof(permissionValue)),
        };
        await this.SetPermissionAsync(permissionName, state, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes a custom Chrome Dev Tools Protocol Command.
    /// </summary>
    /// <param name="commandName">Name of the command to execute.</param>
    /// <param name="commandParameters">Parameters of the command to execute.</param>
    /// <returns>An object representing the result of the command, if applicable.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="commandName"/> is <see langword="null"/>.</exception>
    [Obsolete("Use ExecuteCdpCommandAsync instead.")]
    public object? ExecuteCdpCommand(string commandName, Dictionary<string, object?> commandParameters)
    {
        return Task.Run(() => this.ExecuteCdpCommandAsync(commandName, commandParameters)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Executes a custom Chrome Dev Tools Protocol Command.
    /// </summary>
    /// <param name="commandName">Name of the command to execute.</param>
    /// <param name="commandParameters">Parameters of the command to execute.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An object representing the result of the command, if applicable.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="commandName"/> is <see langword="null"/>.</exception>
    public async Task<object?> ExecuteCdpCommandAsync(string commandName, Dictionary<string, object?> commandParameters, CancellationToken cancellationToken = default)
    {
        if (commandName == null)
        {
            throw new ArgumentNullException(nameof(commandName), "commandName must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["cmd"] = commandName;
        parameters["params"] = commandParameters;
        Response response = await this.ExecuteAsync(ExecuteCdp, parameters, cancellationToken).ConfigureAwait(false);
        return response.Value;
    }

    /// <summary>
    /// Creates a session to communicate with a browser using the Chromium Developer Tools debugging protocol.
    /// </summary>
    /// <returns>The active session to use to communicate with the Chromium Developer Tools debugging protocol.</returns>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public DevToolsSession GetDevToolsSession()
    {
        return GetDevToolsSession(new DevToolsOptions() { ProtocolVersion = DevToolsSession.AutoDetectDevToolsProtocolVersion });
    }

    /// <summary>
    /// Creates a session to communicate with a browser using the Chromium Developer Tools debugging protocol.
    /// </summary>
    /// <returns>The active session to use to communicate with the Chromium Developer Tools debugging protocol.</returns>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public DevToolsSession GetDevToolsSession(DevToolsOptions options)
    {
        if (this.devToolsSession == null)
        {
            if (!this.Capabilities.HasCapability(this.optionsCapabilityName))
            {
                throw new WebDriverException("Cannot find " + this.optionsCapabilityName + " capability for driver");
            }

            object? optionsCapabilityObject = this.Capabilities.GetCapability(this.optionsCapabilityName);
            if (optionsCapabilityObject is not Dictionary<string, object?> optionsCapability)
            {
                throw new WebDriverException($"Found {this.optionsCapabilityName} capability, but is not an object: {optionsCapabilityObject}");
            }

            if (!optionsCapability.TryGetValue("debuggerAddress", out object? debuggerAddress))
            {
                throw new WebDriverException("Did not find debuggerAddress capability in " + this.optionsCapabilityName);
            }

            try
            {
                DevToolsSession session = new DevToolsSession(debuggerAddress?.ToString()!, options);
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
    /// Closes a DevTools session.
    /// </summary>
    [RequiresUnreferencedCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    [RequiresDynamicCode(DevToolsSession.CDP_AOTIncompatibilityMessage)]
    public void CloseDevToolsSession()
    {
        if (this.devToolsSession != null)
        {
            Task.Run(async () => await this.devToolsSession.StopSession(manualDetach: true)).GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// Clears simulated network conditions.
    /// </summary>
    [Obsolete("Use ClearNetworkConditionsAsync instead.")]
    public void ClearNetworkConditions()
    {
        Task.Run(() => this.ClearNetworkConditionsAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Clears simulated network conditions.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task ClearNetworkConditionsAsync(CancellationToken cancellationToken = default)
    {
        await this.ExecuteAsync(DeleteNetworkConditionsCommand, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the list of cast sinks (Cast devices) available to the Chrome media router.
    /// </summary>
    /// <returns>The list of available sinks.</returns>
    [Obsolete("Use GetCastSinksAsync instead.")]
    public List<Dictionary<string, string>> GetCastSinks()
    {
        return Task.Run(() => this.GetCastSinksAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Returns the list of cast sinks (Cast devices) available to the Chrome media router.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: The list of available sinks.</returns>
    public async Task<List<Dictionary<string, string>>> GetCastSinksAsync(CancellationToken cancellationToken = default)
    {
        List<Dictionary<string, string>> returnValue = new List<Dictionary<string, string>>();
        Response response = await this.ExecuteAsync(GetCastSinksCommand, null, cancellationToken).ConfigureAwait(false);
        if (response.Value is object?[] responseValue)
        {
            foreach (object? entry in responseValue)
            {
                if (entry is Dictionary<string, object?> entryValue)
                {
                    Dictionary<string, string> sink = new Dictionary<string, string>();
                    foreach (KeyValuePair<string, object?> pair in entryValue)
                    {
                        sink[pair.Key] = pair.Value!.ToString()!;
                    }

                    returnValue.Add(sink);
                }
            }
        }
        return returnValue;
    }

    /// <summary>
    /// Selects a cast sink (Cast device) as the recipient of media router intents (connect or play).
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    [Obsolete("Use SelectCastSinkAsync instead.")]
    public void SelectCastSink(string deviceName)
    {
        Task.Run(() => this.SelectCastSinkAsync(deviceName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Selects a cast sink (Cast device) as the recipient of media router intents (connect or play).
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task SelectCastSinkAsync(string deviceName, CancellationToken cancellationToken = default)
    {
        if (deviceName == null)
        {
            throw new ArgumentNullException(nameof(deviceName), "deviceName must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["sinkName"] = deviceName;
        await this.ExecuteAsync(SelectCastSinkCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Initiates tab mirroring for the current browser tab on the specified device.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    [Obsolete("Use StartTabMirroringAsync instead.")]
    public void StartTabMirroring(string deviceName)
    {
        Task.Run(() => this.StartTabMirroringAsync(deviceName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Initiates tab mirroring for the current browser tab on the specified device.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task StartTabMirroringAsync(string deviceName, CancellationToken cancellationToken = default)
    {
        if (deviceName == null)
        {
            throw new ArgumentNullException(nameof(deviceName), "deviceName must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["sinkName"] = deviceName;
        await this.ExecuteAsync(StartCastTabMirroringCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Initiates mirroring of the desktop on the specified device.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    [Obsolete("Use StartDesktopMirroringAsync instead.")]
    public void StartDesktopMirroring(string deviceName)
    {
        Task.Run(() => this.StartDesktopMirroringAsync(deviceName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Initiates mirroring of the desktop on the specified device.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task StartDesktopMirroringAsync(string deviceName, CancellationToken cancellationToken = default)
    {
        if (deviceName == null)
        {
            throw new ArgumentNullException(nameof(deviceName), "deviceName must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["sinkName"] = deviceName;
        await this.ExecuteAsync(StartCastDesktopMirroringCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the error message if there is any issue in a Cast session.
    /// </summary>
    /// <returns>An error message.</returns>
    [Obsolete("Use GetCastIssueMessageAsync instead.")]
    public string? GetCastIssueMessage()
    {
        return Task.Run(() => this.GetCastIssueMessageAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Returns the error message if there is any issue in a Cast session.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: An error message.</returns>
    public async Task<string?> GetCastIssueMessageAsync(CancellationToken cancellationToken = default)
    {
        Response response = await this.ExecuteAsync(GetCastIssueMessageCommand, null, cancellationToken).ConfigureAwait(false);
        return (string?)response.Value;
    }

    /// <summary>
    /// Stops casting from media router to the specified device, if connected.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    [Obsolete("Use StopCastingAsync instead.")]
    public void StopCasting(string deviceName)
    {
        Task.Run(() => this.StopCastingAsync(deviceName)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Stops casting from media router to the specified device, if connected.
    /// </summary>
    /// <param name="deviceName">Name of the target sink (device).</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task StopCastingAsync(string deviceName, CancellationToken cancellationToken = default)
    {
        if (deviceName == null)
        {
            throw new ArgumentNullException(nameof(deviceName), "deviceName must not be null");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters["sinkName"] = deviceName;
        await this.ExecuteAsync(StopCastingCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Disposes of the resources used by the <see cref="ChromiumDriver"/> instance, including any active DevTools session.
    /// </summary>
    /// <param name="disposing">Indicates whether the method is being called from a Dispose method (true) or from a finalizer (false).</param>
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
    /// Asynchronously disposes of the resources used by the <see cref="ChromiumDriver"/> instance, including any active DevTools session.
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

    /// <summary>
    /// Converts options to the capabilities used to start a session.
    /// </summary>
    /// <param name="options">The options to convert.</param>
    /// <returns>The capabilities.</returns>
    private protected static ICapabilities ConvertOptionsToCapabilities(ChromiumOptions options)
    {
        if (options == null)
        {
            throw new ArgumentNullException(nameof(options), "options must not be null");
        }

        return options.ToCapabilities();
    }

    private static ICommandExecutor GenerateDriverServiceCommandExecutor(DriverService service, DriverOptions options, TimeSpan commandTimeout)
    {
        return Task.Run(async () =>
            await GenerateDriverServiceCommandExecutorAsync(service, options, commandTimeout).ConfigureAwait(false))
            .GetAwaiter().GetResult();
    }

    /// <summary>
    /// Starts the driver service and creates an executor that sends commands to it.
    /// </summary>
    /// <param name="service">The service to start.</param>
    /// <param name="options">The options used to locate the browser and driver.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for each command.</param>
    /// <param name="cancellationToken">A token that cancels starting the service.</param>
    /// <returns>A task whose result is the executor.</returns>
    private protected static async Task<ICommandExecutor> GenerateDriverServiceCommandExecutorAsync(DriverService service, DriverOptions options, TimeSpan commandTimeout, CancellationToken cancellationToken = default)
    {
        if (service is null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        if (service.DriverServicePath == null && service.DriverPathFromEnvironment == null)
        {
            DriverFinder finder = new DriverFinder(options);
            string fullServicePath = await finder.GetDriverPathAsync(cancellationToken).ConfigureAwait(false);
            service.DriverServicePath = Path.GetDirectoryName(fullServicePath);
            service.DriverServiceExecutableName = Path.GetFileName(fullServicePath);
            string fullBrowserPath = await finder.GetBrowserPathAsync(cancellationToken).ConfigureAwait(false);
            options.BinaryLocation = fullBrowserPath;
            options.BrowserVersion = null;
        }

        try
        {
            await service.StartAsync(cancellationToken).ConfigureAwait(false);
            return new BiDi.BiDiCommandExecutor(new DriverServiceCommandExecutor(service, commandTimeout), commandTimeout);
        }
        catch
        {
            try
            {
                await service.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                // Ignore exceptions thrown while disposing the service to preserve the original exception.
            }

            throw;
        }
    }
}
