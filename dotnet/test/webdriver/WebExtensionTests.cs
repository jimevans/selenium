// <copyright file="WebExtensionTests.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class WebExtensionTests : DriverTestFixture
{
    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not run unsigned extensions: https://bugzilla.mozilla.org/show_bug.cgi?id=2045054")]
    [IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
    [IgnoreBrowser(Browser.IE, "IE does not support web extensions")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support installing web extensions")]
    public async Task ShouldInstallAndUninstallADirectory()
    {
        RequireBiDi();
        string directory = TestExtension.CopyDirectory();
        try
        {
            await AssertExtensionWorksAsync(await GetDriver().InstallWebExtensionAsync(directory));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Chrome, "Chrome only installs directories")]
    [IgnoreBrowser(Browser.Edge, "Edge only installs directories")]
    [IgnoreBrowser(Browser.IE, "IE does not support web extensions")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support installing web extensions")]
    public async Task ShouldInstallAndUninstallASignedArchive()
    {
        await AssertExtensionWorksAsync(await GetDriver().InstallWebExtensionAsync(TestExtension.GetPath(TestExtension.Name + ".xpi")));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnorePlatform("windows", "Signed directory add-on install fails on Windows (ERROR_CORRUPT_FILE).")]
    [IgnoreBrowser(Browser.Chrome, "Chrome does not need a signed extension")]
    [IgnoreBrowser(Browser.Edge, "Edge does not need a signed extension")]
    [IgnoreBrowser(Browser.IE, "IE does not support web extensions")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support installing web extensions")]
    public async Task ShouldInstallAndUninstallASignedDirectoryPermanently()
    {
        FirefoxWebExtensionOptions options = new() { IsPermanent = true };

        await AssertExtensionWorksAsync(await GetDriver().InstallWebExtensionAsync(TestExtension.GetPath(TestExtension.Name + "-signed"), options));
    }

    private IHasWebExtensions GetDriver()
    {
        return (IHasWebExtensions)Driver;
    }

    private async Task AssertExtensionWorksAsync(WebExtension extension)
    {
        By injected = By.Id(TestExtension.Name);
        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);
        await WaitForAsync(async () => (await Driver.FindElementsAsync(injected)).Count == 1, "The extension did not change the page");

        await GetDriver().UninstallWebExtensionAsync(extension);

        Assert.That(async () => await GetDriver().UninstallWebExtensionAsync(extension), Throws.InstanceOf<WebDriverException>());
    }
}
