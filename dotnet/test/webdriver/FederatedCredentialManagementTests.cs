// <copyright file="FederatedCredentialManagementTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.FederatedCredentialManagement;

namespace OpenQA.Selenium.Tests;

[TestFixture]
[IgnoreBrowser(Browser.Firefox, "Firefox does not support FedCM automation")]
[IgnoreBrowser(Browser.IE, "IE does not support FedCM")]
[IgnoreBrowser(Browser.Safari, "Safari does not support FedCM automation")]
public class FederatedCredentialManagementTests : DriverTestFixture
{
    private static readonly TimeSpan DialogTimeout = TimeSpan.FromSeconds(30);

    [Test]
    public async Task ShouldCancelTheDialog()
    {
        await WithDialogAsync(async (driver, dialog) =>
        {
            await dialog.CancelAsync();

            await WaitForAsync(async () => await driver.FederatedCredentialManagement.GetDialogAsync() is null, DialogTimeout, "The dialog did not close");
            Assert.That(async () => await dialog.CancelAsync(), Throws.InstanceOf<NoAlertPresentException>());
        });
    }

    [Test]
    public async Task ShouldSelectAnAccount()
    {
        await WithDialogAsync(async (driver, dialog) =>
        {
            Assert.That(dialog.Accounts, Has.Count.EqualTo(2));

            await dialog.SelectAccountAsync(1);

            await WaitForAsync(async () => await driver.FederatedCredentialManagement.GetDialogAsync() is null, DialogTimeout, "The dialog did not close");
        });
    }

    [Test]
    public async Task ShouldListTheAccounts()
    {
        await WithDialogAsync((driver, dialog) =>
        {
            Assert.That(dialog.Accounts, Has.Count.EqualTo(2));
            AssertAccount(dialog.Accounts[0], "1234", "john_doe@idp.example", "John Doe", "John", "https://idp.example/profile/123");
            AssertAccount(dialog.Accounts[1], "5678", "aisha@idp.example", "Aisha Ahmad", "Aisha", "https://idp.example/profile/567");
            return Task.CompletedTask;
        });
    }

    private static void AssertAccount(FederatedCredentialManagementAccount account, string id, string email, string name, string givenName, string pictureUrl)
    {
        Assert.That(account.AccountId, Is.EqualTo(id));
        Assert.That(account.Email, Is.EqualTo(email));
        Assert.That(account.Name, Is.EqualTo(name));
        Assert.That(account.GivenName, Is.EqualTo(givenName));
        Assert.That(account.PictureUrl, Is.EqualTo(pictureUrl));
        Assert.That(account.IdpConfigUrl, Does.EndWith("/fedcm/config.json"));

        // The client ID that the page asks for is not among the account's approved clients.
        Assert.That(account.LoginState, Is.EqualTo(FederatedCredentialManagementLoginState.SignUp));
        Assert.That(account.TermsOfServiceUrl, Is.EqualTo("https://rp.example/terms_of_service.html"));
        Assert.That(account.PrivacyPolicyUrl, Is.EqualTo("https://rp.example/privacy_policy.html"));
    }

    private async Task WithDialogAsync(Func<WebDriver, FederatedCredentialManagementDialog, Task> test)
    {
        string page = Urls.WhereIsSecure("fedcm/fedcm_async.html");
        int securePort = new Uri(page).Port;
        WebDriver driver = (WebDriver)await CreateDriverInstanceAsync(configureOptions: options =>
        {
            // The identity provider is the test server, which is neither on port 443 nor known to Chrome.
            ChromiumOptions chromiumOptions = (ChromiumOptions)options;
            chromiumOptions.AddArgument("--enable-fedcm-without-well-known-enforcement");
            chromiumOptions.AddArgument($"host-resolver-rules=MAP localhost:443 localhost:{securePort}");
        });
        try
        {
            await driver.Navigate().GoToUrlAsync(page);
            Assert.That(await driver.FederatedCredentialManagement.GetDialogAsync(), Is.Null);
            await driver.FederatedCredentialManagement.SetDelayEnabledAsync(false);

            await (await driver.FindElementAsync(By.Id("triggerButton"))).ClickAsync();
            FederatedCredentialManagementDialog dialog = await WaitForAsync(() => driver.FederatedCredentialManagement.GetDialogAsync(), DialogTimeout, "No FedCM dialog opened");

            Assert.That(dialog.Type, Is.EqualTo(FederatedCredentialManagementDialogType.AccountChooser));
            Assert.That(dialog.Title, Does.Contain("Sign in to"));
            Assert.That(dialog.Subtitle, Is.Null);
            await test(driver, dialog);
        }
        finally
        {
            await driver.QuitAsync();
        }
    }
}
