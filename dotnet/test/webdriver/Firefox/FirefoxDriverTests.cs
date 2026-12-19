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
    [Ignore("")]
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

    [Ignore("")]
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

    [Ignore("")]
    [Test]
    public async Task ShouldBeAbleToStartMoreThanOneInstanceOfTheFirefoxDriverSimultaneously()
    {
        IWebDriver secondDriver = await FirefoxDriver.CreateAsync();

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await secondDriver.Navigate().GoToUrlAsync(Urls.FormsPage);

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        Assert.That(await secondDriver.GetTitleAsync(), Is.EqualTo("We Leave From Here"));

        // We only need to quit the second driver if the test passes
        await secondDriver.QuitAsync();
    }

    [Ignore("")]
    [Test]
    public async Task ShouldBeAbleToStartANamedProfile()
    {
        FirefoxProfile profile = new FirefoxProfileManager().GetProfile("default");
        if (profile != null)
        {
            FirefoxOptions options = new FirefoxOptions();
            options.Profile = profile;
            IWebDriver firefox = await FirefoxDriver.CreateAsync(options);
            await firefox.QuitAsync();
        }
        else
        {
            Assert.Ignore("Skipping test: No profile named \"default\" found.");
        }
    }

    [Ignore("")]
    [Test]
    public async Task ShouldRemoveProfileAfterExit()
    {
        FirefoxProfile profile = new FirefoxProfile();
        FirefoxOptions options = new FirefoxOptions();
        options.Profile = profile;
        IWebDriver firefox = await FirefoxDriver.CreateAsync(options);
        string profileLocation = profile.ProfileDirectory;

        await firefox.QuitAsync();
        Assert.That(profileLocation, Does.Not.Exist);
    }

    [Ignore("")]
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

    [Ignore("")]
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

    [Ignore("")]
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

    [Ignore("")]
    [Test]
    public async Task CanBlockInvalidSslCertificates()
    {
        FirefoxProfile profile = new FirefoxProfile();
        string url = Urls.WhereIsSecure("simpleTest.html");

        IWebDriver secondDriver = null;
        try
        {
            FirefoxOptions options = new FirefoxOptions();
            options.Profile = profile;
            secondDriver = await FirefoxDriver.CreateAsync(options);
            await secondDriver.Navigate().GoToUrlAsync(url);
            string gotTitle = await secondDriver.GetTitleAsync();
            Assert.That(gotTitle, Is.EqualTo("Hello IWebDriver"));
        }
        catch (Exception)
        {
            Assert.Fail("Creating driver with untrusted certificates set to false failed.");
        }
        finally
        {
            if (secondDriver != null)
            {
                await secondDriver.QuitAsync();
            }
        }
    }

    [Ignore("")]
    [Test]
    public async Task ShouldAllowUserToSuccessfullyOverrideTheHomePage()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("browser.startup.page", "1");
        profile.SetPreference("browser.startup.homepage", Urls.JavascriptPage);

        FirefoxOptions options = new FirefoxOptions();
        options.Profile = profile;

        IWebDriver driver2 = await FirefoxDriver.CreateAsync(options);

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
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=2045054")]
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
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=2045054")]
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
