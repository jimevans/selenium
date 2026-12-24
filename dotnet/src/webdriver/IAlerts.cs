// <copyright file="IAlerts.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// Adds and removes handlers that are called for alerts as they open, in sessions that use WebDriver BiDi.
/// </summary>
/// <remarks>
/// <para>Only the newest handler that applies to an alert's window is called. Removing it hands its alerts back to the
/// one added before it; once no handler applies to a window, its alerts follow the session's unhandled prompt behavior
/// again. In a window that a handler applies to, that behavior is off, and the handler is also called for
/// <see cref="AlertType.BeforeUnload"/> prompts.</para>
/// <para>A command waits while a handler runs for an alert in its window. If the handler closes the alert, the command
/// that opened it carries on: a script that opened a confirm returns its answer. An alert the handler leaves open is
/// treated as if the behavior were "ignore": <see cref="ITargetLocator.AlertAsync"/> can act on it, and other commands
/// fail with <see cref="UnhandledAlertException"/>.</para>
/// <para>A handler should act only through the <see cref="HandledAlert"/> it is given. A driver command it sends for
/// the alert's window fails at once with <see cref="UnhandledAlertException"/>, because the alert blocks the window.
/// A handler that waits for something that waits for the handler, such as for the test to act on the alert, cannot
/// finish: the command waiting for it gives up after the driver's command timeout, with
/// <see cref="WebDriverTimeoutException"/>, and the alert is then treated as left open.</para>
/// <para>An exception a handler throws is thrown by the command that was waiting for it, or else by the next one.</para>
/// </remarks>
public interface IAlerts
{
    /// <summary>
    /// Adds a handler that is called for each alert as it opens.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which alerts to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The handler's identity, which removes it when disposed.</returns>
    /// <exception cref="ArgumentException">If the options name both a window and a user context.</exception>
    /// <exception cref="NoSuchWindowException">If there is no window with the handle the options name.</exception>
    /// <exception cref="WebDriverException">If the session does not use WebDriver BiDi.</exception>
    Task<AlertHandler> AddHandlerAsync(Action<HandledAlert> handler, AlertHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is called for each alert as it opens.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which alerts to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The handler's identity, which removes it when disposed.</returns>
    /// <exception cref="ArgumentException">If the options name both a window and a user context.</exception>
    /// <exception cref="NoSuchWindowException">If there is no window with the handle the options name.</exception>
    /// <exception cref="WebDriverException">If the session does not use WebDriver BiDi.</exception>
    Task<AlertHandler> AddHandlerAsync(Func<HandledAlert, Task> handler, AlertHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler. An alert it is already handling is not affected.
    /// </summary>
    /// <param name="handler">The handler's identity.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it has been removed.</returns>
    /// <exception cref="ArgumentException">If there is no such handler.</exception>
    Task RemoveHandlerAsync(AlertHandler handler, CancellationToken cancellationToken = default);
}
