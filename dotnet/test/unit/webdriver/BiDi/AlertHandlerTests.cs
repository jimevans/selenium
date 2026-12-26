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

using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class AlertHandlerTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldCallTheHandlerWithTheAlert()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        HandledAlert seen = null;
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            seen = alert;
            await alert.AcceptAsync();
        });

        await OpenPromptAsync(driver, "prompt");
        await driver.GetTitleAsync();

        Assert.That(seen.Type, Is.EqualTo(AlertType.Prompt));
        Assert.That(seen.Text, Is.EqualTo("hello"));
        Assert.That(seen.DefaultValue, Is.EqualTo("default"));
        Assert.That(seen.WindowHandle, Is.EqualTo(FakeRemoteEnd.Window));
        JsonObject handled = GetHandledPrompts().Single();
        Assert.That((bool)handled["accept"], Is.True);
        Assert.That((string)handled["userText"], Is.EqualTo("default"));
    }

    [Test]
    public async Task ShouldSendTheTextTypedIntoAPromptByTheHandler()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            await alert.SendKeysAsync("typed");
            await alert.AcceptAsync();
        });

        await OpenPromptAsync(driver, "prompt");
        await driver.GetTitleAsync();

        Assert.That((string)GetHandledPrompts().Single()["userText"], Is.EqualTo("typed"));
    }

    [Test]
    public async Task ShouldLetTheScriptThatOpenedTheAlertReturnItsResult()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        TaskCompletionSource<bool> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        AllowPromptsToBeHandled("confirm", closed);
        RemoteEnd.Answer("script.callFunction", async _ =>
        {
            await SendPromptOpenedAsync("confirm");

            // The browser answers once the prompt has closed.
            await closed.Task;
            return FakeRemoteEnd.CreateScriptResult("true");
        });
        await driver.Alerts.AddHandlerAsync(alert => alert.AcceptAsync());

        Assert.That(await driver.ExecuteScriptAsync("return confirm('hello')"), Is.True);
    }

    [Test]
    public async Task ShouldTreatAnAlertTheHandlerLeavesOpenAsIgnored()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.Alerts.AddHandlerAsync(_ => { });

        await OpenPromptAsync(driver, "alert");

        // The session's behavior is "dismiss and notify", which would close it.
        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo("hello"));
        Assert.That(GetHandledPrompts(), Is.Empty);
        Assert.That(await (await driver.SwitchTo().AlertAsync()).GetTextAsync(), Is.EqualTo("hello"));
    }

    [Test]
    public async Task ShouldWaitBeforeTheNextCommandForANavigationThatClosingTheAlertLetsBegin()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        TaskCompletionSource<bool> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            await alert.AcceptAsync();
            closed.SetResult(true);
        });
        TaskCompletionSource<bool> asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            if ((string)parameters["arguments"][0]["value"] == "hasNavigated")
            {
                asked.TrySetResult(true);
            }

            return Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult("true"));
        });
        await OpenPromptAsync(driver, "alert");
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Task command = driver.GetTitleAsync();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await RemoteEnd.SendNavigationEventAsync("navigationStarted", "navigation-1");
        Assert.That(command.IsCompleted, Is.False);
        await RemoteEnd.SendNavigationEventAsync("load", "navigation-1");

        await command.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task ShouldWaitForANavigationWhoseStartWasNotAnnounced()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        TaskCompletionSource<bool> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            await alert.AcceptAsync();
            closed.SetResult(true);
        });
        TaskCompletionSource<bool> asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            if ((string)parameters["arguments"][0]["value"] == "hasNavigated")
            {
                // Firefox never answers a script that a navigation cuts off.
                asked.TrySetResult(true);
                return new TaskCompletionSource<JsonNode>().Task;
            }

            return Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult("true"));
        });
        await OpenPromptAsync(driver, "beforeunload");
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Task command = driver.GetTitleAsync();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await RemoteEnd.SendNavigationEventAsync("navigationCommitted", "navigation-1");
        Assert.That(command.IsCompleted, Is.False);
        await RemoteEnd.SendNavigationEventAsync("load", "navigation-1");

        await command.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task ShouldCallOnlyTheNewestHandler()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        List<string> called = [];
        await driver.Alerts.AddHandlerAsync(alert => Record(called, "older", alert));
        await driver.Alerts.AddHandlerAsync(alert => Record(called, "newer", alert));

        await OpenPromptAsync(driver, "alert");
        await driver.GetTitleAsync();

        Assert.That(called, Is.EqualTo(new[] { "newer" }));
    }

    [Test]
    public async Task ShouldHandBackToTheOlderHandlerWhenTheNewerIsRemoved()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        List<string> called = [];
        await driver.Alerts.AddHandlerAsync(alert => Record(called, "older", alert));
        AlertHandler newer = await driver.Alerts.AddHandlerAsync(alert => Record(called, "newer", alert));

        await driver.Alerts.RemoveHandlerAsync(newer);
        await OpenPromptAsync(driver, "alert");
        await driver.GetTitleAsync();

        Assert.That(called, Is.EqualTo(new[] { "older" }));
    }

    [Test]
    public async Task ShouldApplyTheUnhandledPromptBehaviorOnceNoHandlerIsLeft()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AlertHandler handler = await driver.Alerts.AddHandlerAsync(_ => Assert.Fail("The handler was removed"));

        await handler.DisposeAsync();
        await OpenPromptAsync(driver, "alert");

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());
        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.False);
    }

    [Test]
    public async Task ShouldNotCallAHandlerForAnotherWindow()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "window-2", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = null, ["children"] = null, ["parent"] = null });

        // Events are handled in order, so the new window is known once a later command has been answered.
        await driver.GetTitleAsync();
        bool isCalled = false;
        await driver.Alerts.AddHandlerAsync(_ => isCalled = true, new AlertHandlerOptions { WindowHandle = "window-2" });

        await OpenPromptAsync(driver, "alert");

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());
        Assert.That(isCalled, Is.False);
    }

    [Test]
    public async Task ShouldThrowWhatTheHandlerThrowsFromTheCommandThatWaitedForIt()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            await alert.DismissAsync();
            throw new InvalidOperationException("boom");
        });

        await OpenPromptAsync(driver, "alert");

        Assert.That(
            async () => await driver.GetTitleAsync(),
            Throws.InstanceOf<WebDriverException>().With.Message.Contains("alert handler failed").And.InnerException.InstanceOf<InvalidOperationException>());
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldFailADriverCommandThatTheHandlerSendsForTheBlockedWindow()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        Exception failure = null;
        IReadOnlyCollection<string> handles = null;
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            try
            {
                await driver.GetTitleAsync();
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            // A command that does not depend on the page is not blocked.
            handles = await driver.GetWindowHandlesAsync();
            await alert.DismissAsync();
        });

        await OpenPromptAsync(driver, "alert");
        await driver.GetTitleAsync();

        Assert.That(failure, Is.InstanceOf<UnhandledAlertException>());
        Assert.That(handles, Is.EqualTo(new[] { FakeRemoteEnd.Window }));
    }

    [Test]
    public async Task ShouldGiveUpOnAHandlerThatDoesNotFinishWithinTheCommandTimeout()
    {
        RemoteWebDriver driver = await CreateDriverAsync(commandTimeout: TimeSpan.FromSeconds(2));
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await driver.Alerts.AddHandlerAsync(_ => release.Task);
        try
        {
            await OpenPromptAsync(driver, "alert");

            Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<WebDriverTimeoutException>().With.Message.Contains("alert handler did not finish"));

            // It is treated as left open from then on, without waiting again.
            Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());
        }
        finally
        {
            release.SetResult(true);
        }
    }

    [Test]
    public async Task ShouldAcceptABeforeUnloadPromptThatNoHandlerIsFor()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await OpenPromptAsync(driver, "beforeunload");

        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.True);
    }

    [Test]
    public async Task ShouldCallTheHandlerForABeforeUnloadPrompt()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AlertType? type = null;
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            type = alert.Type;
            await alert.DismissAsync();
        });

        await OpenPromptAsync(driver, "beforeunload");
        await driver.GetTitleAsync();

        Assert.That(type, Is.EqualTo(AlertType.BeforeUnload));
        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.False);
    }

    [Test]
    public async Task ShouldNotCallTheHandlerForAPromptTheBrowserClosesItself()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        bool isCalled = false;
        await driver.Alerts.AddHandlerAsync(_ => isCalled = true);

        await RemoteEnd.SendEventAsync("browsingContext.userPromptOpened", new JsonObject { ["context"] = FakeRemoteEnd.Window, ["type"] = "beforeunload", ["handler"] = "accept", ["message"] = string.Empty });
        await driver.GetWindowHandlesAsync();

        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
        Assert.That(isCalled, Is.False);
        Assert.That(GetHandledPrompts(), Is.Empty);
    }

    [Test]
    public async Task ShouldReportThatAHandledAlertHasClosed()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        HandledAlert kept = null;
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            kept = alert;
            await alert.AcceptAsync();
        });

        await OpenPromptAsync(driver, "alert");
        await driver.GetTitleAsync();

        Assert.That(async () => await kept.DismissAsync(), Throws.InstanceOf<NoAlertPresentException>());
    }

    [Test]
    public async Task ShouldLetTheTestActOnAnAlertTheHandlerPassedOn()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        HandledAlert kept = null;
        await driver.Alerts.AddHandlerAsync(alert => kept = alert);

        await OpenPromptAsync(driver, "confirm");
        await driver.GetWindowHandlesAsync();
        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());
        await kept.AcceptAsync();

        Assert.That((bool)GetHandledPrompts().Single()["accept"], Is.True);
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldRefuseToTypeIntoAnAlert()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        Exception failure = null;
        await driver.Alerts.AddHandlerAsync(async alert =>
        {
            failure = await CatchAsync(() => alert.SendKeysAsync("typed"));
            await alert.DismissAsync();
        });

        await OpenPromptAsync(driver, "alert");
        await driver.GetTitleAsync();

        Assert.That(failure, Is.InstanceOf<ElementNotInteractableException>());
    }

    [Test]
    public async Task ShouldRefuseAHandlerForBothAWindowAndAUserContext()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(
            async () => await driver.Alerts.AddHandlerAsync(_ => { }, new AlertHandlerOptions { WindowHandle = FakeRemoteEnd.Window, UserContext = "default" }),
            Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldRefuseAHandlerForAWindowThatDoesNotExist()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(
            async () => await driver.Alerts.AddHandlerAsync(_ => { }, new AlertHandlerOptions { WindowHandle = "no-such-window" }),
            Throws.InstanceOf<NoSuchWindowException>());
    }

    [Test]
    public async Task ShouldRefuseToRemoveAHandlerTwice()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        AlertHandler handler = await driver.Alerts.AddHandlerAsync(_ => { });

        await driver.Alerts.RemoveHandlerAsync(handler);

        Assert.That(async () => await driver.Alerts.RemoveHandlerAsync(handler), Throws.ArgumentException);
        Assert.That(async () => await handler.DisposeAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldNeedBiDiForAlertHandlers()
    {
        RemoteEnd.OffersBiDi = false;
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(async () => await driver.Alerts.AddHandlerAsync(_ => { }), Throws.InstanceOf<WebDriverException>().With.Message.Contains("BiDi"));
    }

    private static async Task Record(List<string> called, string name, HandledAlert alert)
    {
        called.Add(name);
        await alert.DismissAsync();
    }

    private static async Task<Exception> CatchAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private void AllowPromptsToBeHandled(string type, TaskCompletionSource<bool> closed = null)
    {
        RemoteEnd.Answer("browsingContext.handleUserPrompt", async parameters =>
        {
            await RemoteEnd.SendEventAsync("browsingContext.userPromptClosed", new JsonObject { ["context"] = FakeRemoteEnd.Window, ["accepted"] = (bool)parameters["accept"], ["type"] = type });
            closed?.TrySetResult(true);
            return new JsonObject();
        });
    }

    private async Task OpenPromptAsync(RemoteWebDriver driver, string type)
    {
        AllowPromptsToBeHandled(type);
        await SendPromptOpenedAsync(type);

        // Events are handled in order, so the prompt is known once a later command has been answered. Getting the
        // window handles does not wait for a prompt or its handler.
        await driver.GetWindowHandlesAsync();
    }

    private Task SendPromptOpenedAsync(string type)
    {
        JsonObject prompt = new() { ["context"] = FakeRemoteEnd.Window, ["type"] = type, ["handler"] = "ignore", ["message"] = type == "beforeunload" ? string.Empty : "hello" };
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
