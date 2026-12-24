// <copyright file="UnexpectedAlertBehaviorTests.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class UnexpectedAlertBehaviorTests : DriverTestFixture
{
    private IWebDriver localDriver;

    [SetUp]
    public async Task RestartOriginalDriver()
    {
        await CloseDriverAsync();
    }

    [TearDown]
    public async Task QuitDriver()
    {
        if (localDriver != null)
        {
            localDriver.Dispose();
            localDriver = null;
        }

        await CreateFreshDriverAsync();
    }

    private const string PromptText = "Enter something";

    [Test]
    public async Task CanAcceptUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.AcceptAndNotify, "This is a default value", true);
    }

    [Test]
    public async Task CanSilentlyAcceptUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.Accept, "This is a default value", false);
    }

    [Test]
    public async Task CanDismissUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.DismissAndNotify, "null", true);
    }

    [Test]
    public async Task CanSilentlyDismissUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.Dismiss, "null", false);
    }

    [Test]
    public async Task CanDismissUnhandledAlertsByDefault()
    {
        // The default is to dismiss and notify.
        await ExecuteTestWithUnhandledPrompt(null, "null", true);
    }

    // These cover a deprecated API for as long as it exists.
#pragma warning disable CS0618 // Type or member is obsolete
    [Test]
    public async Task CanDismissUnhandledAlertsViaPerType()
    {
        // The default would accept the prompt, so dismissing it shows that the behavior for prompts was used.
        await ExecuteTestWithUnhandledPrompt(new UserPromptHandler.PerPromptType
        {
            Prompt = UnhandledPromptBehavior.Dismiss,
            Default = UnhandledPromptBehavior.Accept,
        }, "null", false);
    }

    [Test]
    public async Task CanDismissUnhandledAlertsViaDefaultPerType()
    {
        await ExecuteTestWithUnhandledPrompt(new UserPromptHandler.PerPromptType(), "null", true);
    }

    [Test]
    public async Task CanAcceptUnhandledConfirmsViaPerType()
    {
        // The default would dismiss the confirm and stay on the page. Accepting it follows the link.
        await StartWithBehaviorAsync(new UserPromptHandler.PerPromptType
        {
            Confirm = UnhandledPromptBehavior.Accept,
            Default = UnhandledPromptBehavior.Dismiss,
        });
        await (await localDriver.FindElementAsync(By.Id("confirm"))).ClickAsync();

        Assert.That(async () => await localDriver.GetTitleAsync(), Throws.Nothing);
        await WaitForAsync(async () => await localDriver.GetTitleAsync() == "Hello WebDriver", "The confirm was not accepted");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Test hangs waiting for alert acknowledgement in Safari, but works in Tech Preview")]
    public async Task CanIgnoreUnhandledAlertsViaPerType()
    {
        // The default would dismiss the alert, so finding it still open shows that the behavior for alerts was used.
        await StartWithBehaviorAsync(new UserPromptHandler.PerPromptType
        {
            Alert = UnhandledPromptBehavior.Ignore,
            Default = UnhandledPromptBehavior.Dismiss,
        });
        await (await localDriver.FindElementAsync(By.Id("alert"))).ClickAsync();

        Assert.That(async () => await localDriver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo("cheese"));
        IAlert alert = await localDriver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo("cheese"));
        await alert.DismissAsync();
    }
#pragma warning restore CS0618 // Type or member is obsolete

    [Test]
    [IgnoreBrowser(Browser.Safari, "Test hangs waiting for alert acknowledgement in Safari, but works in Tech Preview")]
    public async Task CanIgnoreUnhandledAlert()
    {
        await StartWithBehaviorAsync(UnhandledPromptBehavior.Ignore);
        IWebElement result = await localDriver.FindElementAsync(By.Id("text"));
        await (await localDriver.FindElementAsync(By.Id("prompt-with-default"))).ClickAsync();

        Assert.That(async () => await result.GetTextAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo(PromptText));

        // The prompt stays open for the user to deal with.
        IAlert alert = await localDriver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo(PromptText));
        await alert.DismissAsync();
        await WaitForAsync(async () => await result.GetTextAsync() == "null", "The prompt was not dismissed");
    }

    private async Task ExecuteTestWithUnhandledPrompt(UserPromptHandler behavior, string expectedText, bool notifies)
    {
        await StartWithBehaviorAsync(behavior);
        IWebElement result = await localDriver.FindElementAsync(By.Id("text"));
        await (await localDriver.FindElementAsync(By.Id("prompt-with-default"))).ClickAsync();

        // The first command after the prompt opens deals with it, and only a behavior that notifies makes it fail.
        if (notifies)
        {
            Assert.That(async () => await result.GetTextAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo(PromptText));
        }
        else
        {
            Assert.That(async () => await result.GetTextAsync(), Throws.Nothing);
        }

        await WaitForAsync(async () => await result.GetTextAsync() == expectedText, "Did not find text");
    }

    private async Task StartWithBehaviorAsync(UserPromptHandler behavior)
    {
        UnhandledPromptBehaviorOptions options = new()
        {
            UnhandledPromptBehavior = behavior,
        };

        localDriver = await CreateDriverInstanceAsync(options);
        await localDriver.Navigate().GoToUrlAsync(Urls.AlertsPage);
    }

    public class UnhandledPromptBehaviorOptions : DriverOptions
    {
        public override void AddAdditionalOption(string capabilityName, object capabilityValue)
        {
        }

        public override ICapabilities ToCapabilities()
        {
            return null;
        }
    }
}

