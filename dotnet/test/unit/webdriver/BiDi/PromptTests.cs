// <copyright file="PromptTests.cs" company="Selenium Committers">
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

using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class PromptTests : BiDiTestFixture
{
    [TestCase(UnhandledPromptBehavior.Accept, true)]
    [TestCase(UnhandledPromptBehavior.Dismiss, false)]
    public async Task ShouldCloseAnUnexpectedPromptAndCarryOn(UnhandledPromptBehavior behavior, bool isAccepted)
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", behavior);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.EqualTo(isAccepted));
    }

    [TestCase(null, false)]
    [TestCase(UnhandledPromptBehavior.AcceptAndNotify, true)]
    [TestCase(UnhandledPromptBehavior.DismissAndNotify, false)]
    public async Task ShouldCloseAnUnexpectedPromptAndReportIt(UnhandledPromptBehavior? behavior, bool isAccepted)
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", behavior);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo("hello"));

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.EqualTo(isAccepted));
    }

    [Test]
    public async Task ShouldLeaveAnUnexpectedPromptOpenWhenAskedTo()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", UnhandledPromptBehavior.Ignore);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());

        Assert.That(GetHandledPrompts(), Is.Empty);
        Assert.That(await (await driver.SwitchTo().AlertAsync()).GetTextAsync(), Is.EqualTo("hello"));
    }

    [Test]
    public async Task ShouldUseTheBehaviorForEachTypeOfPrompt()
    {
        // The type is deprecated, but still works while it exists.
#pragma warning disable CS0618 // Type or member is obsolete
        UserPromptHandler.PerPromptType behavior = new() { Confirm = UnhandledPromptBehavior.Accept, Default = UnhandledPromptBehavior.Dismiss };
#pragma warning restore CS0618 // Type or member is obsolete
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("confirm", behavior);

        await driver.GetTitleAsync();

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.True);
    }

    [Test]
    public async Task ShouldSendTheTextTypedIntoAPrompt()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("prompt", null);
        IAlert alert = await driver.SwitchTo().AlertAsync();

        await alert.SendKeysAsync("typed");
        await alert.AcceptAsync();

        Assert.That((string)GetHandledPrompts().Single()["userText"], Is.EqualTo("typed"));
    }

    [Test]
    public async Task ShouldSendTheDefaultValueOfAPromptWhenNothingIsTyped()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("prompt", null);

        await (await driver.SwitchTo().AlertAsync()).AcceptAsync();

        Assert.That((string)GetHandledPrompts().Single()["userText"], Is.EqualTo("default"));
    }

    [Test]
    public async Task ShouldFailToTypeIntoAnAlert()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", null);
        IAlert alert = await driver.SwitchTo().AlertAsync();

        Assert.That(async () => await alert.SendKeysAsync("typed"), Throws.InstanceOf<ElementNotInteractableException>());
    }

    [Test]
    public async Task ShouldReturnFromAScriptThatOpensAPrompt()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        TaskCompletionSource<JsonNode> unanswered = new();
        RemoteEnd.Answer("script.callFunction", async _ =>
        {
            await OpenPromptAsync("alert");
            return await unanswered.Task;
        });

        Assert.That(await driver.ExecuteScriptAsync("alert('hello')"), Is.Null);
        Assert.That(await (await driver.SwitchTo().AlertAsync()).GetTextAsync(), Is.EqualTo("hello"));
    }

    [TestCase(null)]
    [TestCase(UnhandledPromptBehavior.Ignore)]
    public async Task ShouldReturnNothingFromAReadThatAPromptInterruptsAndReportItNext(UnhandledPromptBehavior? behavior)
    {
        // Classic drivers do this too.
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = behavior });
        AllowPromptsToBeHandled("alert");
        InterruptOnce("script.callFunction", null);

        Assert.That(await driver.GetTitleAsync(), Is.Empty);

        Assert.That(GetHandledPrompts(), Is.Empty);
        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo("hello"));
    }

    [Test]
    public async Task ShouldGoOnFindingAnElementWhenPromptsAreClosedSilently()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Accept });
        AllowPromptsToBeHandled("alert");
        JsonObject found = new() { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) };
        InterruptOnce("browsingContext.locateNodes", () => found.DeepClone());

        Assert.That(await driver.FindElementAsync(By.Id("field")), Is.Not.Null);
    }

    [Test]
    public async Task ShouldReportAPromptThatInterruptsFindingAnElement()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AllowPromptsToBeHandled("alert");
        InterruptOnce("browsingContext.locateNodes", null);

        Assert.That(async () => await driver.FindElementAsync(By.Id("field")), Throws.InstanceOf<UnhandledAlertException>());
    }

    [Test]
    public async Task ShouldReportAPromptThatInterruptsAScreenshot()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AllowPromptsToBeHandled("alert");
        InterruptOnce("browsingContext.captureScreenshot", null);

        Assert.That(async () => await driver.GetScreenshotAsync(), Throws.InstanceOf<UnhandledAlertException>());
    }

    [Test]
    public async Task ShouldStillClickWhenAPromptOpensBeforeTheMouseIsUsed()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Accept });
        AllowPromptsToBeHandled("alert");
        RemoteEnd.Answer("browsingContext.locateNodes", new JsonObject { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) });
        IWebElement element = await driver.FindElementAsync(By.Id("button"));
        JsonObject point = new() { ["x"] = 10, ["y"] = 20 };
        InterruptOnce("script.callFunction", () => FakeRemoteEnd.CreateScriptResult(point.ToJsonString()));

        await element.ClickAsync();

        Assert.That(RemoteEnd.BiDiCalls.Count(call => call.Method == "input.performActions"), Is.EqualTo(1));
        Assert.That(GetHandledPrompts().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldFinishAClickWhosePopupOpensAPromptThatBlocksThePage()
    {
        // A same-origin popup shares its opener's event loop, so a prompt in the popup stops scripts in the opener.
        // Chrome then never answers whether the click began a navigation.
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Ignore });
        RemoteEnd.Answer("browsingContext.locateNodes", new JsonObject { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) });
        IWebElement link = await driver.FindElementAsync(By.Id("open-popup"));
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            string function = (string)parameters["arguments"]?[0]?["value"];
            return function == "hasNavigated"
                ? new TaskCompletionSource<JsonNode>().Task
                : Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult(new JsonObject { ["x"] = 10, ["y"] = 20 }.ToJsonString()));
        });
        RemoteEnd.Answer("input.performActions", async _ =>
        {
            await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "popup-1", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = FakeRemoteEnd.Window, ["children"] = null, ["parent"] = null });
            await RemoteEnd.SendEventAsync("browsingContext.userPromptOpened", new JsonObject { ["context"] = "popup-1", ["type"] = "alert", ["handler"] = "ignore", ["message"] = "onload" });
            return new JsonObject();
        });

        Task click = link.ClickAsync();

        Assert.That(await Task.WhenAny(click, Task.Delay(TimeSpan.FromSeconds(10))), Is.SameAs(click), "The click waited for an answer that the prompt holds back");
        await click;
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldCarryOnWhenAnUnexpectedPromptHasAlreadyClosed(bool isClosingReported)
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", null);
        RemoteEnd.Answer("browsingContext.handleUserPrompt", async _ =>
        {
            // A navigation closes the prompt just before the command reaches the browser.
            if (isClosingReported)
            {
                await RemoteEnd.SendEventAsync("browsingContext.userPromptClosed", new JsonObject { ["context"] = FakeRemoteEnd.Window, ["accepted"] = false, ["type"] = "alert" });
            }

            throw new BiDiErrorException("no such alert", string.Empty);
        });

        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
        Assert.That(GetHandledPrompts().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldReportThatThereIsNoAlertToAcceptWhenItHasAlreadyClosed()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", null);
        RemoteEnd.Answer("browsingContext.handleUserPrompt", _ => throw new BiDiErrorException("no such alert", string.Empty));
        IAlert alert = await driver.SwitchTo().AlertAsync();

        Assert.That(async () => await alert.AcceptAsync(), Throws.InstanceOf<NoAlertPresentException>());
        Assert.That(async () => await driver.SwitchTo().AlertAsync(), Throws.InstanceOf<NoAlertPresentException>());
    }

    [Test]
    public async Task ShouldClosePromptThatOpensBeforeTheDriverRunsACommandAndRunItAgain()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Accept });
        AllowPromptsToBeHandled("alert");
        WebElement element = await FindButtonAsync(driver);
        AnswerRoleAfterPromptOnce();

        Assert.That(await element.GetComputedAccessibleRoleAsync(), Is.EqualTo("button"));

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.True);
        Assert.That(RemoteEnd.HttpCalls.Count(call => call.Path.EndsWith("/computedrole")), Is.EqualTo(2));
    }

    [Test]
    public async Task ShouldReportPromptThatOpensBeforeTheDriverRunsACommand()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AllowPromptsToBeHandled("alert");
        WebElement element = await FindButtonAsync(driver);
        AnswerRoleAfterPromptOnce();

        // The browser driver left it open, as the session told it to. The default behavior closes it and reports it.
        Assert.That(async () => await element.GetComputedAccessibleRoleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo("hello"));

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.False);
        Assert.That(RemoteEnd.HttpCalls.Count(call => call.Path.EndsWith("/computedrole")), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldLetAnAlertHandlerClosePromptThatOpensBeforeTheDriverRunsACommand()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AllowPromptsToBeHandled("alert");
        WebElement element = await FindButtonAsync(driver);
        await driver.Alerts.AddHandlerAsync(alert => alert.DismissAsync());
        AnswerRoleAfterPromptOnce();

        Assert.That(await element.GetComputedAccessibleRoleAsync(), Is.EqualTo("button"));

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.False);
    }

    private async Task<WebElement> FindButtonAsync(RemoteWebDriver driver)
    {
        RemoteEnd.Answer("browsingContext.locateNodes", new JsonObject { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) });
        return (WebElement)await driver.FindElementAsync(By.Id("button"));
    }

    // The first request finds a prompt that opened after the client checked for one. Later ones work normally.
    private void AnswerRoleAfterPromptOnce()
    {
        bool hasPromptOpened = false;
        RemoteEnd.HttpAnswers["/computedrole"] = async () =>
        {
            if (hasPromptOpened)
            {
                return "button";
            }

            hasPromptOpened = true;
            await OpenPromptAsync("alert");
            return new JsonObject { ["error"] = "unexpected alert open", ["message"] = "unexpected alert open: {Alert text : hello}", ["stacktrace"] = string.Empty };
        };
    }

    private void AllowPromptsToBeHandled(string type)
    {
        RemoteEnd.Answer("browsingContext.handleUserPrompt", async parameters =>
        {
            await RemoteEnd.SendEventAsync("browsingContext.userPromptClosed", new JsonObject { ["context"] = FakeRemoteEnd.Window, ["accepted"] = (bool)parameters["accept"], ["type"] = type });
            return new JsonObject();
        });
    }

    // The first command gets a prompt instead of an answer, as when a timer opens one. Later ones work normally.
    private void InterruptOnce(string method, Func<JsonNode> laterAnswer)
    {
        bool isInterrupted = false;
        RemoteEnd.Answer(method, async parameters =>
        {
            if (!isInterrupted)
            {
                isInterrupted = true;
                await OpenPromptAsync("alert");
                return await new TaskCompletionSource<JsonNode>().Task;
            }

            return laterAnswer?.Invoke() ?? FakeRemoteEnd.CreateScriptResult("null");
        });
    }

    [Test]
    public async Task ShouldWaitForANavigationThatClosingAPromptLetsBegin()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", UnhandledPromptBehavior.Ignore);
        TaskCompletionSource<bool> asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            Assert.That((string)parameters["arguments"][0]["value"], Is.EqualTo("hasNavigated"));
            asked.TrySetResult(true);
            return Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult("true"));
        });

        Task dismissal = (await driver.SwitchTo().AlertAsync()).DismissAsync();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await RemoteEnd.SendNavigationEventAsync("navigationStarted", "navigation-1");
        Assert.That(dismissal.IsCompleted, Is.False);
        await RemoteEnd.SendNavigationEventAsync("load", "navigation-1");

        await dismissal.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task ShouldWaitForANavigationWhoseStartWasNotAnnounced()
    {
        RemoteWebDriver driver = await CreateDriverWithPromptAsync("alert", UnhandledPromptBehavior.Ignore);
        TaskCompletionSource<bool> asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            Assert.That((string)parameters["arguments"][0]["value"], Is.EqualTo("hasNavigated"));

            // Firefox never answers a script that a navigation cuts off.
            asked.TrySetResult(true);
            return new TaskCompletionSource<JsonNode>().Task;
        });

        Task dismissal = (await driver.SwitchTo().AlertAsync()).DismissAsync();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await RemoteEnd.SendNavigationEventAsync("navigationCommitted", "navigation-1");
        Assert.That(dismissal.IsCompleted, Is.False);
        await RemoteEnd.SendNavigationEventAsync("load", "navigation-1");

        await dismissal.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task ShouldWaitForTheNavigationOfAScriptThatMayHaveSubmittedAForm()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        TaskCompletionSource<bool> asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            if ((string)parameters["arguments"][0]["value"] == "hasNavigated")
            {
                asked.TrySetResult(true);
                return Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult("true"));
            }

            JsonObject answer = FakeRemoteEnd.CreateScriptResult("null");
            answer["result"]["value"][1] = new JsonObject { ["type"] = "null" };
            return Task.FromResult<JsonNode>(answer);
        });

        Task script = driver.ExecuteScriptAsync("document.forms[0].submit()");
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await RemoteEnd.SendNavigationEventAsync("navigationStarted", "navigation-1");
        Assert.That(script.IsCompleted, Is.False);
        await RemoteEnd.SendNavigationEventAsync("load", "navigation-1");

        await script.WaitAsync(TimeSpan.FromSeconds(30));
    }

    private async Task<RemoteWebDriver> CreateDriverWithPromptAsync(string type, UserPromptHandler behavior)
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UnhandledPromptBehavior = behavior });
        AllowPromptsToBeHandled(type);
        await OpenPromptAsync(type);

        // Events are handled in order, so the prompt is known once a later command has been answered.
        await driver.GetWindowHandlesAsync();
        return driver;
    }

    private Task OpenPromptAsync(string type)
    {
        JsonObject prompt = new() { ["context"] = FakeRemoteEnd.Window, ["type"] = type, ["handler"] = "ignore", ["message"] = "hello" };
        if (type == "prompt")
        {
            prompt["defaultValue"] = "default";
        }

        return RemoteEnd.SendEventAsync("browsingContext.userPromptOpened", prompt);
    }

    private IEnumerable<JsonObject> GetHandledPrompts()
    {
        return RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.handleUserPrompt").Select(call => call.Parameters);
    }
}
