// <copyright file="SessionStartTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;
using OpenQA.Selenium.Safari;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class SessionStartTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldAskForBiDiForChrome()
    {
        await CreateDriverAsync(new ChromeOptions());

        Assert.That((bool)GetCapabilities(RemoteEnd.NewSessions.Single())["webSocketUrl"], Is.True);
    }

    [Test]
    public async Task ShouldAskForBiDiForFirefox()
    {
        await CreateDriverAsync(new FirefoxOptions());

        Assert.That((bool)GetCapabilities(RemoteEnd.NewSessions.Single())["webSocketUrl"], Is.True);
    }

    [Test]
    public async Task ShouldAskForBiDiForEdge()
    {
        await CreateDriverAsync(new EdgeOptions());

        Assert.That((bool)GetCapabilities(RemoteEnd.NewSessions.Single())["webSocketUrl"], Is.True);
    }

    [Test]
    public async Task ShouldNotAskForBiDiForSafari()
    {
        await CreateDriverAsync(new SafariOptions());

        Assert.That(GetCapabilities(RemoteEnd.NewSessions.Single()).ContainsKey("webSocketUrl"), Is.False);
    }

    [Test]
    public async Task ShouldUseHttpWhenTheUserTurnsBiDiOff()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        await driver.GetTitleAsync();

        Assert.That(RemoteEnd.HttpCalls.Last().Path, Does.EndWith("/title"));
        Assert.That(RemoteEnd.BiDiCalls, Is.Empty);
    }

    [Test]
    public async Task ShouldUseBiDiWhenTheServerOffersIt()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.AnswerScripts("a title");

        Assert.That(await driver.GetTitleAsync(), Is.EqualTo("a title"));
        Assert.That(RemoteEnd.HttpCalls.Select(call => call.Path), Has.None.EndsWith("/title"));
    }

    [Test]
    public async Task ShouldStartAClassicSessionWhenTheServerDoesNotOfferBiDi()
    {
        RemoteEnd.OffersBiDi = false;

        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Accept });
        await driver.GetTitleAsync();

        // The first session was told to ignore prompts, so it is replaced by one that is not.
        Assert.That(
            RemoteEnd.HttpCalls.Select(call => $"{call.Method} {call.Path}"),
            Is.EqualTo(new[] { "POST /session", "DELETE /session/session-1", "POST /session", "GET /session/session-2/title" }));
        Assert.That((string)GetCapabilities(RemoteEnd.NewSessions[1])["unhandledPromptBehavior"], Is.EqualTo("accept"));
    }

    [Test]
    public void ShouldFailAndEndTheSessionWhenTheConnectionCannotBeOpened()
    {
        RemoteEnd.AcceptsConnections = false;

        Assert.That(async () => await CreateDriverAsync(), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi connection"));
        Assert.That(RemoteEnd.HttpCalls.Last().Method, Is.EqualTo("DELETE"));
    }

    [Test]
    public async Task ShouldReportThePromptBehaviorTheUserAskedFor()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Accept });

        // "ignore" alone would let browsers accept beforeunload prompts themselves.
        JsonNode sent = GetCapabilities(RemoteEnd.NewSessions.Single())["unhandledPromptBehavior"];
        Assert.That((string)sent["default"], Is.EqualTo("ignore"));
        Assert.That((string)sent["beforeUnload"], Is.EqualTo("ignore"));
        Assert.That(driver.Capabilities.GetCapability("unhandledPromptBehavior"), Is.EqualTo("accept"));
    }

    [Test]
    public async Task ShouldEndTheSessionOverHttp()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.QuitAsync();

        Assert.That(RemoteEnd.HttpCalls.Last(), Has.Property("Method").EqualTo("DELETE").And.Property("Path").EqualTo("/session/session-1"));
    }

    private static JsonObject GetCapabilities(HttpCall newSession)
    {
        return (JsonObject)newSession.Body["capabilities"]["firstMatch"][0];
    }
}
