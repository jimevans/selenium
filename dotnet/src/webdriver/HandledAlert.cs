// <copyright file="HandledAlert.cs" company="Selenium Committers">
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
using WebDriverBiDi.BrowsingContext;

namespace OpenQA.Selenium;

/// <summary>
/// An alert that an alert handler is called for. It acts on that alert, whichever window the driver is using, and
/// keeps working after the handler returns, until the alert closes.
/// </summary>
public sealed class HandledAlert
{
    private readonly AlertHandlers owner;
    private readonly BrowserState.Prompt prompt;

    internal HandledAlert(AlertHandlers owner, BrowserState.Prompt prompt)
    {
        this.owner = owner;
        this.prompt = prompt;
        this.Type = prompt.Type switch
        {
            UserPromptType.Confirm => AlertType.Confirm,
            UserPromptType.Prompt => AlertType.Prompt,
            UserPromptType.BeforeUnload => AlertType.BeforeUnload,
            _ => AlertType.Alert,
        };
    }

    /// <summary>
    /// Gets the kind of alert.
    /// </summary>
    public AlertType Type { get; }

    /// <summary>
    /// Gets the alert's message. A <see cref="AlertType.BeforeUnload"/> prompt shows the browser's own message, which
    /// can be empty.
    /// </summary>
    public string Text => this.prompt.Message;

    /// <summary>
    /// Gets the text a <see cref="AlertType.Prompt"/> starts with, or <see langword="null"/>.
    /// </summary>
    public string? DefaultValue => this.prompt.DefaultValue;

    /// <summary>
    /// Gets the handle of the window the alert blocks.
    /// </summary>
    public string WindowHandle => this.prompt.WindowId;

    /// <summary>
    /// Types text into a <see cref="AlertType.Prompt"/>. It is sent when the prompt is accepted.
    /// </summary>
    /// <param name="keysToSend">The text.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the text has been stored.</returns>
    /// <exception cref="NoAlertPresentException">If the alert has closed.</exception>
    /// <exception cref="ElementNotInteractableException">If the alert is not a prompt.</exception>
    public Task SendKeysAsync(string keysToSend, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(keysToSend);
        cancellationToken.ThrowIfCancellationRequested();
        this.owner.TypeInto(this.prompt, keysToSend);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Accepts the alert. A prompt submits the text typed into it, or else its default value.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the alert has closed.</returns>
    /// <exception cref="NoAlertPresentException">If the alert has closed.</exception>
    public Task AcceptAsync(CancellationToken cancellationToken = default)
    {
        return this.owner.CloseAsync(this.prompt, true, cancellationToken);
    }

    /// <summary>
    /// Dismisses the alert. Dismissing a <see cref="AlertType.BeforeUnload"/> prompt stays on the page, and the
    /// navigation that asked returns normally.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the alert has closed.</returns>
    /// <exception cref="NoAlertPresentException">If the alert has closed.</exception>
    public Task DismissAsync(CancellationToken cancellationToken = default)
    {
        return this.owner.CloseAsync(this.prompt, false, cancellationToken);
    }
}
