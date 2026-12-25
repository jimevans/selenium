// <copyright file="FederatedCredentialManagementDialog.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.FederatedCredentialManagement;

/// <summary>
/// A FedCM dialog, as it was when it was read.
/// </summary>
/// <remarks>
/// Its properties do not change once it has been read. After the dialog closes, its methods throw
/// <see cref="NoAlertPresentException"/>, and <see cref="IFederatedCredentialManagement.GetDialogAsync"/> returns
/// <see langword="null"/>.
/// </remarks>
public sealed class FederatedCredentialManagementDialog
{
    private readonly WebDriver driver;

    internal FederatedCredentialManagementDialog(WebDriver driver, FederatedCredentialManagementDialogType type, string? title, string? subtitle, IReadOnlyList<FederatedCredentialManagementAccount> accounts)
    {
        this.driver = driver;
        this.Type = type;
        this.Title = title;
        this.Subtitle = subtitle;
        this.Accounts = accounts;
    }

    /// <summary>
    /// Gets the kind of dialog.
    /// </summary>
    public FederatedCredentialManagementDialogType Type { get; }

    /// <summary>
    /// Gets the dialog's title.
    /// </summary>
    public string? Title { get; }

    /// <summary>
    /// Gets the dialog's subtitle, or <see langword="null"/> if it has none.
    /// </summary>
    public string? Subtitle { get; }

    /// <summary>
    /// Gets the accounts that the dialog offers, in the order it shows them.
    /// </summary>
    public IReadOnlyList<FederatedCredentialManagementAccount> Accounts { get; }

    /// <summary>
    /// Chooses an account, as a user would.
    /// </summary>
    /// <param name="index">The account's index in <see cref="Accounts"/>.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the account has been chosen.</returns>
    /// <exception cref="NoAlertPresentException">If the dialog has closed.</exception>
    public async Task SelectAccountAsync(int index, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new() { ["accountIndex"] = index };
        await this.driver.ExecuteAsync(DriverCommand.SelectFedCmAccount, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Clicks the dialog's continue button, as a user would. Only a dialog of type
    /// <see cref="FederatedCredentialManagementDialogType.ConfirmIdpLogin"/> has one.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the button has been clicked.</returns>
    /// <exception cref="NoAlertPresentException">If the dialog has closed or has no continue button.</exception>
    public async Task ClickContinueAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new() { ["dialogButton"] = "ConfirmIdpLoginContinue" };
        await this.driver.ExecuteAsync(DriverCommand.ClickFedCmDialogButton, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Closes the dialog without choosing an account, as a user would.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the dialog has closed.</returns>
    /// <exception cref="NoAlertPresentException">If the dialog has closed already.</exception>
    public async Task CancelAsync(CancellationToken cancellationToken = default)
    {
        await this.driver.ExecuteAsync(DriverCommand.CancelFedCmDialog, null, cancellationToken).ConfigureAwait(false);
    }
}
