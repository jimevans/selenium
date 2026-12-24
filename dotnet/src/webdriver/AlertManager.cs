// <copyright file="AlertManager.cs" company="Selenium Committers">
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

using OpenQA.Selenium.BiDi;

namespace OpenQA.Selenium;

/// <summary>
/// Adds and removes alert handlers, following draft decision record 18283.
/// </summary>
internal sealed class AlertManager : IAlerts
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="AlertManager"/> class.
    /// </summary>
    /// <param name="driver">The driver whose session the handlers are for.</param>
    public AlertManager(WebDriver driver)
    {
        this.driver = driver;
    }

    /// <inheritdoc/>
    public Task<AlertHandler> AddHandlerAsync(Action<HandledAlert> handler, AlertHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddHandlerAsync(alert => RunSynchronously(handler, alert), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<AlertHandler> AddHandlerAsync(Func<HandledAlert, Task> handler, AlertHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        options ??= new AlertHandlerOptions();
        if (options.WindowHandle is not null && options.UserContext is not null)
        {
            throw new ArgumentException("An alert handler can be for a window or for a user context, but not both.", nameof(options));
        }

        BiDiSession session = this.GetSession();
        if (options.WindowHandle is { } window && !session.State.IsWindow(window))
        {
            throw new NoSuchWindowException("There is no window with the handle that the alert handler is for.");
        }

        AlertHandler added = session.Alerts.Add(handler, options.WindowHandle, options.UserContext);
        added.Remover = () => this.RemoveHandlerAsync(added);
        return Task.FromResult(added);
    }

    /// <inheritdoc/>
    public Task RemoveHandlerAsync(AlertHandler handler, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        if (!this.GetSession().Alerts.Remove(handler))
        {
            throw new ArgumentException("There is no such alert handler.", nameof(handler));
        }

        return Task.CompletedTask;
    }

    private static Task RunSynchronously(Action<HandledAlert> handler, HandledAlert alert)
    {
        handler(alert);
        return Task.CompletedTask;
    }

    private BiDiSession GetSession()
    {
        return (this.driver.CommandExecutor as BiDiCommandExecutor)?.Session
            ?? throw new WebDriverException("Alert handlers need a session that uses WebDriver BiDi.");
    }
}
