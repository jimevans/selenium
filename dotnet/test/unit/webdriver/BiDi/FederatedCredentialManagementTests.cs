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

using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.FederatedCredentialManagement;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class FederatedCredentialManagementTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldReadTheDialogOverHttp()
    {
        // FedCM has no BiDi module, so even a BiDi session reads the dialog over HTTP.
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.HttpValues["/fedcm/getdialogtype"] = "AccountChooser";
        RemoteEnd.HttpValues["/fedcm/gettitle"] = new JsonObject { ["title"] = "Sign in to localhost" };
        RemoteEnd.HttpValues["/fedcm/accountlist"] = new JsonArray(
            new JsonObject { ["accountId"] = "1234", ["email"] = "john_doe@idp.example", ["name"] = "John Doe", ["givenName"] = "John", ["idpConfigUrl"] = "https://localhost/fedcm/config.json", ["loginState"] = "SignUp" },
            new JsonObject { ["accountId"] = "5678", ["email"] = "aisha@idp.example", ["name"] = "Aisha Ahmad", ["idpConfigUrl"] = "https://localhost/fedcm/config.json", ["loginState"] = "SignIn" });

        FederatedCredentialManagementDialog dialog = await driver.FederatedCredentialManagement.GetDialogAsync();

        Assert.That(dialog.Type, Is.EqualTo(FederatedCredentialManagementDialogType.AccountChooser));
        Assert.That(dialog.Title, Is.EqualTo("Sign in to localhost"));
        Assert.That(dialog.Subtitle, Is.Null);
        Assert.That(dialog.Accounts, Is.EqualTo(new[]
        {
            new FederatedCredentialManagementAccount("1234", "john_doe@idp.example", "John Doe", "John", null, "https://localhost/fedcm/config.json", FederatedCredentialManagementLoginState.SignUp, null, null),
            new FederatedCredentialManagementAccount("5678", "aisha@idp.example", "Aisha Ahmad", null, null, "https://localhost/fedcm/config.json", FederatedCredentialManagementLoginState.SignIn, null, null),
        }));
        Assert.That(
            RemoteEnd.HttpCalls.Where(call => call.Path.Contains("/fedcm/")).Select(call => call.Method + " " + call.Path.Substring(call.Path.IndexOf("/fedcm/", StringComparison.Ordinal))),
            Is.EqualTo(new[] { "GET /fedcm/getdialogtype", "GET /fedcm/gettitle", "GET /fedcm/accountlist" }));
    }

    [Test]
    public async Task ShouldReportNoDialogWhenTheBrowserHasNone()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.HttpValues["/fedcm/getdialogtype"] = new JsonObject { ["error"] = "no such alert", ["message"] = "no FedCM dialog" };

        Assert.That(await driver.FederatedCredentialManagement.GetDialogAsync(), Is.Null);
    }

    [Test]
    public async Task ShouldReportAKindOfDialogItDoesNotKnowAsOther()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.HttpValues["/fedcm/getdialogtype"] = "SomethingNew";

        Assert.That((await driver.FederatedCredentialManagement.GetDialogAsync()).Type, Is.EqualTo(FederatedCredentialManagementDialogType.Other));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldSendTheParametersThatTheSpecGives(bool offersBiDi)
    {
        RemoteEnd.OffersBiDi = offersBiDi;
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.HttpValues["/fedcm/getdialogtype"] = "ConfirmIdpLogin";

        await driver.FederatedCredentialManagement.SetDelayEnabledAsync(false);
        await driver.FederatedCredentialManagement.ResetCooldownAsync();
        FederatedCredentialManagementDialog dialog = await driver.FederatedCredentialManagement.GetDialogAsync();
        await dialog.SelectAccountAsync(1);
        await dialog.ClickContinueAsync();
        await dialog.CancelAsync();

        string[] sent = RemoteEnd.HttpCalls
            .Where(call => call.Method == "POST" && call.Path.Contains("/fedcm/"))
            .Select(call => call.Path.Substring(call.Path.IndexOf("/fedcm/", StringComparison.Ordinal)) + " " + (call.Body?.ToJsonString() ?? "{}"))
            .ToArray();
        Assert.That(sent, Is.EqualTo(new[]
        {
            "/fedcm/setdelayenabled {\"enabled\":false}",
            "/fedcm/resetcooldown {}",
            "/fedcm/selectaccount {\"accountIndex\":1}",
            "/fedcm/clickdialogbutton {\"dialogButton\":\"ConfirmIdpLoginContinue\"}",
            "/fedcm/canceldialog {}",
        }));
    }
}
