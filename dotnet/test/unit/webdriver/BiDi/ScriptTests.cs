// <copyright file="ScriptTests.cs" company="Selenium Committers">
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
using System.Threading;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class ScriptTests : BiDiTestFixture
{
    private int preloadCount;
    private string typeOfAnswer;
    private JsonObject failure;
    private RemoteWebDriver driver;

    [SetUp]
    public async Task CreateDriverForScriptsAsync()
    {
        preloadCount = 0;
        typeOfAnswer = "function";
        failure = null;
        RemoteEnd.Answer("script.addPreloadScript", _ => Task.FromResult<JsonNode>(new JsonObject { ["script"] = "script-" + Interlocked.Increment(ref preloadCount) }));
        RemoteEnd.Answer("script.removePreloadScript", new JsonObject());
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            if (((string)parameters["functionDeclaration"]).Contains("typeof ("))
            {
                return Task.FromResult<JsonNode>(failure?.DeepClone() ?? new JsonObject { ["type"] = "success", ["realm"] = "realm-1", ["result"] = new JsonObject { ["type"] = "string", ["value"] = typeOfAnswer } });
            }

            return Task.FromResult<JsonNode>(FakeRemoteEnd.CreateScriptResult("42"));
        });
        driver = await CreateDriverAsync();
    }

    [Test]
    public async Task ShouldRunAFunctionExpressionWithItsArguments()
    {
        object result = await driver.Script.ExecuteAsync("(a, b) => a + b", 1, 2);

        Assert.That(result, Is.EqualTo(42L));
        JsonObject call = GetUserScriptCall();
        Assert.That((string)call["functionDeclaration"], Does.Contain("return ((a, b) => a + b\n).apply(null, arguments)"));
        Assert.That((string)call["arguments"][0]["value"], Is.EqualTo("[1,2]"));
    }

    [Test]
    public async Task ShouldRunAFunctionBodyAsItIs()
    {
        await driver.Script.ExecuteAsync("return document.title", new ScriptOptions { Body = true }, []);

        string declaration = (string)GetUserScriptCall()["functionDeclaration"];
        Assert.That(declaration, Does.Contain("return document.title"));
        Assert.That(declaration, Does.Not.Contain(".apply(null, arguments)"));
    }

    [Test]
    public async Task ShouldRunInAnotherWindowAndSandbox()
    {
        await OpenSecondWindowAsync();

        await driver.Script.ExecuteAsync("() => 1", new ScriptOptions { WindowHandle = "window-2", Sandbox = "mine" }, []);

        JsonNode target = GetUserScriptCall()["target"];
        Assert.That(target.ToJsonString(), Is.EqualTo("""{"context":"window-2","sandbox":"mine"}"""));
    }

    [Test]
    public void ShouldRefuseToRunInAWindowThatDoesNotExist()
    {
        Assert.That(
            async () => await driver.Script.ExecuteAsync("() => 1", new ScriptOptions { WindowHandle = "no-such-window" }, []),
            Throws.TypeOf<NoSuchWindowException>());
    }

    [Test]
    public void ShouldReportAnExceptionFirefoxCouldNotDescribeAsAJavaScriptError()
    {
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            string declaration = (string)parameters["functionDeclaration"];
            throw declaration.Contains("rancid")
                ? new BiDiErrorException("unknown error", "Error: Missing stack, unable to build exceptionDetails for exception: Error: rancid cheese")
                : new BiDiErrorException("unknown error", "something else went wrong");
        });

        Assert.That(
            async () => await driver.Script.ExecuteAsync("() => { throw new Error('rancid cheese') }"),
            Throws.TypeOf<JavaScriptException>().With.Message.Contains("Error: rancid cheese"));
        Assert.That(
            async () => await driver.ExecuteScriptAsync("throw new Error('rancid cheese')"),
            Throws.TypeOf<JavaScriptException>().With.Message.Contains("Error: rancid cheese"));
        Assert.That(
            async () => await driver.ExecuteScriptAsync("return 1"),
            Throws.InstanceOf<WebDriverException>().And.Not.InstanceOf<JavaScriptException>());
    }

    [Test]
    public async Task ShouldPinAScriptForPagesThatLoadLater()
    {
        PinnedScript pinned = await driver.Script.PinAsync("(element) => element.id", new PinOptions { WindowHandle = FakeRemoteEnd.Window, Sandbox = "mine" });

        JsonObject preload = GetPreloads().Last();
        Assert.That((string)preload["functionDeclaration"], Does.Contain("(element) => element.id"));
        Assert.That((string)preload["functionDeclaration"], Does.Contain(pinned.Handle));
        Assert.That(preload["contexts"].ToJsonString(), Is.EqualTo($"[\"{FakeRemoteEnd.Window}\"]"));
        Assert.That((string)preload["sandbox"], Is.EqualTo("mine"));
        Assert.That(pinned.Sandbox, Is.EqualTo("mine"));

        // Only the check that it is a function ran in the page already loaded.
        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "script.callFunction").Select(call => (string)call.Parameters["functionDeclaration"]), Has.None.Contains(pinned.Handle));
    }

    [Test]
    public void ShouldRefuseToPinWhatIsNotAFunction()
    {
        typeOfAnswer = "number";
        int preloadsBefore = GetPreloads().Count();

        Assert.That(async () => await driver.Script.PinAsync("42"), Throws.ArgumentException);
        Assert.That(GetPreloads().Count(), Is.EqualTo(preloadsBefore));
    }

    [Test]
    public void ShouldRefuseToPinWhatDoesNotCompile()
    {
        failure = new JsonObject
        {
            ["type"] = "exception",
            ["realm"] = "realm-1",
            ["exceptionDetails"] = new JsonObject
            {
                ["columnNumber"] = 0,
                ["lineNumber"] = 0,
                ["text"] = "SyntaxError: cheese",
                ["exception"] = new JsonObject { ["type"] = "error" },
                ["stackTrace"] = new JsonObject { ["callFrames"] = new JsonArray() },
            },
        };
        int preloadsBefore = GetPreloads().Count();

        Assert.That(async () => await driver.Script.PinAsync("() => { return }}"), Throws.InstanceOf<JavaScriptException>().With.Message.Contains("SyntaxError: cheese"));
        Assert.That(GetPreloads().Count(), Is.EqualTo(preloadsBefore));
    }

    [Test]
    public async Task ShouldRunAPinnedScriptByItsHandleInItsSandbox()
    {
        PinnedScript pinned = await driver.Script.PinAsync("(a) => a", new PinOptions { Sandbox = "mine" });

        await driver.Script.ExecuteAsync(pinned, 3);

        JsonObject call = GetUserScriptCall();
        Assert.That((string)call["functionDeclaration"], Does.Contain("__seleniumPinned").And.Contain(pinned.Handle));
        Assert.That((string)call["target"]["sandbox"], Is.EqualTo("mine"));
        Assert.That(async () => await driver.Script.ExecuteAsync(pinned, new ScriptOptions { Sandbox = "other" }, []), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldUnpinAScriptOnce()
    {
        PinnedScript pinned = await driver.Script.PinAsync("() => 1");
        string preloadId = $"script-{preloadCount}";

        await driver.Script.UnpinAsync(pinned);

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "script.removePreloadScript").Select(call => (string)call.Parameters["script"]), Is.EqualTo(new[] { preloadId }));
        Assert.That(async () => await driver.Script.UnpinAsync(pinned), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldReportAConsoleMessageWithItsArguments()
    {
        using EventRecorder<ConsoleMessage> messages = new();
        await driver.Script.AddConsoleMessageHandlerAsync(messages.Add);

        await SendErrorAsync();
        await SendConsoleMessageAsync(FakeRemoteEnd.Window);

        ConsoleMessage message = await messages.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(message.Level, Is.EqualTo(ConsoleMessageLevel.Warning));
        Assert.That(message.Type, Is.EqualTo("warn"));
        Assert.That(message.Text, Is.EqualTo("cheese element"));
        Assert.That(message.WindowHandle, Is.EqualTo(FakeRemoteEnd.Window));
        Assert.That(message.Arguments, Has.Count.EqualTo(3));
        Assert.That(message.Arguments[0], Is.EqualTo("cheese"));
        Assert.That(message.Arguments[1], Is.InstanceOf<IWebElement>());
        Assert.That(message.Arguments[2], Is.EqualTo(7L));
        Assert.That(messages.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldReportAJavaScriptErrorWithItsStackTrace()
    {
        using EventRecorder<JavaScriptError> errors = new();
        await driver.Script.AddJavaScriptErrorHandlerAsync(errors.Add);

        await SendConsoleMessageAsync(FakeRemoteEnd.Window);
        await SendErrorAsync();

        JavaScriptError error = await errors.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(error.Message, Is.EqualTo("Error: cheese"));
        Assert.That(error.StackTrace, Is.EqualTo("    at explode (http://page.test/:3:5)"));
        Assert.That(error.WindowHandle, Is.EqualTo(FakeRemoteEnd.Window));
        Assert.That(errors.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldOnlyReportTheWindowAHandlerIsFor()
    {
        await OpenSecondWindowAsync();
        using EventRecorder<ConsoleMessage> messages = new();
        await driver.Script.AddConsoleMessageHandlerAsync(messages.Add, new ScriptHandlerOptions { WindowHandle = "window-2" });

        await SendConsoleMessageAsync(FakeRemoteEnd.Window);
        await SendConsoleMessageAsync("window-2");

        ConsoleMessage message = await messages.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(message.WindowHandle, Is.EqualTo("window-2"));
        Assert.That(messages.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldLogAFailedHandlerAndGoOn()
    {
        using EventRecorder<JavaScriptError> errors = new();
        await driver.Script.AddJavaScriptErrorHandlerAsync((Action<JavaScriptError>)(_ => throw new InvalidOperationException("handler error")));
        await driver.Script.AddJavaScriptErrorHandlerAsync(errors.Add);

        await SendErrorAsync();
        await SendErrorAsync();

        await errors.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        await errors.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldRunAnEventHandlerScriptNowAndInPagesThatLoadLater()
    {
        using EventRecorder<ScriptEvent> events = new();
        ScriptHandler handler = await driver.Script.AddEventHandlerAsync("(emit) => emit(document.body)", events.Add, new ScriptEventHandlerOptions { Sandbox = "mine" });

        JsonObject preload = GetPreloads().Last();
        string channel = (string)preload["arguments"][0]["value"]["channel"];
        Assert.That((string)preload["functionDeclaration"], Is.EqualTo("(emit) => emit(document.body)"));
        Assert.That((string)preload["sandbox"], Is.EqualTo("mine"));
        JsonObject run = RemoteEnd.BiDiCalls.Last(call => call.Method == "script.callFunction").Parameters;
        Assert.That((string)run["functionDeclaration"], Is.EqualTo("(emit) => emit(document.body)"));
        Assert.That((string)run["arguments"][0]["value"]["channel"], Is.EqualTo(channel));

        await SendMessageAsync(channel, CreateNode("element-1"));
        ScriptEvent scriptEvent = await events.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(scriptEvent.Value, Is.InstanceOf<IWebElement>());
        Assert.That(scriptEvent.WindowHandle, Is.EqualTo(FakeRemoteEnd.Window));

        await handler.DisposeAsync();
        await SendMessageAsync(channel, new JsonObject { ["type"] = "string", ["value"] = "late" });
        await driver.GetTitleAsync();
        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "script.removePreloadScript").Select(call => (string)call.Parameters["script"]), Is.EqualTo(new[] { $"script-{preloadCount}" }));
        Assert.That(events.TakeAll(), Is.Empty);
        Assert.That(async () => await driver.Script.RemoveEventHandlerAsync(handler), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldOnlyRunAnEventHandlerScriptInTheDocumentsLoaded()
    {
        int preloadsBefore = GetPreloads().Count();

        await driver.Script.AddEventHandlerAsync("(emit) => emit(1)", _ => { }, new ScriptEventHandlerOptions { LoadedDocumentsOnly = true });

        Assert.That(GetPreloads().Count(), Is.EqualTo(preloadsBefore));
        Assert.That(RemoteEnd.BiDiCalls.Last(call => call.Method == "script.callFunction").Parameters["functionDeclaration"].ToString(), Is.EqualTo("(emit) => emit(1)"));
    }

    [Test]
    public async Task ShouldShapeTheChangesADomMutationHandlerReports()
    {
        using EventRecorder<DomMutation> mutations = new();
        await driver.Script.AddDomMutationHandlerAsync(mutations.Add, new DomMutationHandlerOptions { Types = DomMutationTypes.Attributes | DomMutationTypes.ChildList });
        JsonObject preload = GetPreloads().Last();
        string channel = (string)preload["arguments"][0]["value"]["channel"];
        Assert.That((string)preload["functionDeclaration"], Does.Contain("attributes: true").And.Contain("childList: true").And.Contain("characterData: false"));

        await SendMessageAsync(channel, CreateList(Text("attributes"), CreateNode("element-1"), Text("class"), new JsonObject { ["type"] = "null" }, Text("on")));
        await SendMessageAsync(channel, CreateList(Text("childList"), CreateNode("element-1"), CreateList(CreateNode("element-2")), CreateList()));

        DomMutation attribute = await mutations.WaitForAsync(m => m.Kind == DomMutationKind.Attribute, TimeSpan.FromSeconds(30));
        Assert.That(attribute.AttributeName, Is.EqualTo("class"));
        Assert.That(attribute.OldValue, Is.Null);
        Assert.That(attribute.NewValue, Is.EqualTo("on"));
        Assert.That(attribute.AddedElements, Is.Null);
        DomMutation children = await mutations.WaitForAsync(m => m.Kind == DomMutationKind.ChildList, TimeSpan.FromSeconds(30));
        Assert.That(children.AddedElements, Has.Count.EqualTo(1));
        Assert.That(children.RemovedElements, Is.Empty);
        Assert.That(children.AttributeName, Is.Null);
    }

    [Test]
    public async Task ShouldNotRemoveAHandlerOfAnotherKind()
    {
        ScriptHandler handler = await driver.Script.AddConsoleMessageHandlerAsync(_ => { });

        Assert.That(async () => await driver.Script.RemoveJavaScriptErrorHandlerAsync(handler), Throws.ArgumentException);
        Assert.That(async () => await driver.Script.RemoveConsoleMessageHandlerAsync(handler), Throws.Nothing);
    }

    [Test]
    public async Task ShouldNeedBiDi()
    {
        RemoteWebDriver classicDriver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(async () => await classicDriver.Script.ExecuteAsync("() => 1"), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi"));
        Assert.That(async () => await classicDriver.Script.AddConsoleMessageHandlerAsync(_ => { }), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi"));
    }

    private static JsonObject Text(string value)
    {
        return new JsonObject { ["type"] = "string", ["value"] = value };
    }

    private static JsonObject CreateNode(string id)
    {
        return new JsonObject { ["type"] = "node", ["sharedId"] = id, ["value"] = new JsonObject { ["nodeType"] = 1, ["childNodeCount"] = 0 } };
    }

    private static JsonObject CreateList(params JsonObject[] items)
    {
        return new JsonObject { ["type"] = "array", ["value"] = new JsonArray(items.Select(item => (JsonNode)item).ToArray()) };
    }

    private async Task OpenSecondWindowAsync()
    {
        await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "window-2", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = null, ["children"] = null, ["parent"] = null });

        // Events are handled in order, so the new window is known once a later command has been answered.
        await driver.GetTitleAsync();
    }

    private IEnumerable<JsonObject> GetPreloads()
    {
        return RemoteEnd.BiDiCalls.Where(call => call.Method == "script.addPreloadScript").Select(call => call.Parameters);
    }

    private JsonObject GetUserScriptCall()
    {
        return RemoteEnd.BiDiCalls.Last(call => call.Method == "script.callFunction" && ((string)call.Parameters["functionDeclaration"]).Contains("callInPage")).Parameters;
    }

    private Task SendConsoleMessageAsync(string context)
    {
        return RemoteEnd.SendEventAsync("log.entryAdded", new JsonObject
        {
            ["type"] = "console",
            ["level"] = "warn",
            ["source"] = new JsonObject { ["realm"] = "realm-1", ["context"] = context },
            ["text"] = "cheese element",
            ["timestamp"] = 1,
            ["method"] = "warn",
            ["args"] = new JsonArray(Text("cheese"), CreateNode("element-1"), new JsonObject { ["type"] = "number", ["value"] = 7 }),
        });
    }

    private Task SendErrorAsync()
    {
        return RemoteEnd.SendEventAsync("log.entryAdded", new JsonObject
        {
            ["type"] = "javascript",
            ["level"] = "error",
            ["source"] = new JsonObject { ["realm"] = "realm-1", ["context"] = FakeRemoteEnd.Window },
            ["text"] = "Error: cheese",
            ["timestamp"] = 1,
            ["stackTrace"] = new JsonObject { ["callFrames"] = new JsonArray(new JsonObject { ["functionName"] = "explode", ["url"] = "http://page.test/", ["lineNumber"] = 2, ["columnNumber"] = 4 }) },
        });
    }

    private Task SendMessageAsync(string channel, JsonObject data)
    {
        return RemoteEnd.SendEventAsync("script.message", new JsonObject
        {
            ["channel"] = channel,
            ["data"] = data,
            ["source"] = new JsonObject { ["realm"] = "realm-1", ["context"] = FakeRemoteEnd.Window },
        });
    }
}
