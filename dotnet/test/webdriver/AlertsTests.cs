// <copyright file="AlertsTests.cs" company="Selenium Committers">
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
public class AlertsTests : DriverTestFixture
{
    [Test]
    public async Task ShouldBeAbleToOverrideTheWindowAlertMethod()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(
            "window.alert = function(msg) { document.getElementById('text').innerHTML = msg; }");
        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
    }

    [Test]
    public async Task ShouldAllowUsersToAcceptAnAlertManually()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldThrowArgumentNullExceptionWhenKeysNull()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        try
        {
            Assert.That(
                async () => await alert.SendKeysAsync(null),
                Throws.ArgumentNullException);
        }
        finally
        {
            await alert.AcceptAsync();
        }
    }

    [Test]
    public async Task ShouldAllowUsersToAcceptAnAlertWithNoTextManually()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage(""));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldAllowUsersToDismissAnAlertManually()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.DismissAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldAllowAUserToAcceptAPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage(null));

        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Prompt"));
    }

    [Test]
    public async Task ShouldAllowAUserToDismissAPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage(null));

        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.DismissAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Prompt"));
    }

    [Test]
    public async Task ShouldAllowAUserToSetTheValueOfAPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage(null));

        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.SendKeysAsync("cheese");
        await alert.AcceptAsync();

        string result = await (await Driver.FindElementAsync(By.Id("text"))).GetTextAsync();
        Assert.That(result, Is.EqualTo("cheese"));
    }

    [Test]
    public async Task SettingTheValueOfAnAlertThrows()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");

        try
        {
            Assert.That(
                async () => await alert.SendKeysAsync("cheese"),
                Throws.TypeOf<ElementNotInteractableException>());
        }
        finally
        {
            await alert.AcceptAsync();
        }
    }

    [Test]
    public async Task ShouldAllowTheUserToGetTheTextOfAnAlert()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        string value = await alert.GetTextAsync();
        await alert.AcceptAsync();

        Assert.That(value, Is.EqualTo("cheese"));
    }

    [Test]
    public async Task ShouldAllowTheUserToGetTheTextOfAPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage(null));

        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        string value = await alert.GetTextAsync();
        await alert.AcceptAsync();

        Assert.That(value, Is.EqualTo("Enter something"));
    }

    [Test]
    public async Task AlertShouldNotAllowAdditionalCommandsIfDismissed()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.DismissAsync();

        Assert.That(
            async () => await alert.GetTextAsync(),
            Throws.TypeOf<NoAlertPresentException>());
    }

    [Test]
    public async Task ShouldAllowUsersToAcceptAnAlertInAFrame()
    {
        string iframe = Urls.CreateInlinePage(new InlinePage()
            .WithBody("<a href='#' id='alertInFrame' onclick='alert(\"framed cheese\");'>click me</a>"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Alerts")
            .WithBody(String.Format("<iframe src='{0}' name='iframeWithAlert'></iframe>", iframe))));

        await Driver.SwitchTo().FrameAsync("iframeWithAlert");

        await (await Driver.FindElementAsync(By.Id("alertInFrame"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldAllowUsersToAcceptAnAlertInANestedFrame()
    {
        string iframe = Urls.CreateInlinePage(new InlinePage()
            .WithBody("<a href='#' id='alertInFrame' onclick='alert(\"framed cheese\");'>click me</a>"));
        string iframe2 = Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<iframe src='{0}' name='iframeWithAlert'></iframe>", iframe)));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Alerts")
            .WithBody(string.Format("<iframe src='{0}' name='iframeWithIframe'></iframe>", iframe2))));

        await (await Driver.SwitchTo().FrameAsync("iframeWithIframe")).SwitchTo().FrameAsync("iframeWithAlert");

        await (await Driver.FindElementAsync(By.Id("alertInFrame"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        // If we can perform any action, we're good to go
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [TestCase("alert('cheese'); HTMLFormElement.prototype.submit.call(document.forms[0]);")]
    [TestCase("alert('cheese'); location.href = document.forms[0].action;")]
    [TestCase("setTimeout(() => { alert('cheese'); location.href = document.forms[0].action; }, 0);")]
    public async Task ShouldWaitForThePageThatClosingAnAlertLeadsTo(string script)
    {
        RequireBiDi();
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("form_handling_js_submit.html"));
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script);
        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");

        await alert.DismissAsync();

        Assert.That(await Driver.GetUrlAsync(), Does.Contain("submitted_page.html"));
    }

    [Test]
    public async Task SwitchingToMissingAlertThrows()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        Assert.That(
            async () => await AlertToBePresent(),
            Throws.TypeOf<NoAlertPresentException>());
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task SwitchingToMissingAlertInAClosedWindowThrows()
    {
        string blank = Urls.CreateInlinePage(new InlinePage());
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(String.Format(
                "<a id='open-new-window' href='{0}' target='newwindow'>open new window</a>", blank))));

        string mainWindow = await Driver.GetCurrentWindowHandleAsync();
        try
        {
            await (await Driver.FindElementAsync(By.Id("open-new-window"))).ClickAsync();
            await WaitForAsync(WindowHandleCountToBe(2), "Window count was not 2");
            await WaitForAsync(WindowWithName("newwindow"), "Could not find window with name 'newwindow'");
            await Driver.CloseAsync();
            await WaitForAsync(WindowHandleCountToBe(1), "Window count was not 1");

            Assert.That(
                async () => await (await AlertToBePresent()).AcceptAsync(),
                Throws.TypeOf<NoSuchWindowException>());

        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(mainWindow);
            await WaitForAsync(ElementTextToEqual(await Driver.FindElementAsync(By.Id("open-new-window")), "open new window"), "Could not find element with text 'open new window'");
        }
    }

    [Test]
    public async Task PromptShouldUseDefaultValueIfNoKeysSent()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage("This is a default value"));
        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.AcceptAsync();

        IWebElement element = await Driver.FindElementAsync(By.Id("text"));
        await WaitForAsync(ElementTextToEqual(element, "This is a default value"), "Element text was not 'This is a default value'");
        Assert.That(await element.GetTextAsync(), Is.EqualTo("This is a default value"));
    }

    [Test]
    public async Task PromptShouldHaveNullValueIfDismissed()
    {
        await Driver.Navigate().GoToUrlAsync(CreatePromptPage("This is a default value"));
        await (await Driver.FindElementAsync(By.Id("prompt"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert.DismissAsync();
        IWebElement element = await Driver.FindElementAsync(By.Id("text"));
        await WaitForAsync(ElementTextToEqual(element, "null"), "Element text was not 'null'");
        Assert.That(await element.GetTextAsync(), Is.EqualTo("null"));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote)]
    public async Task HandlesTwoAlertsFromOneInteraction()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithScripts(
                """
                function setInnerText(id, value) {
                  document.getElementById(id).innerHTML = '<p>' + value + '</p>';
                }

                function displayTwoPrompts() {
                  setInnerText('text1', prompt('First'));
                  setInnerText('text2', prompt('Second'));
                }
                """)
            .WithBody(
                """
                <a href='#' id='double-prompt' onclick='displayTwoPrompts();'>click me</a>
                <div id='text1'></div>
                <div id='text2'></div>
                """)));

        await (await Driver.FindElementAsync(By.Id("double-prompt"))).ClickAsync();

        IAlert alert1 = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert1.SendKeysAsync("brie");
        await alert1.AcceptAsync();

        IAlert alert2 = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await alert2.SendKeysAsync("cheddar");
        await alert2.AcceptAsync();

        IWebElement element1 = await Driver.FindElementAsync(By.Id("text1"));
        await WaitForAsync(ElementTextToEqual(element1, "brie"), "Element text was not 'brie'");
        Assert.That(await element1.GetTextAsync(), Is.EqualTo("brie"));
        IWebElement element2 = await Driver.FindElementAsync(By.Id("text2"));
        await WaitForAsync(ElementTextToEqual(element2, "cheddar"), "Element text was not 'cheddar'");
        Assert.That(await element2.GetTextAsync(), Is.EqualTo("cheddar"));
    }

    [Test]
    public async Task ShouldHandleAlertOnPageLoad()
    {
        string pageWithOnLoad = Urls.CreateInlinePage(new InlinePage()
            .WithOnLoad("""javascript:alert("onload")""")
            .WithBody("<p>Page with onload event handler</p>"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<a id='open-page-with-onload-alert' href='{0}'>open new page</a>", pageWithOnLoad))));

        await (await Driver.FindElementAsync(By.Id("open-page-with-onload-alert"))).ClickAsync();

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        string value = await alert.GetTextAsync();
        await alert.AcceptAsync();

        Assert.That(value, Is.EqualTo("onload"));
        IWebElement element = await Driver.FindElementAsync(By.TagName("p"));
        await WaitForAsync(ElementTextToEqual(element, "Page with onload event handler"), "Element text was not 'Page with onload event handler'");
    }

    [Test]

    public async Task ShouldHandleAlertOnPageLoadUsingGet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithOnLoad("javascript:alert(\"onload\")")
            .WithBody("<p>Page with onload event handler</p>")));

        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        string value = await alert.GetTextAsync();
        await alert.AcceptAsync();

        Assert.That(value, Is.EqualTo("onload"));
        await WaitForAsync(ElementTextToEqual(await Driver.FindElementAsync(By.TagName("p")), "Page with onload event handler"), "Could not find element with text 'Page with onload event handler'");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [IgnoreBrowser(Browser.Chrome, "An alert in a popup blocks the opener's scripts, so commands in the opener wait until they time out, over BiDi and classic HTTP")]
    [IgnoreBrowser(Browser.Edge, "Test with onLoad alert hangs Edge.")]
    [IgnoreBrowser(Browser.Safari, "Safari driver does not allow commands in any window when an alert is active")]
    public async Task ShouldNotHandleAlertInAnotherWindow()
    {
        string pageWithOnLoad = Urls.CreateInlinePage(new InlinePage()
            .WithOnLoad("javascript:alert(\"onload\")")
            .WithBody("<p>Page with onload event handler</p>"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format(
                "<a id='open-new-window' href='{0}' target='newwindow'>open new window</a>", pageWithOnLoad))));

        string mainWindow = await Driver.GetCurrentWindowHandleAsync();
        string onloadWindow = null;
        try
        {
            await (await Driver.FindElementAsync(By.Id("open-new-window"))).ClickAsync();
            List<String> allWindows = new List<string>(await Driver.GetWindowHandlesAsync());
            allWindows.Remove(mainWindow);
            Assert.That(allWindows, Has.One.Items);
            onloadWindow = allWindows[0];

            Assert.That(async () =>
            {
                IWebElement el = await Driver.FindElementAsync(By.Id("open-new-window"));
                await WaitForAsync<IAlert>(AlertToBePresent, TimeSpan.FromSeconds(5), "No alert found");
            },
            Throws.InstanceOf<WebDriverTimeoutException>());

        }
        finally
        {
            // Without the window there is no alert to dismiss, and trying would hide why the test failed.
            if (onloadWindow is not null)
            {
                await Driver.SwitchTo().WindowAsync(onloadWindow);
                await (await WaitForAsync<IAlert>(AlertToBePresent, "No alert found")).DismissAsync();
                await Driver.CloseAsync();
            }

            await Driver.SwitchTo().WindowAsync(mainWindow);
            await WaitForAsync(ElementTextToEqual(await Driver.FindElementAsync(By.Id("open-new-window")), "open new window"), "Could not find element with text 'open new window'");
        }
    }

    [Test]
    public async Task IncludesAlertTextInUnhandledAlertException()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");

        Assert.That(
            async () => await Driver.GetTitleAsync(),
            Throws.TypeOf<UnhandledAlertException>().With.Property(nameof(UnhandledAlertException.AlertText)).EqualTo("cheese"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CanQuitWhenAnAlertIsPresent()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        await CloseDriverAsync();
    }

    [Test]
    public async Task ShouldHandleAlertOnFormSubmit()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Alerts").
            WithBody("<form id='theForm' action='javascript:alert(\"Tasty cheese\");'>",
                "<input id='unused' type='submit' value='Submit'>",
                "</form>")));

        IWebElement element = await Driver.FindElementAsync(By.Id("theForm"));
        await element.SubmitAsync();
        IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent, "No alert found");
        string text = await alert.GetTextAsync();
        await alert.AcceptAsync();

        Assert.That(text, Is.EqualTo("Tasty cheese"));
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    private async Task<IAlert> AlertToBePresent()
    {
        return await Driver.SwitchTo().AlertAsync();
    }

    private string CreateAlertPage(string alertText)
    {
        return Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Alerts")
            .WithBody("<a href='#' id='alert' onclick='alert(\"" + alertText + "\");'>click me</a>"));
    }

    private string CreatePromptPage(string defaultText)
    {
        return Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Prompt")
            .WithScripts(
                "function setInnerText(id, value) {",
                "  document.getElementById(id).innerHTML = '<p>' + value + '</p>';",
                "}",
                defaultText == null
                  ? "function displayPrompt() { setInnerText('text', prompt('Enter something')); }"
                  : "function displayPrompt() { setInnerText('text', prompt('Enter something', '" + defaultText + "')); }")

            .WithBody(
                "<a href='#' id='prompt' onclick='displayPrompt();'>click me</a>",
                "<div id='text'>acceptor</div>"));
    }

    private async Task SetSimpleOnBeforeUnload(string returnText)
    {
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(
            "var returnText = arguments[0]; window.onbeforeunload = function() { return returnText; }",
            returnText);
    }

    private Func<Task<IWebElement>> ElementToBePresent(By locator)
    {
        return async () =>
        {
            try
            {
                return await Driver.FindElementAsync(By.Id("open-page-with-onunload-alert"));
            }
            catch (NoSuchElementException)
            {
                return null;
            }
        };
    }

    private Func<Task<bool>> ElementTextToEqual(IWebElement element, string text)
    {
        return async () =>
        {
            return await element.GetTextAsync() == text;
        };
    }

    private Func<Task<bool>> WindowWithName(string name)
    {
        return async () =>
        {
            try
            {
                await Driver.SwitchTo().WindowAsync(name);
                return true;
            }
            catch (NoSuchWindowException)
            {
                return false;
            }
        };
    }

    private Func<Task<bool>> WindowHandleCountToBe(int count)
    {
        return async () =>
        {
            return (await Driver.GetWindowHandlesAsync()).Count == count;
        };
    }
}
