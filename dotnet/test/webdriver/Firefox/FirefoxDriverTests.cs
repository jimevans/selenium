// <copyright file="FirefoxDriverTests.cs" company="Selenium Committers">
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

using System.Diagnostics;
using System.Globalization;
using System.IO;
using OpenQA.Selenium.Firefox;

#pragma warning disable CS0618 // The add-on methods are obsolete, but still have to work

namespace OpenQA.Selenium.Tests.Firefox;

[TestFixture]
[IgnoreBrowser(Browser.Chrome)]
[IgnoreBrowser(Browser.Edge)]
[IgnoreBrowser(Browser.Safari)]
public class FirefoxDriverTests : DriverTestFixture
{
    [Test]
    public async Task ShouldContinueToWorkIfUnableToFindElementById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        Assert.That(
            async () => await Driver.FindElementAsync(By.Id("notThere")),
            Throws.InstanceOf<NoSuchElementException>());

        // Is this works, then we're golden
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
    }

    [Test]
    public async Task ShouldWaitUntilBrowserHasClosedProperly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await Driver.CloseAsync();

        await CreateFreshDriverAsync();

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement textarea = await Driver.FindElementAsync(By.Id("withText"));
        string expectedText = "I like cheese" + Environment.NewLine
            + Environment.NewLine + "It's really nice";
        await textarea.ClearAsync();
        await textarea.SendKeysAsync(expectedText);

        string seenText = await textarea.GetAttributeAsync("value");
        Assert.That(seenText, Is.EqualTo(expectedText));
    }

    [Test]
    public async Task ShouldBeAbleToStartMoreThanOneInstanceOfTheFirefoxDriverSimultaneously()
    {
        IWebDriver secondDriver = await CreateDriverInstanceAsync();

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await secondDriver.Navigate().GoToUrlAsync(Urls.FormsPage);

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        Assert.That(await secondDriver.GetTitleAsync(), Is.EqualTo("We Leave From Here"));

        // We only need to quit the second driver if the test passes
        await secondDriver.QuitAsync();
    }

    [Test]
    public async Task ShouldBeAbleToStartANamedProfile()
    {
        // The test makes its own profiles.ini, so that it doesn't depend on the profiles of the
        // machine it runs on. A preference in the profile shows that the browser started with it.
        string profilesDirectory = Path.Combine(Path.GetTempPath(), "named-profile-" + Guid.NewGuid().ToString("N"));
        string userAgent = "named-profile-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Path.Combine(profilesDirectory, "Profiles", "test.selenium"));
        File.WriteAllText(Path.Combine(profilesDirectory, "profiles.ini"), "[Profile0]\nName=selenium\nIsRelative=1\nPath=Profiles/test.selenium\n");
        File.WriteAllText(Path.Combine(profilesDirectory, "Profiles", "test.selenium", "prefs.js"), $"user_pref(\"general.useragent.override\", \"{userAgent}\");\n");
        try
        {
            FirefoxProfile profile = new FirefoxProfileManager(profilesDirectory).GetProfile("selenium");
            Assert.That(profile, Is.Not.Null);

            IWebDriver firefox = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
            try
            {
                await firefox.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
                Assert.That(await ((IJavaScriptExecutor)firefox).ExecuteScriptAsync("return navigator.userAgent;"), Is.EqualTo(userAgent));
            }
            finally
            {
                await firefox.QuitAsync();
            }
        }
        finally
        {
            Directory.Delete(profilesDirectory, true);
        }
    }

    [Test]
    public async Task ShouldRemoveProfileAfterExit()
    {
        FirefoxProfile profile = new FirefoxProfile();
        IWebDriver firefox = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);
        string profileLocation = profile.ProfileDirectory;

        await firefox.QuitAsync();
        Assert.That(profileLocation, Does.Not.Exist);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task FocusRemainsInOriginalWindowWhenOpeningNewWindow()
    {
        if (PlatformHasNativeEvents() == false)
        {
            return;
        }
        // Scenario: Open a new window, make sure the current window still gets
        // native events (keyboard events in this case).
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        SleepBecauseWindowsTakeTimeToOpen();

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("ABC DEF");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("ABC DEF"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task SwitchingWindowShouldSwitchFocus()
    {
        if (PlatformHasNativeEvents() == false)
        {
            return;
        }
        // Scenario: Open a new window, switch to it, make sure it gets native events.
        // Then switch back to the original window, make sure it gets native events.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        string originalWinHandle = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        SleepBecauseWindowsTakeTimeToOpen();

        List<string> allWindowHandles = new List<string>(await Driver.GetWindowHandlesAsync());

        // There should be two windows. We should also see each of the window titles at least once.
        Assert.That(allWindowHandles, Has.Exactly(2).Items);

        allWindowHandles.Remove(originalWinHandle);
        string newWinHandle = (string)allWindowHandles[0];

        // Key events in new window.
        await Driver.SwitchTo().WindowAsync(newWinHandle);
        SleepBecauseWindowsTakeTimeToOpen();
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("ABC DEF");
        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("ABC DEF"));

        // Key events in original window.
        await Driver.SwitchTo().WindowAsync(originalWinHandle);
        SleepBecauseWindowsTakeTimeToOpen();
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter2 = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter2.SendKeysAsync("QWERTY");
        Assert.That(await keyReporter2.GetAttributeAsync("value"), Is.EqualTo("QWERTY"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task ClosingWindowAndSwitchingToOriginalSwitchesFocus()
    {
        if (PlatformHasNativeEvents() == false)
        {
            return;
        }
        // Scenario: Open a new window, switch to it, close it, switch back to the
        // original window - make sure it gets native events.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string originalWinHandle = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        SleepBecauseWindowsTakeTimeToOpen();
        List<string> allWindowHandles = new List<string>(await Driver.GetWindowHandlesAsync());
        // There should be two windows. We should also see each of the window titles at least once.
        Assert.That(allWindowHandles, Has.Exactly(2).Items);

        allWindowHandles.Remove(originalWinHandle);
        string newWinHandle = (string)allWindowHandles[0];
        // Switch to the new window.
        await Driver.SwitchTo().WindowAsync(newWinHandle);
        SleepBecauseWindowsTakeTimeToOpen();
        // Close new window.
        await Driver.CloseAsync();

        // Switch back to old window.
        await Driver.SwitchTo().WindowAsync(originalWinHandle);
        SleepBecauseWindowsTakeTimeToOpen();

        // Send events to the new window.
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("ABC DEF");
        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("ABC DEF"));
    }

    [Test]
    public async Task CanBlockInvalidSslCertificates()
    {
        // The test server's certificate is self-signed.
        IWebDriver secondDriver = await CreateDriverInstanceAsync(configureOptions: options =>
        {
            options.AcceptInsecureCertificates = false;
            ((FirefoxOptions)options).Profile = new FirefoxProfile();
        });
        try
        {
            Assert.That(async () => await secondDriver.Navigate().GoToUrlAsync(Urls.WhereIsSecure("simpleTest.html")), Throws.InstanceOf<InsecureCertificateException>());
        }
        finally
        {
            await secondDriver.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldAllowUserToSuccessfullyOverrideTheHomePage()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("browser.startup.page", "1");
        profile.SetPreference("browser.startup.homepage", Urls.JavascriptPage);

        IWebDriver driver2 = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = profile);

        try
        {
            Assert.That(await driver2.GetUrlAsync(), Is.EqualTo(Urls.JavascriptPage));
        }
        finally
        {
            await driver2.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldInstallAndUninstallXpiAddon()
    {
        FirefoxDriver firefoxDriver = Driver as FirefoxDriver;

        string extension = GetPath("webextensions-selenium-example.xpi");
        string id = await firefoxDriver.InstallAddOnFromFileAsync(extension);

        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);

        IWebElement injected = await firefoxDriver.FindElementAsync(By.Id("webextensions-selenium-example"));
        Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));

        await firefoxDriver.UninstallAddOnAsync(id);

        await Driver.Navigate().RefreshAsync();
        Assert.That((await Driver.FindElementsAsync(By.Id("webextensions-selenium-example"))).Count, Is.Zero);
    }

    [Test]
    public async Task ShouldInstallAndUninstallUnSignedZipAddon()
    {
        FirefoxDriver firefoxDriver = Driver as FirefoxDriver;

        string extension = GetPath("webextensions-selenium-example-unsigned.zip");
        string id = await firefoxDriver.InstallAddOnFromFileAsync(extension, true);

        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);

        IWebElement injected = await firefoxDriver.FindElementAsync(By.Id("webextensions-selenium-example"));
        Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));

        await firefoxDriver.UninstallAddOnAsync(id);

        await Driver.Navigate().RefreshAsync();
        Assert.That((await Driver.FindElementsAsync(By.Id("webextensions-selenium-example"))).Count, Is.Zero);
    }

    [Test]
    public async Task ShouldInstallAndUninstallSignedZipAddon()
    {
        FirefoxDriver firefoxDriver = Driver as FirefoxDriver;

        string extension = GetPath("webextensions-selenium-example.zip");
        string id = await firefoxDriver.InstallAddOnFromFileAsync(extension);

        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);

        IWebElement injected = await firefoxDriver.FindElementAsync(By.Id("webextensions-selenium-example"));
        Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));

        await firefoxDriver.UninstallAddOnAsync(id);

        await Driver.Navigate().RefreshAsync();
        Assert.That((await Driver.FindElementsAsync(By.Id("webextensions-selenium-example"))).Count, Is.Zero);
    }

    [Test]
    [IgnorePlatform("windows", "Signed directory add-on install fails on Windows (ERROR_CORRUPT_FILE).")]
    public async Task ShouldInstallAndUninstallSignedDirAddon()
    {
        FirefoxDriver firefoxDriver = Driver as FirefoxDriver;

        string extension = GetPath("webextensions-selenium-example-signed");
        string id = await firefoxDriver.InstallAddOnFromDirectoryAsync(extension);

        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);

        IWebElement injected = await firefoxDriver.FindElementAsync(By.Id("webextensions-selenium-example"));
        Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));

        await firefoxDriver.UninstallAddOnAsync(id);

        await Driver.Navigate().RefreshAsync();
        Assert.That((await Driver.FindElementsAsync(By.Id("webextensions-selenium-example"))).Count, Is.Zero);
    }

    [Test]
    public async Task ShouldInstallAndUninstallUnSignedDirAddon()
    {
        FirefoxDriver firefoxDriver = Driver as FirefoxDriver;

        string extension = GetPath("webextensions-selenium-example");
        string id = await firefoxDriver.InstallAddOnFromDirectoryAsync(extension, true);

        await Driver.Navigate().GoToUrlAsync(Urls.BlankPage);

        IWebElement injected = await firefoxDriver.FindElementAsync(By.Id("webextensions-selenium-example"));
        Assert.That(await injected.GetTextAsync(), Is.EqualTo("Content injected by webextensions-selenium-example"));

        await firefoxDriver.UninstallAddOnAsync(id);

        await Driver.Navigate().RefreshAsync();
        Assert.That((await Driver.FindElementsAsync(By.Id("webextensions-selenium-example"))).Count, Is.Zero);
    }

    [Test]
    public async Task ShouldReportABrowserThatHasDied()
    {
        IWebDriver driver = await CreateDriverInstanceAsync();
        try
        {
            await driver.Navigate().GoToUrlAsync(Urls.FormsPage);
            int processId = Convert.ToInt32(((IHasCapabilities)driver).Capabilities.GetCapability("moz:processID"), CultureInfo.InvariantCulture);

            // Firefox is geckodriver's child, not this process's, so waiting for it to exit could wait forever.
            using (Process browser = Process.GetProcessById(processId))
            {
                browser.Kill();
            }

            Assert.That(async () => await driver.Navigate().GoToUrlAsync(Urls.FormsPage), Throws.InstanceOf<WebDriverException>());
        }
        finally
        {
            try
            {
                await driver.QuitAsync();
            }
            catch (WebDriverException)
            {
                // The browser has gone, so ending its session can fail.
            }
        }
    }

    [Test]
    public async Task ShouldStartWithVerboseLogging()
    {
        // Firefox once hung on start with all of its logging turned on.
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).SetEnvironmentVariable("NSPR_LOG_MODULES", "all:5"));
        await driver.QuitAsync();
    }

    [Test]
    public async Task ShouldUseThePageLoadStrategyOfTheOptions()
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => options.PageLoadStrategy = PageLoadStrategy.None);
        try
        {
            Assert.That(((IHasCapabilities)driver).Capabilities.GetCapability("pageLoadStrategy"), Is.EqualTo("none"));
        }
        finally
        {
            await driver.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldStartHeadless()
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).AddArgument("-headless"));
        try
        {
            Assert.That(((IHasCapabilities)driver).Capabilities.GetCapability("moz:headless"), Is.True);
        }
        finally
        {
            await driver.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldStartWithASubclassOfFirefoxProfile()
    {
        IWebDriver driver = await CreateDriverInstanceAsync(configureOptions: options => ((FirefoxOptions)options).Profile = new CustomFirefoxProfile());
        await driver.QuitAsync();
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

    private string GetPath(string name)
    {
        try
        {
            // For directories, locate a file inside and get parent (runfiles manifest only lists files)
            string path = Bazel.Runfiles.Create().Rlocation($"_main/common/extensions/{name}/manifest.json");
            return Path.GetDirectoryName(path);
        }
        catch (FileNotFoundException)
        {
            string sCurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
            string sFile = Path.Combine(sCurrentDirectory, "../../../../common/extensions/" + name);
            return Path.GetFullPath(sFile);
        }
    }

    private static bool PlatformHasNativeEvents()
    {
        return true;
    }

    private sealed class CustomFirefoxProfile : FirefoxProfile
    {
    }

    private void SleepBecauseWindowsTakeTimeToOpen()
    {
        try
        {
            Thread.Sleep(1000);
        }
        catch (ThreadInterruptedException)
        {
            Assert.Fail("Interrupted");
        }
    }
}
