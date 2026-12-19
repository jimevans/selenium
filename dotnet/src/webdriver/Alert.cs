// <copyright file="Alert.cs" company="Selenium Committers">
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
/// Defines the interface through which the user can manipulate JavaScript alerts.
/// </summary>
internal class Alert : IAlert
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="Alert"/> class.
    /// </summary>
    /// <param name="driver">The <see cref="WebDriver"/> for which the alerts will be managed.</param>
    public Alert(WebDriver driver)
    {
        this.driver = driver;
    }

    /// <summary>
    /// Gets the text of the alert.
    /// </summary>
    [Obsolete("Use GetTextAsync instead.")]
    public string? Text => Task.Run(() => this.GetTextAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets the text of the alert.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        Response commandResponse = await this.driver.ExecuteAsync(DriverCommand.GetAlertText, null, cancellationToken).ConfigureAwait(false);
        return (string?)commandResponse.Value;
    }

    /// <summary>
    /// Dismisses the alert.
    /// </summary>
    [Obsolete("Use DismissAsync instead.")]
    public void Dismiss()
    {
        Task.Run(() => this.DismissAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Dismisses the alert.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task DismissAsync(CancellationToken cancellationToken = default)
    {
        await this.driver.ExecuteAsync(DriverCommand.DismissAlert, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Accepts the alert.
    /// </summary>
    [Obsolete("Use AcceptAsync instead.")]
    public void Accept()
    {
        Task.Run(() => this.AcceptAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Accepts the alert.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AcceptAsync(CancellationToken cancellationToken = default)
    {
        await this.driver.ExecuteAsync(DriverCommand.AcceptAlert, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends keys to the alert.
    /// </summary>
    /// <param name="keysToSend">The keystrokes to send.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="keysToSend" /> is <see langword="null"/>.</exception>
    [Obsolete("Use SendKeysAsync instead.")]
    public void SendKeys(string keysToSend)
    {
        Task.Run(() => this.SendKeysAsync(keysToSend)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Sends keys to the alert.
    /// </summary>
    /// <param name="keysToSend">The keystrokes to send.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="keysToSend" /> is <see langword="null"/>.</exception>
    public async Task SendKeysAsync(string keysToSend, CancellationToken cancellationToken = default)
    {
        if (keysToSend is null)
        {
            throw new ArgumentNullException(nameof(keysToSend), "Keys to send must not be null.");
        }

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("text", keysToSend);

        await this.driver.ExecuteAsync(DriverCommand.SetAlertValue, parameters, cancellationToken).ConfigureAwait(false);
    }
}
