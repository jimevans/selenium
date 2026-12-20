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

using System.Collections.Concurrent;

namespace OpenQA.Selenium.Tests;

[TestFixture]
[NeedsFreshDriver(IsCreatedAfterTest = true)]
[IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
[IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
[IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
public class JavaScriptEngineTests : DriverTestFixture
{
    private IJavaScriptEngine engine;

    [SetUp]
    public void CreateEngine()
    {
        RequireBiDi();
        engine = new JavaScriptEngine(Driver);
    }

    [TearDown]
    public async Task DisposeEngineAsync()
    {
        if (engine is not null)
        {
            await engine.DisposeAsync();
            engine = null;
        }
    }

    [Test]
    public async Task ShouldReportConsoleMessages()
    {
        ConcurrentQueue<string> messages = new();
        engine.JavaScriptConsoleApiCalled += (_, e) => messages.Enqueue($"{e.MessageType}: {e.MessageContent ?? "null"}");
        await engine.StartEventMonitoringAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        await ExecuteAsync("console.log('cheese', 1.5, true, {}); console.warn('moldy'); console.group('end');");

        await WaitForAsync(() => Task.FromResult(messages.Contains("startGroup: end")), "The messages were not reported");
        Assert.That(messages, Is.EqualTo(new[] { "log: cheese", "log: 1.5", "log: True", "log: null", "warning: moldy", "startGroup: end" }));
    }

    [Test]
    public async Task ShouldReportExceptionsThatThePageDoesNotCatch()
    {
        ConcurrentQueue<string> errors = new();
        engine.JavaScriptExceptionThrown += (_, e) => errors.Enqueue(e.Message);
        await engine.StartEventMonitoringAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        await ExecuteAsync("setTimeout(() => { throw new Error('rancid cheese') }, 0);");

        await WaitForAsync(() => Task.FromResult(errors.Any(error => error.Contains("rancid cheese"))), "The exception was not reported");
    }

    [Test]
    public async Task ShouldReportChangesOfAttributes()
    {
        ConcurrentQueue<DomMutationData> changes = new();
        engine.DomMutated += (_, e) => changes.Enqueue(e.AttributeData);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await engine.StartEventMonitoringAsync();
        await engine.EnableDomMutationMonitoringAsync();

        await ChangeAttributeAsync("in the open page");

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await ChangeAttributeAsync("in a new page");

        await engine.DisableDomMutationMonitoringAsync();
        await ExecuteAsync("document.getElementById('oneline').setAttribute('title', 'afterwards');");
        await engine.StopEventMonitoringAsync();
        Assert.That(changes, Is.Empty);

        async Task ChangeAttributeAsync(string value)
        {
            IWebElement element = await Driver.FindElementAsync(By.Id("oneline"));
            await ExecuteAsync("arguments[0].setAttribute('title', arguments[1]);", element, value);

            DomMutationData change = null;
            await WaitForAsync(() => Task.FromResult(changes.TryDequeue(out change)), "The change was not reported");
            Assert.That(change.AttributeName, Is.EqualTo("title"));
            Assert.That(change.AttributeValue, Is.EqualTo(value));
            Assert.That(change.AttributeOriginalValue, Is.Null);
            Assert.That(change.Element, Is.EqualTo(element));
            Assert.That(await change.Element.GetTextAsync(), Is.EqualTo("A single line of text"));
        }
    }

    [Test]
    public async Task ShouldLetAHandlerUseTheDriver()
    {
        TaskCompletionSource<string> title = new(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.JavaScriptCallbackExecuted += async (_, _) => title.TrySetResult(await Driver.GetTitleAsync());
        await engine.AddScriptCallbackBindingAsync("sendCheese");
        await engine.StartEventMonitoringAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        await ExecuteAsync("sendCheese('brie');");

        Assert.That(await title.Task.WaitAsync(TimeSpan.FromSeconds(30)), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldReportTheCallbacksOfEveryWindow()
    {
        ConcurrentQueue<string> payloads = new();
        engine.JavaScriptCallbackExecuted += (_, e) => payloads.Enqueue($"{e.BindingName}: {e.ScriptPayload}");
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await engine.AddScriptCallbackBindingAsync("sendCheese");
        await engine.StartEventMonitoringAsync();

        await ExecuteAsync("sendCheese('brie');");
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await ExecuteAsync("sendCheese('gouda');");

        await WaitForAsync(() => Task.FromResult(payloads.Count == 2), "The callbacks were not reported");
        Assert.That(payloads, Is.EqualTo(new[] { "sendCheese: brie", "sendCheese: gouda" }));
    }

    [Test]
    public async Task ShouldRunInitializationScriptsAtTheTopLevelOfThePage()
    {
        await engine.AddInitializationScriptAsync("cheeses", "var cheese = 'brie'; function getCheese() { return cheese; } // comment");

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await ExecuteAsync("return window.cheese + ' ' + window.getCheese();"), Is.EqualTo("brie brie"));
    }

    [Test]
    public async Task ShouldRunAPinnedScriptWithArgumentsInNewPagesAndFrames()
    {
        PinnedScript script = await engine.PinScriptAsync("return arguments[0] + ' in ' + document.title; // comment");

        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(await Driver.FindElementAsync(By.Id("iframe1")));

        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script, "brie"), Does.StartWith("brie in "));
    }

    [Test]
    public async Task ShouldReportAPinnedScriptThatIsNotValid()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(async () => await engine.PinScriptAsync("return (;"), Throws.InstanceOf<WebDriverException>());
        Assert.That(async () => await Driver.Navigate().RefreshAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldRemoveEverythingWhenDisposed()
    {
        await engine.AddInitializationScriptAsync("cheeses", "var cheese = 'brie';");
        await engine.AddScriptCallbackBindingAsync("sendCheese");
        await engine.DisposeAsync();

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await ExecuteAsync("return typeof cheese + ' ' + typeof sendCheese;"), Is.EqualTo("undefined undefined"));
    }

    private Task<object> ExecuteAsync(string script, params object[] arguments)
    {
        return ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script, arguments);
    }
}
