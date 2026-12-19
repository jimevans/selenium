// <copyright file="NavigationTests.cs" company="Selenium Committers">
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
public class NavigationTests : BiDiTestFixture
{
    private const string Page = "http://page.test/";

    [TestCase(PageLoadStrategy.Default, "complete")]
    [TestCase(PageLoadStrategy.Eager, "interactive")]
    public async Task ShouldWaitAsFarAsThePageLoadStrategyAsks(PageLoadStrategy strategy, string wait)
    {
        RemoteEnd.PageLoadStrategy = strategy == PageLoadStrategy.Eager ? "eager" : "normal";
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { PageLoadStrategy = strategy });

        await driver.Navigate().GoToUrlAsync(Page);

        JsonObject navigation = RemoteEnd.BiDiCalls.Single(call => call.Method == "browsingContext.navigate").Parameters;
        Assert.That((string)navigation["wait"], Is.EqualTo(wait));
        Assert.That((string)navigation["url"], Is.EqualTo(Page));
    }

    [Test]
    public async Task ShouldAcceptARedirectThatFinishesBeforeTheFirstPageFails()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.Answer("browsingContext.navigate", async _ =>
        {
            await RemoteEnd.SendNavigationEventAsync("navigationStarted", "1");
            await RemoteEnd.SendNavigationEventAsync("navigationStarted", "2");
            await RemoteEnd.SendNavigationEventAsync("load", "2");
            throw new BiDiErrorException("unknown error", "navigation canceled by concurrent navigation");
        });

        Assert.That(async () => await driver.Navigate().GoToUrlAsync(Page), Throws.Nothing);
    }

    [Test]
    public async Task ShouldReportANavigationThatFails()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.Answer("browsingContext.navigate", async _ =>
        {
            await RemoteEnd.SendNavigationEventAsync("navigationStarted", "1");
            await RemoteEnd.SendNavigationEventAsync("navigationFailed", "1");
            throw new BiDiErrorException("unknown error", "net::ERR_NAME_NOT_RESOLVED");
        });

        Assert.That(async () => await driver.Navigate().GoToUrlAsync(Page), Throws.InstanceOf<WebDriverException>().With.Message.Contains("ERR_NAME_NOT_RESOLVED"));
    }

    [Test]
    public async Task ShouldWaitForAPageThatIsStillLoadingBeforeTheNextCommand()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendNavigationEventAsync("navigationStarted", "1");
        await driver.GetWindowHandlesAsync();
        int callsBefore = RemoteEnd.BiDiCalls.Count;

        Task<string> title = driver.GetTitleAsync();
        Assert.That(RemoteEnd.BiDiCalls, Has.Count.EqualTo(callsBefore));
        Assert.That(title.IsCompleted, Is.False);

        await RemoteEnd.SendNavigationEventAsync("load", "1");
        await title;
        Assert.That(RemoteEnd.BiDiCalls, Has.Count.EqualTo(callsBefore + 1));
    }

    [Test]
    public async Task ShouldFailWhenAPageTakesTooLong()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromMilliseconds(50));
        TaskCompletionSource<JsonNode> unanswered = new();
        RemoteEnd.Answer("browsingContext.navigate", _ => unanswered.Task);

        Assert.That(async () => await driver.Navigate().GoToUrlAsync(Page), Throws.InstanceOf<WebDriverTimeoutException>());
    }

    [Test]
    public async Task ShouldFailWhenAScriptTakesTooLong()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromMilliseconds(50));
        TaskCompletionSource<JsonNode> unanswered = new();
        RemoteEnd.Answer("script.callFunction", _ => unanswered.Task);

        Assert.That(async () => await driver.ExecuteScriptAsync("while (true);"), Throws.InstanceOf<WebDriverTimeoutException>());
    }
}
