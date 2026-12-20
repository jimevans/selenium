// <copyright file="JavaScriptEngineTests.cs" company="Selenium Committers">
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
public class JavaScriptEngineTests : BiDiTestFixture
{
    private int scriptCount;
    private RemoteWebDriver driver;
    private JavaScriptEngine engine;

    [SetUp]
    public async Task CreateEngineAsync()
    {
        scriptCount = 0;
        RemoteEnd.Answer("script.addPreloadScript", _ => Task.FromResult<JsonNode>(new JsonObject { ["script"] = "script-" + Interlocked.Increment(ref scriptCount) }));
        driver = await CreateDriverAsync();
        engine = new JavaScriptEngine(driver);
    }

    [TearDown]
    public async Task DisposeEngineAsync()
    {
        await engine.DisposeAsync();
    }

    [Test]
    public async Task ShouldRunInitializationScriptsAfterBindingsAddedLater()
    {
        await engine.AddInitializationScriptAsync("first", "one()");
        await engine.AddInitializationScriptAsync("second", "two()");

        await engine.AddScriptCallbackBindingAsync("binding");

        // The session itself adds script 1, then come the two scripts, the binding, and the two scripts again.
        Assert.That(GetScripts("script.addPreloadScript", "functionDeclaration").Skip(3).Select(FindName), Is.EqualTo(new[] { "binding", "one", "two" }));
        Assert.That(GetScripts("script.removePreloadScript", "script"), Is.EqualTo(new[] { "script-2", "script-3" }));
        await engine.RemoveInitializationScriptAsync("first");
        Assert.That(GetScripts("script.removePreloadScript", "script").Last(), Is.EqualTo("script-5"));
    }

    [Test]
    public async Task ShouldNotWaitForAPageWithAnOpenPrompt()
    {
        TaskCompletionSource<JsonNode> blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        RemoteEnd.Answer("script.callFunction", async _ =>
        {
            await RemoteEnd.SendEventAsync("browsingContext.userPromptOpened", new JsonObject { ["context"] = FakeRemoteEnd.Window, ["handler"] = "ignore", ["message"] = "cheese", ["type"] = "alert" });
            return await blocked.Task;
        });

        PinnedScript script = await engine.PinScriptAsync("return 1;").WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(script.Source, Is.EqualTo("return 1;"));
        blocked.SetResult(FakeRemoteEnd.CreateScriptResult("null"));
    }

    [Test]
    public async Task ShouldNotKeepAPinnedScriptThatFails()
    {
        RemoteEnd.Answer("script.callFunction", new JsonObject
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
        });

        Assert.That(async () => await engine.PinScriptAsync("not valid"), Throws.InstanceOf<JavaScriptException>().With.Message.Contains("SyntaxError: cheese"));
        Assert.That(GetScripts("script.removePreloadScript", "script"), Is.EqualTo(new[] { "script-2" }));
    }

    [Test]
    public async Task ShouldGoOnAfterAHandlerThrows()
    {
        SemaphoreSlim reported = new(0);
        engine.JavaScriptExceptionThrown += (_, e) =>
        {
            reported.Release();
            throw new InvalidOperationException("handler error");
        };
        await engine.StartEventMonitoringAsync();

        await SendErrorAsync();
        await SendErrorAsync();

        Assert.That(await reported.WaitAsync(TimeSpan.FromSeconds(30)), Is.True);
        Assert.That(await reported.WaitAsync(TimeSpan.FromSeconds(30)), Is.True);
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldReportNothingOnceStopped()
    {
        int count = 0;
        engine.JavaScriptExceptionThrown += (_, _) => count++;
        await engine.StartEventMonitoringAsync();
        await engine.StopEventMonitoringAsync();

        await SendErrorAsync();

        // The answer to a command comes after any event sent before it.
        await driver.GetTitleAsync();
        await engine.StopEventMonitoringAsync();
        Assert.That(count, Is.Zero);
    }

    [Test]
    public async Task ShouldNotAddTheSameBindingTwice()
    {
        await engine.AddScriptCallbackBindingAsync("binding");

        Assert.That(async () => await engine.AddScriptCallbackBindingAsync("binding"), Throws.ArgumentException);
        Assert.That(engine.ScriptCallbackBindings, Is.EqualTo(new[] { "binding" }));
    }

    [Test]
    public async Task ShouldBeDisposableAfterTheSessionHasEnded()
    {
        await engine.AddInitializationScriptAsync("first", "one()");
        await driver.QuitAsync();

        Assert.That(() => engine.Dispose(), Throws.Nothing);
        Assert.That(async () => await engine.DisposeAsync(), Throws.Nothing);
        Assert.That(GetScripts("script.removePreloadScript", "script"), Is.Empty);
    }

    [Test]
    public async Task ShouldNeedBiDi()
    {
        using JavaScriptEngine classicEngine = new(await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false }));

        Assert.That(async () => await classicEngine.StartEventMonitoringAsync(), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi"));
        Assert.That(() => classicEngine.Dispose(), Throws.Nothing);
    }

    private static string FindName(string declaration)
    {
        return new[] { "binding", "one", "two" }.First(declaration.Contains);
    }

    private IEnumerable<string> GetScripts(string method, string parameter)
    {
        return RemoteEnd.BiDiCalls.Where(call => call.Method == method).Select(call => (string)call.Parameters[parameter]);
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
        });
    }
}
