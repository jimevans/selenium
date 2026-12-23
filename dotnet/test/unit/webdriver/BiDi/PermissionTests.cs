// <copyright file="PermissionTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class PermissionTests : BiDiTestFixture
{
    [SetUp]
    public void AnswerCommands()
    {
        RemoteEnd.Answer("permissions.setPermission", new JsonObject());
    }

    [Test]
    public async Task ShouldSetAPermissionForTheOriginOfTheCurrentPage()
    {
        ShowPage("http://example.com:8080/some/page?query");
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.SetPermissionAsync("geolocation", PermissionState.Granted);

        JsonObject parameters = GetPermissionCall();
        Assert.That(parameters["descriptor"].ToJsonString(), Is.EqualTo("""{"name":"geolocation"}"""));
        Assert.That((string)parameters["state"], Is.EqualTo("granted"));
        Assert.That((string)parameters["origin"], Is.EqualTo("http://example.com:8080"));
    }

    [Test]
    public async Task ShouldSetAPermissionForANamedOrigin()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.SetPermissionAsync("notifications", PermissionState.Denied, "https://other.example");

        JsonObject parameters = GetPermissionCall();
        Assert.That((string)parameters["state"], Is.EqualTo("denied"));
        Assert.That((string)parameters["origin"], Is.EqualTo("https://other.example"));
    }

    [Test]
    public async Task ShouldNotSetAPermissionForAPageWithoutAnOrigin()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(
            async () => await driver.SetPermissionAsync("geolocation", PermissionState.Prompt),
            Throws.InstanceOf<WebDriverException>().With.Message.Contains("has no origin"));
        Assert.That(RemoteEnd.BiDiCalls.Any(call => call.Method == "permissions.setPermission"), Is.False);
    }

    [Test]
    public async Task ShouldUseBiDiForACommandTheBrowserDriverAlsoRegisters()
    {
        // Chrome's driver registers this command with an HTTP end point of its own.
        ShowPage("http://example.com/");
        RemoteWebDriver driver = await CreateDriverAsync();
        driver.RegisterCustomDriverCommand("setPermission", new HttpCommandInfo(HttpCommandInfo.PostCommand, "/session/{sessionId}/permissions"));

        await driver.ExecuteCustomDriverCommandAsync("setPermission", new() { ["descriptor"] = new Dictionary<string, object> { ["name"] = "geolocation" }, ["state"] = "granted" });

        Assert.That((string)GetPermissionCall()["origin"], Is.EqualTo("http://example.com"));
        Assert.That(RemoteEnd.HttpCalls.Any(call => call.Path.EndsWith("/permissions")), Is.False);
    }

    [Test]
    public async Task ShouldUseThePermissionsEndPointWithoutBiDi()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        await driver.SetPermissionAsync("geolocation", PermissionState.Granted);

        HttpCall call = RemoteEnd.HttpCalls.Single(call => call.Path.EndsWith("/permissions"));
        Assert.That(call.Body.ToJsonString(), Is.EqualTo("""{"descriptor":{"name":"geolocation"},"state":"granted"}"""));
    }

    [Test]
    public async Task ShouldNotNameAnOriginWithoutBiDi()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(
            async () => await driver.SetPermissionAsync("geolocation", PermissionState.Granted, "https://other.example"),
            Throws.TypeOf<WebDriverException>());
        Assert.That(RemoteEnd.HttpCalls.Any(call => call.Path.EndsWith("/permissions")), Is.False);
    }

    private void ShowPage(string url)
    {
        JsonObject context = new()
        {
            ["context"] = FakeRemoteEnd.Window,
            ["url"] = url,
            ["userContext"] = "default",
            ["clientWindow"] = "client-1",
            ["originalOpener"] = null,
            ["children"] = new JsonArray(),
            ["parent"] = null,
        };
        RemoteEnd.Answer("browsingContext.getTree", new JsonObject { ["contexts"] = new JsonArray(context) });
    }

    private JsonObject GetPermissionCall()
    {
        return RemoteEnd.BiDiCalls.Single(call => call.Method == "permissions.setPermission").Parameters;
    }
}
