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

    [Test]
    public async Task CanAcceptUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.AcceptAndNotify, "This is a default value");
    }

    [Test]
    public async Task CanSilentlyAcceptUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.Accept, "This is a default value");
    }

    [Test]
    public async Task CanDismissUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.DismissAndNotify, "null");
    }

    [Test]
    public async Task CanSilentlyDismissUnhandledAlert()
    {
        await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.Dismiss, "null");
    }

    [Test]
    public async Task CanDismissUnhandledAlertsByDefault()
    {
        await ExecuteTestWithUnhandledPrompt(null, "null");
    }

    [Test]
    public async Task CanDismissUnhandledAlertsViaPerType()
    {
        await ExecuteTestWithUnhandledPrompt(new UserPromptHandler.PerPromptType
        {
            Alert = UnhandledPromptBehavior.Dismiss
        }, "null");
    }

    [Test]
    public async Task CanDismissUnhandledAlertsViaDefaultPerType()
    {
        await ExecuteTestWithUnhandledPrompt(new UserPromptHandler.PerPromptType(), "null");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Test hangs waiting for alert acknowledgement in Safari, but works in Tech Preview")]
    public async Task CanIgnoreUnhandledAlert()
    {
        Assert.That(
            async () => await ExecuteTestWithUnhandledPrompt(UnhandledPromptBehavior.Ignore, "Text ignored"),
            Throws.InstanceOf<WebDriverException>().With.InnerException.InstanceOf<UnhandledAlertException>());
        await (await localDriver.SwitchTo().AlertAsync()).DismissAsync();
    }

    private async Task ExecuteTestWithUnhandledPrompt(UserPromptHandler behavior, string expectedAlertText)
    {
        UnhandledPromptBehaviorOptions options = new()
        {
            UnhandledPromptBehavior = behavior,
        };

        localDriver = await CreateDriverInstanceAsync(options);
        await localDriver.Navigate().GoToUrlAsync(Urls.AlertsPage);
        IWebElement resultElement = await localDriver.FindElementAsync(By.Id("text"));
        await (await localDriver.FindElementAsync(By.Id("prompt-with-default"))).ClickAsync();

        await WaitForAsync(async () => await resultElement.GetTextAsync() == expectedAlertText, "Did not find text");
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

