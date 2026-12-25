// <copyright file="ChromiumOptionsTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Chromium;

namespace OpenQA.Selenium.Tests.Chromium;

[TestFixture]
[IgnoreBrowser(Browser.Firefox, "Tests the Chromium options")]
[IgnoreBrowser(Browser.IE, "Tests the Chromium options")]
[IgnoreBrowser(Browser.Safari, "Tests the Chromium options")]
public class ChromiumOptionsTests : DriverTestFixture
{
    [Test]
    public async Task ShouldStartWithTheArgumentsOfTheOptions()
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((ChromiumOptions)options).AddArgument("user-agent=foo;bar"));
        try
        {
            await driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

            Assert.That(await ((IJavaScriptExecutor)driver).ExecuteScriptAsync("return window.navigator.userAgent;"), Is.EqualTo("foo;bar"));
        }
        finally
        {
            await driver.QuitAsync();
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldReportWhetherItAcceptsInsecureCertificates(bool accept)
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => options.AcceptInsecureCertificates = accept);
        try
        {
            Assert.That(((IHasCapabilities)driver).Capabilities.GetCapability("acceptInsecureCerts"), Is.EqualTo(accept));
        }
        finally
        {
            await driver.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldAddAnExtensionFromAFile()
    {
        string extension = TestExtension.GetPath(TestExtension.Name + ".crx");

        await AssertExtensionWorksAsync(options => options.AddExtension(extension));
    }

    [Test]
    public async Task ShouldAddAnExtensionEncodedInBase64()
    {
        string extension = Convert.ToBase64String(File.ReadAllBytes(TestExtension.GetPath(TestExtension.Name + ".crx")));

        await AssertExtensionWorksAsync(options => options.AddEncodedExtension(extension));
    }

    private async Task AssertExtensionWorksAsync(Action<ChromiumOptions> addExtension)
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options =>
        {
            ChromiumOptions chromiumOptions = (ChromiumOptions)options;

            // Chromium loads a packed extension only in developer mode.
            chromiumOptions.AddUserProfilePreference("extensions.ui.developer_mode", true);
            addExtension(chromiumOptions);
        });
        try
        {
            await driver.Navigate().GoToUrlAsync(Urls.BlankPage);

            IWebElement injected = await WaitForAsync(
                async () => await driver.FindElementAsync(By.Id(TestExtension.Name)),
                TimeSpan.FromSeconds(30),
                "The extension did not change the page");
            Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));
        }
        finally
        {
            await driver.QuitAsync();
        }
    }
}
