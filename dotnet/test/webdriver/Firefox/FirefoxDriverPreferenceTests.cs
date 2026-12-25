// <copyright file="FirefoxDriverPreferenceTests.cs" company="Selenium Committers">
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

using System.IO;
using OpenQA.Selenium.Firefox;

namespace OpenQA.Selenium.Tests.Firefox;

[TestFixture]
[IgnoreBrowser(Browser.Chrome, "Tests Firefox preferences")]
[IgnoreBrowser(Browser.Edge, "Tests Firefox preferences")]
[IgnoreBrowser(Browser.IE, "Tests Firefox preferences")]
[IgnoreBrowser(Browser.Safari, "Tests Firefox preferences")]
public class FirefoxDriverPreferenceTests : DriverTestFixture
{
    [Test]
    public async Task ShouldUseThePreferencesOfTheOptions()
    {
        await AssertStartsOnAsync("XHTML Test Page", options =>
        {
            options.SetPreference("browser.startup.page", 1);
            options.SetPreference("browser.startup.homepage", Urls.XhtmlTestPage);
        });
    }

    [Test]
    public async Task ShouldLetThePreferencesOfTheOptionsOverrideTheProfile()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("browser.startup.page", 1);
        profile.SetPreference("browser.startup.homepage", Urls.XhtmlTestPage);

        await AssertStartsOnAsync("Testing Javascript", options =>
        {
            options.Profile = profile;
            options.SetPreference("browser.startup.homepage", Urls.JavascriptPage);
        });
    }

    [Test]
    public async Task ShouldStartWithAProfileThatSetsALogFile()
    {
        string logFile = Path.Combine(Path.GetTempPath(), $"firefox-{Guid.NewGuid():N}.log");
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("webdriver.log.file", logFile);
        try
        {
            IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
            await driver.QuitAsync();
        }
        finally
        {
            File.Delete(logFile);
        }
    }

    [Test]
    [IgnorePlatform("windows", "Windows has no /dev/stdout")]
    public async Task ShouldStartWithAProfileThatLogsToStandardOutput()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("webdriver.log.file", "/dev/stdout");

        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
        await driver.QuitAsync();
    }

    private async Task AssertStartsOnAsync(string title, Action<FirefoxOptions> configure)
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => configure((FirefoxOptions)options));
        try
        {
            await WaitForAsync(async () => await driver.GetTitleAsync() == title, TimeSpan.FromSeconds(30), $"Firefox did not start on '{title}'");
        }
        finally
        {
            await driver.QuitAsync();
        }
    }
}
