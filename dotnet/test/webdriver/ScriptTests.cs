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

namespace OpenQA.Selenium.Tests;

[TestFixture]
[IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
[IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
[IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
public class ScriptTests : DriverTestFixture
{
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(30);

    private IScript script;

    [SetUp]
    public void FindScript()
    {
        RequireBiDi();
        script = ((IHasScript)Driver).Script;
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldRunAFunctionExpressionWithElementsAndPromises()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("oneline"));

        Assert.That(await script.ExecuteAsync("(a, b) => a + b", 20, 22), Is.EqualTo(42L));
        Assert.That(await script.ExecuteAsync("(element) => element.id", element), Is.EqualTo("oneline"));
        Assert.That(await script.ExecuteAsync("() => document.getElementById('oneline')"), Is.EqualTo(element));
        Assert.That(await script.ExecuteAsync("async () => 'resolved' // comment"), Is.EqualTo("resolved"));
        Assert.That(await script.ExecuteAsync("return document.title", new ScriptOptions { Body = true }, []), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportWhatAScriptThrows()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(async () => await script.ExecuteAsync("() => { throw new Error('rancid cheese') }"), Throws.InstanceOf<JavaScriptException>().With.Message.Contains("rancid cheese"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportWhatAScriptThrowsInAPageThatKeepsAPinnedScript()
    {
        // Firefox loses the stack of such an exception, but it is still a JavaScript error.
        await script.PinAsync("() => { window.pinned = true }");
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(async () => await script.ExecuteAsync("() => { throw new Error('rancid cheese') }"), Throws.InstanceOf<JavaScriptException>().With.Message.Contains("rancid cheese"));
        Assert.That(async () => await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("throw new Error('moldy cheese')"), Throws.InstanceOf<JavaScriptException>().With.Message.Contains("moldy cheese"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldKeepTheGlobalsOfASandboxApartFromThePage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await script.ExecuteAsync("() => { window.cheese = 'page' }");

        await script.ExecuteAsync("() => { window.cheese = 'sandbox' }", new ScriptOptions { Sandbox = "tests" }, []);

        Assert.That(await script.ExecuteAsync("() => window.cheese"), Is.EqualTo("page"));
        Assert.That(await script.ExecuteAsync("() => window.cheese", new ScriptOptions { Sandbox = "tests" }, []), Is.EqualTo("sandbox"));
        Assert.That(await script.ExecuteAsync("() => document.title", new ScriptOptions { Sandbox = "tests" }, []), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldRunInAnotherWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string first = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        Assert.That(await script.ExecuteAsync("() => document.title", new ScriptOptions { WindowHandle = first }, []), Is.EqualTo("Hello WebDriver"));
        Assert.That(await script.ExecuteAsync("() => document.title"), Is.EqualTo("We Leave From Here"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldRunAPinnedFunctionWithArgumentsInPagesThatLoadLater()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        PinnedScript pinned = await script.PinAsync("(cheese) => cheese + ' in ' + document.title // comment");

        Assert.That(async () => await script.ExecuteAsync(pinned, "brie"), Throws.InstanceOf<JavaScriptException>(), "The page already loaded must not keep it");

        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(await Driver.FindElementAsync(By.Id("iframe1")));
        Assert.That(await script.ExecuteAsync(pinned, "brie"), Does.StartWith("brie in "));
        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(pinned, "gouda"), Does.StartWith("gouda in "));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldCallAPinnedScriptWithoutParametersOnEachLoad()
    {
        PinnedScript counting = await script.PinAsync("() => { window.loads = (window.loads || 0) + 1; return window.loads }");
        PinnedScript waiting = await script.PinAsync("() => { window.waited = true }", new PinOptions { RunOnLoad = false });

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await script.ExecuteAsync("() => [window.loads, window.waited === true]"), Is.EqualTo(new object[] { 1L, false }));
        Assert.That(await script.ExecuteAsync(counting), Is.EqualTo(2L));
        await script.ExecuteAsync(waiting);
        Assert.That(await script.ExecuteAsync("() => window.waited"), Is.True);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldStopKeepingAnUnpinnedScript()
    {
        PinnedScript pinned = await script.PinAsync("() => 'kept'", new PinOptions { RunOnLoad = false, Sandbox = "tests" });
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await script.ExecuteAsync(pinned), Is.EqualTo("kept"));

        await script.UnpinAsync(pinned);
        await Driver.Navigate().RefreshAsync();

        Assert.That(async () => await script.ExecuteAsync(pinned), Throws.InstanceOf<JavaScriptException>());
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldRefuseToPinWhatDoesNotCompile()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(async () => await script.PinAsync("() => { return (; }"), Throws.InstanceOf<JavaScriptException>());
        Assert.That(async () => await script.PinAsync("return document.title"), Throws.InstanceOf<WebDriverException>().Or.InstanceOf<ArgumentException>());
        Assert.That(async () => await Driver.Navigate().RefreshAsync(), Throws.Nothing);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportConsoleMessages()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<ConsoleMessage> messages = new();
        await using ScriptHandler handler = await script.AddConsoleMessageHandlerAsync(messages.Add);

        await script.ExecuteAsync("() => { console.log('cheese', 1.5, true, document.body); console.warn('moldy') }");

        ConsoleMessage warning = await messages.WaitForAsync(m => m.Type == "warn", EventTimeout);
        Assert.That(warning.Level, Is.EqualTo(ConsoleMessageLevel.Warning));
        Assert.That(warning.Text, Is.EqualTo("moldy"));
        Assert.That(warning.WindowHandle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));
        ConsoleMessage log = messages.TakeAll().Single();
        Assert.That(log.Level, Is.EqualTo(ConsoleMessageLevel.Info));
        Assert.That(log.Arguments, Has.Count.EqualTo(4));
        Assert.That(log.Arguments[0], Is.EqualTo("cheese"));
        Assert.That(log.Arguments[1], Is.EqualTo(1.5));
        Assert.That(log.Arguments[2], Is.True);
        Assert.That(log.Arguments[3], Is.EqualTo(await Driver.FindElementAsync(By.TagName("body"))));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportExceptionsThatThePageDoesNotCatch()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<JavaScriptError> errors = new();
        await using EventRecorder<ConsoleMessage> messages = new();
        await script.AddJavaScriptErrorHandlerAsync(errors.Add);
        await script.AddConsoleMessageHandlerAsync(messages.Add);

        await script.ExecuteAsync("() => { setTimeout(function explode() { throw new Error('rancid cheese') }, 0) }");

        JavaScriptError error = await errors.WaitForAsync(e => e.Message.Contains("rancid cheese"), EventTimeout);
        Assert.That(error.StackTrace, Does.Contain("explode"));
        Assert.That(error.WindowHandle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));
        Assert.That(messages.TakeAll(), Is.Empty, "An uncaught exception is not a console message");
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportChangesToTheDocumentNowAndInPagesThatLoadLater()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<DomMutation> mutations = new();
        ScriptHandler handler = await script.AddDomMutationHandlerAsync(mutations.Add);

        await ChangeAttributeAsync("in the open page");
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await ChangeAttributeAsync("in a new page");

        // A page being parsed reports the elements it adds, so the change is made where parsing added only text.
        IWebElement container = await Driver.FindElementAsync(By.Id("oneline"));
        await script.ExecuteAsync("(container) => { const span = document.createElement('span'); span.id = 'added'; container.appendChild(span) }", container);
        DomMutation added = await mutations.WaitForAsync(m => m.Kind == DomMutationKind.ChildList && m.Target.Equals(container), EventTimeout);
        Assert.That(added.AddedElements, Has.Count.EqualTo(1));
        Assert.That(await added.AddedElements[0].GetDomAttributeAsync("id"), Is.EqualTo("added"));
        Assert.That(added.RemovedElements, Is.Empty);

        await script.ExecuteAsync("() => { document.getElementById('oneline').firstChild.data = 'changed' }");
        DomMutation text = await mutations.WaitForAsync(m => m.Kind == DomMutationKind.CharacterData && m.NewData == "changed", EventTimeout);
        Assert.That(text.OldData, Is.EqualTo("A single line of text"));
        Assert.That(text.NewData, Is.EqualTo("changed"));
        Assert.That(text.Target, Is.EqualTo(await Driver.FindElementAsync(By.Id("oneline"))));

        await script.RemoveDomMutationHandlerAsync(handler);
        mutations.TakeAll();
        await script.ExecuteAsync("() => { document.getElementById('oneline').setAttribute('title', 'afterwards') }");
        await script.ExecuteAsync("() => { window.alsoAfterwards = true }");
        Assert.That(mutations.TakeAll(), Is.Empty);

        async Task ChangeAttributeAsync(string value)
        {
            IWebElement element = await Driver.FindElementAsync(By.Id("oneline"));
            await script.ExecuteAsync("(element, value) => element.setAttribute('title', value)", element, value);

            DomMutation change = await mutations.WaitForAsync(m => m.Kind == DomMutationKind.Attribute && m.NewValue == value, EventTimeout);
            Assert.That(change.AttributeName, Is.EqualTo("title"));
            Assert.That(change.OldValue, Is.Null);
            Assert.That(change.Target, Is.EqualTo(element));
            Assert.That(change.AddedElements, Is.Null);
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportOnlyTheKindsOfChangeNamed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<DomMutation> mutations = new();
        await script.AddDomMutationHandlerAsync(mutations.Add, new DomMutationHandlerOptions { Types = DomMutationTypes.ChildList });

        await script.ExecuteAsync("() => { document.body.setAttribute('title', 'ignored'); document.body.appendChild(document.createElement('p')) }");

        await mutations.WaitForAsync(m => m.Kind == DomMutationKind.ChildList, EventTimeout);
        Assert.That(mutations.TakeAll(), Is.Empty);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportTheEventsAScriptDefinesInEveryWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<ScriptEvent> events = new();
        await script.AddEventHandlerAsync("(emit) => { window.sendCheese = (cheese) => emit([cheese, document.body]) }", events.Add, new ScriptEventHandlerOptions { Sandbox = "tests" });

        await script.ExecuteAsync("() => window.sendCheese('brie')", new ScriptOptions { Sandbox = "tests" }, []);
        ScriptEvent first = await events.WaitForAsync(_ => true, EventTimeout);
        IReadOnlyList<object> values = (IReadOnlyList<object>)first.Value;
        Assert.That(values[0], Is.EqualTo("brie"));
        Assert.That(values[1], Is.EqualTo(await Driver.FindElementAsync(By.TagName("body"))));
        Assert.That(first.WindowHandle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));

        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await script.ExecuteAsync("() => window.sendCheese('gouda')", new ScriptOptions { Sandbox = "tests" }, []);
        ScriptEvent second = await events.WaitForAsync(_ => true, EventTimeout);
        Assert.That(((IReadOnlyList<object>)second.Value)[0], Is.EqualTo("gouda"));
        Assert.That(second.WindowHandle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldLetAHandlerUseTheDriver()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        TaskCompletionSource<string> title = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await script.AddEventHandlerAsync("(emit) => { window.ping = () => emit('ping') }", async _ => title.TrySetResult(await Driver.GetTitleAsync()));

        await script.ExecuteAsync("() => window.ping()");

        Assert.That(await title.Task.WaitAsync(EventTimeout), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldReportOnlyTheWindowAHandlerIsFor()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string first = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await using EventRecorder<ConsoleMessage> messages = new();
        await script.AddConsoleMessageHandlerAsync(messages.Add, new ScriptHandlerOptions { WindowHandle = first });

        await script.ExecuteAsync("() => console.log('elsewhere')");
        await script.ExecuteAsync("() => console.log('here')", new ScriptOptions { WindowHandle = first }, []);

        ConsoleMessage message = await messages.WaitForAsync(_ => true, EventTimeout);
        Assert.That(message.Text, Is.EqualTo("here"));
        Assert.That(messages.TakeAll(), Is.Empty);
    }
}
