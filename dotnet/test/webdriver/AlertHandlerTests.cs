// <copyright file="AlertHandlerTests.cs" company="Selenium Committers">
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
[IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
[IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
public class AlertHandlerTests : DriverTestFixture
{
    private IAlerts alerts;

    [SetUp]
    public void FindAlerts()
    {
        RequireBiDi();
        alerts = ((IHasAlerts)Driver).Alerts;
    }

    [Test]
    public async Task ShouldCallTheHandlerForAnAlertThatAClickOpens()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        List<string> seen = [];
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            seen.Add($"{alert.Type}: {alert.Text}");
            await alert.AcceptAsync();
        });

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        Assert.That(seen, Is.EqualTo(new[] { "Alert: cheese" }));
        Assert.That(async () => await Driver.SwitchTo().AlertAsync(), Throws.InstanceOf<NoAlertPresentException>());
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldReturnTheAnswerToAConfirmFromTheScriptThatAskedIt(bool accept)
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()));
        await using AlertHandler handler = await alerts.AddHandlerAsync(alert => accept ? alert.AcceptAsync() : alert.DismissAsync());

        object answer = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return confirm('Sure?')");

        Assert.That(answer, Is.EqualTo(accept));
    }

    [Test]
    public async Task ShouldReturnTheTextThatTheHandlerTypesIntoAPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()));
        string defaultValue = null;
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            defaultValue = alert.DefaultValue;
            await alert.SendKeysAsync("cheddar");
            await alert.AcceptAsync();
        });

        object answer = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return prompt('Which cheese?', 'brie')");

        Assert.That(answer, Is.EqualTo("cheddar"));
        Assert.That(defaultValue, Is.EqualTo("brie"));
    }

    [Test]
    public async Task ShouldLeaveAnAlertThatTheHandlerDoesNotCloseForTheAlertApi()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        HandledAlert kept = null;
        await using AlertHandler handler = await alerts.AddHandlerAsync(alert => kept = alert);

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        // A handler replaces the session's unhandled prompt behavior, so the alert is treated as under "ignore".
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());
        IAlert alert = await Driver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo("cheese"));
        await alert.AcceptAsync();
        Assert.That(async () => await kept.AcceptAsync(), Throws.InstanceOf<NoAlertPresentException>());
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldLetTheTestCloseAnAlertThatTheHandlerPassedOn()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        TaskCompletionSource<HandledAlert> passedOn = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using AlertHandler handler = await alerts.AddHandlerAsync(alert => passedOn.SetResult(alert));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        await (await passedOn.Task).DismissAsync();

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [TestCase("alert('cheese'); HTMLFormElement.prototype.submit.call(document.forms[0]);")]
    [TestCase("setTimeout(() => { alert('cheese'); HTMLFormElement.prototype.submit.call(document.forms[0]); }, 0);")]
    [TestCase("setTimeout(() => { alert('cheese'); location.href = document.forms[0].action; }, 0);")]
    public async Task ShouldWaitForThePageThatAnAlertClosedByAHandlerLeadsTo(string script)
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("form_handling_js_submit.html"));
        TaskCompletionSource<bool> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            await alert.AcceptAsync();
            closed.SetResult(true);
        });

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script);
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(await Driver.GetUrlAsync(), Does.Contain("submitted_page.html"));
    }

    [Test]
    public async Task ShouldCallOnlyTheNewestHandler()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        List<string> called = [];
        await using AlertHandler older = await alerts.AddHandlerAsync(alert => DismissAsync(called, "older", alert));
        await using AlertHandler newer = await alerts.AddHandlerAsync(alert => DismissAsync(called, "newer", alert));

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        await alerts.RemoveHandlerAsync(newer);
        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        Assert.That(called, Is.EqualTo(new[] { "newer", "older" }));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldNotCallAHandlerForAnotherWindow()
    {
        string first = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        string second = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().WindowAsync(first);
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        bool isCalled = false;
        await using AlertHandler handler = await alerts.AddHandlerAsync(_ => isCalled = true, new AlertHandlerOptions { WindowHandle = second });

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        IAlert alert = await Driver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo("cheese"));
        await alert.AcceptAsync();
        Assert.That(isCalled, Is.False);
    }

    [Test]
    public async Task ShouldFailADriverCommandThatTheHandlerSendsForTheBlockedWindow()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        Exception failure = null;
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            try
            {
                await Driver.GetTitleAsync();
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            await alert.DismissAsync();
        });

        await (await Driver.FindElementAsync(By.Id("alert"))).ClickAsync();

        Assert.That(failure, Is.InstanceOf<UnhandledAlertException>());
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    public async Task ShouldThrowWhatTheHandlerThrowsFromTheCommandThatWaitedForIt()
    {
        await Driver.Navigate().GoToUrlAsync(CreateAlertPage("cheese"));
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            await alert.DismissAsync();
            throw new InvalidOperationException("boom");
        });

        IWebElement link = await Driver.FindElementAsync(By.Id("alert"));

        Assert.That(async () => await link.ClickAsync(), Throws.InstanceOf<WebDriverException>().With.InnerException.InstanceOf<InvalidOperationException>());
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Alerts"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldLeaveThePageWhenTheHandlerAcceptsABeforeUnloadPrompt()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("pageWithOnBeforeUnloadMessage.html"));
        List<AlertType> seen = [];
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            seen.Add(alert.Type);
            await alert.AcceptAsync();
        });

        // A click counts as the user's gesture, without which browsers do not ask.
        await (await Driver.FindElementAsync(By.Id("navigate"))).ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Testing Alerts", "The page was not left");
        Assert.That(seen, Is.EqualTo(new[] { AlertType.BeforeUnload }));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldStayOnThePageWhenTheHandlerDismissesABeforeUnloadPrompt()
    {
        string page = Urls.WhereIs("pageWithOnBeforeUnloadMessage.html");
        await Driver.Navigate().GoToUrlAsync(page);
        int asked = 0;
        await using AlertHandler handler = await alerts.AddHandlerAsync(async alert =>
        {
            asked++;
            await alert.DismissAsync();
        });

        await (await Driver.FindElementAsync(By.Id("navigate"))).ClickAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("alerts.html"));

        Assert.That(asked, Is.EqualTo(2));
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Page with OnBeforeUnload handler"));
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(page));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldAcceptABeforeUnloadPromptThatNoHandlerIsFor()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("pageWithOnBeforeUnloadMessage.html"));

        await (await Driver.FindElementAsync(By.Id("navigate"))).ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Testing Alerts", "The page was not left");
        Assert.That(async () => await Driver.SwitchTo().AlertAsync(), Throws.InstanceOf<NoAlertPresentException>());
    }

    private static async Task DismissAsync(List<string> called, string name, HandledAlert alert)
    {
        called.Add(name);
        await alert.DismissAsync();
    }

    private static string CreateAlertPage(string alertText)
    {
        return Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Testing Alerts")
            .WithBody("<a href='#' id='alert' onclick='alert(\"" + alertText + "\");'>click me</a>"));
    }
}
