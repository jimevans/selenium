// <copyright file="FirefoxDriverConcurrentTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Firefox;

namespace OpenQA.Selenium.Tests.Firefox;

[TestFixture]
[IgnoreBrowser(Browser.Chrome, "Tests running Firefox drivers side by side")]
[IgnoreBrowser(Browser.Edge, "Tests running Firefox drivers side by side")]
[IgnoreBrowser(Browser.IE, "Tests running Firefox drivers side by side")]
[IgnoreBrowser(Browser.Safari, "Tests running Firefox drivers side by side")]
public class FirefoxDriverConcurrentTests : DriverTestFixture
{
    [Test]
    public async Task ShouldStartTwoDriversAtTheSameTime()
    {
        Task<IWebDriver> first = Task.Run(() => CreateDriverInstanceAsync());
        Task<IWebDriver> second = Task.Run(() => CreateDriverInstanceAsync());
        try
        {
            await Task.WhenAll(first, second);
            await Task.WhenAll(
                first.Result.Navigate().GoToUrlAsync(Urls.FormsPage),
                second.Result.Navigate().GoToUrlAsync(Urls.XhtmlTestPage));

            Assert.That(await first.Result.GetUrlAsync(), Is.EqualTo(Urls.FormsPage));
            Assert.That(await second.Result.GetUrlAsync(), Is.EqualTo(Urls.XhtmlTestPage));
        }
        finally
        {
            await QuitAllAsync(first, second);
        }
    }

    [Test]
    public async Task ShouldRunSeveralDriversConcurrently()
    {
        List<Task<IWebDriver>> starts = Enumerable.Range(0, 5).Select(_ => Task.Run(() => CreateDriverInstanceAsync())).ToList();
        try
        {
            IWebDriver[] drivers = [Driver, .. await Task.WhenAll(starts)];

            await Task.WhenAll(drivers.Select(TypeIntoAFieldAsync));
        }
        finally
        {
            await QuitAllAsync([.. starts]);
        }
    }

    [Test]
    public async Task ShouldUseTheSameProfileMoreThanOnce()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("browser.startup.homepage", Urls.FormsPage);

        // The second driver would fail to start if it shared the first one's profile directory or port.
        Task<IWebDriver> first = CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
        Task<IWebDriver> second = null;
        try
        {
            await first;
            second = CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
            await second;
        }
        finally
        {
            await QuitAllAsync(first, second);
        }
    }

    [Test]
    public async Task ShouldGiveEachDriverItsOwnBiDiPort()
    {
        Task<IWebDriver> first = CreateDriverInstanceAsync(configureOptions: options => options.UseWebSocketUrl = true);
        Task<IWebDriver> second = CreateDriverInstanceAsync(configureOptions: options => options.UseWebSocketUrl = true);
        try
        {
            await Task.WhenAll(first, second);

            Uri firstAddress = new Uri((string)((IHasCapabilities)first.Result).Capabilities.GetCapability("webSocketUrl"));
            Uri secondAddress = new Uri((string)((IHasCapabilities)second.Result).Capabilities.GetCapability("webSocketUrl"));

            Assert.That(secondAddress.Port, Is.Not.EqualTo(firstAddress.Port));
        }
        finally
        {
            await QuitAllAsync(first, second);
        }
    }

    private static async Task QuitAllAsync(params Task<IWebDriver>[] starts)
    {
        foreach (Task<IWebDriver> start in starts.Where(start => start is not null))
        {
            try
            {
                await (await start).QuitAsync();
            }
            catch (WebDriverException)
            {
                // A driver that did not start has nothing to quit, and the test has already failed.
            }
        }
    }

    private async Task TypeIntoAFieldAsync(IWebDriver driver)
    {
        await driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement field = await driver.FindElementAsync(By.Id("working"));
        for (int round = 0; round < 5; round++)
        {
            string text = Guid.NewGuid().ToString("N");
            await field.ClearAsync();
            await field.SendKeysAsync(text);

            Assert.That(await field.GetDomPropertyAsync("value"), Is.EqualTo(text));
        }
    }
}
