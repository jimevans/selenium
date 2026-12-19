// <copyright file="RemoteWebExtensionTests.cs" company="Selenium Committers">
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

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Testing.NUnit;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Remote;

[TestFixture]
public class RemoteWebExtensionTests : DriverTestFixture
{
    [Test]
    public async Task ShouldInstallADirectoryInChrome()
    {
        string directory = TestExtension.CopyDirectory();
        try
        {
            await AssertExtensionWorksAsync(CreateChromeOptions(), true, driver => driver.InstallWebExtensionAsync(directory));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Test]
    public async Task ShouldInstallAnArchiveInFirefox()
    {
        string archive = TestExtension.GetPath(TestExtension.Name + ".xpi");

        await AssertExtensionWorksAsync(CreateFirefoxOptions(), true, driver => driver.InstallWebExtensionAsync(archive));
    }

    [Test]
    [IgnorePlatform("windows", "Signed directory add-on install fails on Windows (ERROR_CORRUPT_FILE).")]
    public async Task ShouldInstallADirectoryInFirefox()
    {
        string directory = TestExtension.GetPath(TestExtension.Name + "-signed");
        FirefoxWebExtensionOptions options = new() { IsPermanent = true };

        await AssertExtensionWorksAsync(CreateFirefoxOptions(), true, driver => driver.InstallWebExtensionAsync(directory, options));
    }

    [Test]
    public async Task ShouldInstallAnArchiveInFirefoxWithoutBiDi()
    {
        string archive = TestExtension.GetPath(TestExtension.Name + ".xpi");
        FirefoxOptions options = CreateFirefoxOptions();
        options.UseWebSocketUrl = false;

        await AssertExtensionWorksAsync(options, false, driver => driver.InstallWebExtensionAsync(archive));
    }

    private static ChromeOptions CreateChromeOptions()
    {
        ChromeOptions options = new();
        options.AddArgument("--headless");
        return options;
    }

    private static FirefoxOptions CreateFirefoxOptions()
    {
        FirefoxOptions options = new();
        options.AddArgument("-headless");
        return options;
    }

    private async Task AssertExtensionWorksAsync(DriverOptions options, bool usesBiDi, Func<IHasWebExtensions, Task<WebExtension>> install)
    {
        RemoteWebDriver driver = await RemoteWebDriver.CreateAsync(RemoteSeleniumServer.ServerUri, options);
        try
        {
            Assert.That(driver.Capabilities.GetCapability("webSocketUrl") is string, Is.EqualTo(usesBiDi));

            WebExtension extension = await install(driver);

            await driver.Navigate().GoToUrlAsync(Urls.BlankPage);
            await WaitForAsync(async () => (await driver.FindElementsAsync(By.Id(TestExtension.Name))).Count == 1, TimeSpan.FromSeconds(30), "The extension did not change the page");

            await driver.UninstallWebExtensionAsync(extension);

            Assert.That(async () => await driver.UninstallWebExtensionAsync(extension), Throws.InstanceOf<WebDriverException>());
        }
        finally
        {
            await driver.QuitAsync();
        }
    }
}
