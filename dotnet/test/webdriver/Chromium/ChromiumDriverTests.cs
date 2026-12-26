// <copyright file="ChromiumDriverTests.cs" company="Selenium Committers">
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

using System.Globalization;
using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests.Chromium;

[TestFixture]
[IgnoreBrowser(Browser.Firefox, "Tests the Chromium driver")]
[IgnoreBrowser(Browser.IE, "Tests the Chromium driver")]
[IgnoreBrowser(Browser.Safari, "Tests the Chromium driver")]
public class ChromiumDriverTests : DriverTestFixture
{
    [Test]
    public void ShouldReportTheBrowserAndNoImplicitWaitByDefault()
    {
        string expectedName = EnvironmentManager.Instance.Browser == Browser.Chrome ? "chrome" : "MicrosoftEdge";

        Assert.That(((IHasCapabilities)Driver).Capabilities.GetCapability("browserName"), Is.EqualTo(expectedName));
        Assert.That(Driver.Manage().Timeouts().ImplicitWait, Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public async Task ShouldUseTheImplicitWaitTimeoutOfTheOptions()
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => options.ImplicitWaitTimeout = TimeSpan.FromMilliseconds(1));
        try
        {
            Assert.That(driver.Manage().Timeouts().ImplicitWait, Is.EqualTo(TimeSpan.FromMilliseconds(1)));
        }
        finally
        {
            await driver.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldListCastSinks()
    {
        ChromiumDriver driver = (ChromiumDriver)Driver;

        // Chrome may find no sinks, as on a build machine, but it must still answer.
        List<Dictionary<string, string>> sinks = await driver.GetCastSinksAsync();

        Assert.That(sinks, Is.Not.Null);
        if (sinks.Count > 0)
        {
            string deviceName = sinks[0]["name"];
            await driver.StartTabMirroringAsync(deviceName);
            await driver.StopCastingAsync(deviceName);
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldManageNetworkConditions()
    {
        ChromiumDriver driver = (ChromiumDriver)Driver;

        await driver.SetNetworkConditionsAsync(new ChromiumNetworkConditions { Latency = TimeSpan.FromMilliseconds(200) });
        Assert.That((await driver.GetNetworkConditionsAsync()).Latency, Is.EqualTo(TimeSpan.FromMilliseconds(200)));

        await driver.ClearNetworkConditionsAsync();
        Assert.That(
            async () => await driver.GetNetworkConditionsAsync(),
            Throws.InstanceOf<WebDriverException>().With.Message.Contains("network conditions must be set before it can be retrieved"));
    }

    [Test]
    public async Task ShouldExecuteCdpCommands()
    {
        ChromiumDriver driver = (ChromiumDriver)Driver;

        await driver.ExecuteCdpCommandAsync("Page.navigate", new Dictionary<string, object> { ["url"] = Urls.SimpleTestPage });

        // Page.navigate returns once the browser has the response, before the page has loaded.
        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Hello WebDriver", TimeSpan.FromSeconds(30), "The page did not load");
    }

    [Test]
    public async Task ShouldKeepWhatACdpCommandSetsInItsWindow()
    {
        const string GetState = "return window.added + ' ' + location.hostname";
        ChromiumDriver driver = (ChromiumDriver)Driver;
        string window = await driver.GetCurrentWindowHandleAsync();
        await driver.ExecuteCdpCommandAsync("Page.enable", []);
        await driver.ExecuteCdpCommandAsync("Page.addScriptToEvaluateOnNewDocument", new Dictionary<string, object> { ["source"] = "window.added = 'cheese'" });

        // The second address is another site, which the browser can give another process.
        await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await driver.ExecuteScriptAsync(GetState), Does.StartWith("cheese "));
        await driver.Navigate().GoToUrlAsync(Urls.WhereElseIs("simpleTest.html"));
        Assert.That(await driver.ExecuteScriptAsync(GetState), Does.StartWith("cheese "));

        await driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        try
        {
            await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
            Assert.That(await driver.ExecuteScriptAsync(GetState), Does.StartWith("undefined "));
        }
        finally
        {
            await driver.CloseAsync();
            await driver.SwitchTo().WindowAsync(window);
            await CreateFreshDriverAsync();
        }
    }

    [Test]
    public async Task ShouldKeepWorkingAfterCdpCommandsDisableDomains()
    {
        // Over classic HTTP, chromedriver runs these in the CDP session it needs itself, and then cannot navigate.
        RequireBiDi();
        ChromiumDriver driver = (ChromiumDriver)Driver;
        foreach (string domain in new[] { "Network", "Page", "Runtime" })
        {
            await driver.ExecuteCdpCommandAsync(domain + ".disable", []);
        }

        await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldLeaveAnAlertThatACdpCommandOpensToTheUser()
    {
        RequireBiDi();
        ChromiumDriver driver = (ChromiumDriver)Driver;
        await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        object result = await driver.ExecuteCdpCommandAsync("Runtime.evaluate", new Dictionary<string, object> { ["expression"] = "alert('cheese')" });

        Assert.That(result, Is.Null);
        IAlert alert = await driver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo("cheese"));
        await alert.DismissAsync();
        Assert.That(await driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldStartWhenTheCultureIsArabic()
    {
        // Java once wrote the driver's port with the culture's digits, so the driver never started in an Arabic culture.
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ar-EG");
        try
        {
            IWebDriver driver = await CreateDriverInstanceAsync();
            try
            {
                await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
                Assert.That(await driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
            }
            finally
            {
                await driver.QuitAsync();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
