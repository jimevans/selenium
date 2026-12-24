// <copyright file="NetworkInterceptionTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.BiDi;
using WebDriverBiDi;
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.Tests;

[TestFixture]
[IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
[IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
public class NetworkInterceptionTests : DriverTestFixture
{
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(30);

    private INetwork network;

    [SetUp]
    public void FindNetwork()
    {
        network = ((IHasNetwork)Driver).Network;
        RequireBiDi();
    }

    [TearDown]
    public async Task RemoveHandlersAsync()
    {
        await network.ClearRequestSentHandlersAsync();
        await network.ClearResponseReceivedHandlersAsync();
        await network.ClearRequestHandlersAsync();
        await network.ClearResponseHandlersAsync();
        await network.ClearAuthenticationHandlersAsync();
    }

    [Test]
    public async Task CanAnswerARequest()
    {
        NetworkHandler handler = await network.AddRequestHandlerAsync(request => request.Respond(CreatePage("Creamy, delicious cheese!")));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await GetBodyTextAsync(), Is.EqualTo("Creamy, delicious cheese!"));

        await network.RemoveRequestHandlerAsync(handler);

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await (await Driver.FindElementAsync(By.CssSelector("h1"))).GetTextAsync(), Is.EqualTo("Heading"));
    }

    [Test]
    public async Task CanFailARequest()
    {
        await network.AddRequestHandlerAsync(request => request.Fail(), new RequestHandlerOptions { UrlPatterns = { Urls.SimpleTestPage } });

        Assert.That(async () => await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage), Throws.InstanceOf<WebDriverException>());
        Assert.That(async () => await Driver.Navigate().GoToUrlAsync(Urls.FormsPage), Throws.Nothing);
    }

    [Test]
    public async Task CanChangeTheHeadersOfARequest()
    {
        await network.AddRequestHandlerAsync(request => { request.Headers["X-Selenium-Test"] = "added"; });
        ConcurrentQueue<string> sent = new();
        await network.AddResponseHandlerAsync(response => sent.Enqueue(response.Request.Headers["X-Selenium-Test"]));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(sent, Does.Contain("added"));
    }

    [Test]
    public async Task CanReadAndReplaceTheBodyOfARequest()
    {
        ConcurrentQueue<string> bodies = new();
        RequestHandlerOptions options = new() { CollectBody = true, UrlPatterns = { new UrlPattern { PathName = "/common/post-target" } } };
        await network.AddRequestHandlerAsync(
            request =>
            {
                bodies.Enqueue(request.BodyText);
                request.Respond(CreatePage("posted"));
            },
            options);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        object result = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return fetch('/common/post-target', { method: 'POST', body: 'cheese' }).then(response => response.status);");

        Assert.That(result, Is.EqualTo(200));
        Assert.That(bodies, Is.EqualTo(new[] { "cheese" }));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox only allows a body when answering a request")]
    public async Task CanReplaceTheBodyOfAResponse()
    {
        await network.AddResponseHandlerAsync(response => { response.BodyText = "<html><body><p>I intercepted you</p></body></html>"; });

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await GetBodyTextAsync(), Is.EqualTo("I intercepted you"));
    }

    [Test]
    public async Task CanChangeTheStatusAndHeadersOfAResponse()
    {
        await network.AddResponseHandlerAsync(
            response =>
            {
                response.StatusCode = 418;
                response.Headers["X-Selenium-Test"] = "added";
            },
            new NetworkHandlerOptions { UrlPatterns = { Urls.SimpleTestPage } });
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        object result = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return fetch(arguments[0]).then(response => response.status + ' ' + response.headers.get('X-Selenium-Test'));", Urls.SimpleTestPage);

        Assert.That(result, Is.EqualTo("418 added"));
    }

    [Test]
    public async Task CanAuthenticate()
    {
        await network.AddAuthenticationAsync(new PasswordCredentials("test", "test"), new NetworkHandlerOptions { UrlPatterns = { Urls.AuthenticationPage } });

        await Driver.Navigate().GoToUrlAsync(Urls.AuthenticationPage);

        Assert.That(await (await Driver.FindElementAsync(By.CssSelector("h1"))).GetTextAsync(), Is.EqualTo("authorized"));
    }

    [Test]
    public async Task DoesNotPauseRequestsForAnAuthenticationHandler()
    {
        TaskCompletionSource<bool> paused = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // The handler is there only so that the session receives the event.
        await network.AddRequestSentHandlerAsync(_ => { });
        EventObserver<BeforeRequestSentEventArgs> observer = BiDiConnection.For(Driver).Network.OnBeforeRequestSent.AddObserver(e =>
        {
            if (e.Request.Url == Urls.SimpleTestPage)
            {
                paused.TrySetResult(e.IsBlocked);
            }
        });

        try
        {
            await network.AddAuthenticationAsync(new PasswordCredentials("test", "test"));

            // A request paused for no handler would never finish, so the navigation is awaited only after the check.
            Task navigation = Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

            Assert.That(await paused.Task.WaitAsync(EventTimeout), Is.False);
            await navigation;
        }
        finally
        {
            observer.Unobserve();
        }
    }

    [Test]
    public async Task HandlesEveryRequestPausedWhileAHandlerIsAdded()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        int paused = 0;
        int handled = 0;

        // The handler is there only so that the session receives the event before the request handler is added.
        await network.AddRequestSentHandlerAsync(_ => { });
        EventObserver<BeforeRequestSentEventArgs> observer = BiDiConnection.For(Driver).Network.OnBeforeRequestSent.AddObserver(e =>
        {
            if (e.IsBlocked && e.Request.Url == Urls.SimpleTestPage)
            {
                Interlocked.Increment(ref paused);
            }
        });

        IJavaScriptExecutor executor = (IJavaScriptExecutor)Driver;
        try
        {
            // Requests go out every millisecond, so that some reach the browser while it adds the intercept.
            await executor.ExecuteScriptAsync(
                "window.pending = 0;" +
                "window.timer = setInterval(() => {" +
                "  window.pending++;" +
                "  fetch(location.href, { cache: 'no-store' }).finally(() => window.pending--);" +
                "}, 1);");

            await network.AddRequestHandlerAsync(
                request =>
                {
                    if (request.Url == Urls.SimpleTestPage)
                    {
                        Interlocked.Increment(ref handled);
                    }
                });
            await executor.ExecuteScriptAsync("clearInterval(window.timer);");

            await WaitForAsync(async () => Convert.ToInt64(await executor.ExecuteScriptAsync("return window.pending;")) == 0, EventTimeout, "Requests were still pending");
        }
        finally
        {
            await executor.ExecuteScriptAsync("clearInterval(window.timer);");
            observer.Unobserve();
        }

        Assert.That(Volatile.Read(ref paused), Is.Positive);
        Assert.That(Volatile.Read(ref handled), Is.EqualTo(Volatile.Read(ref paused)));
    }

    [Test]
    public async Task CanRefuseToAuthenticate()
    {
        ConcurrentQueue<string> challenged = new();
        await network.AddAuthenticationHandlerAsync(challenge =>
        {
            challenged.Enqueue(challenge.Url);
            challenge.Cancel();
        });

        await Driver.Navigate().GoToUrlAsync(Urls.AuthenticationPage);

        Assert.That(challenged, Is.EqualTo(new[] { Urls.AuthenticationPage }));

        // Chrome shows an error page of its own, which has a heading too.
        Assert.That(await Driver.FindElementsAsync(By.XPath("//h1[text()='authorized']")), Is.Empty);
    }

    [Test]
    public async Task ReportsAnExceptionFromAHandler()
    {
        InvalidOperationException error = new("Rancid cheese");
        await network.AddRequestHandlerAsync((Action<InterceptedRequest>)(_ => throw error));

        Assert.That(
            async () => await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage),
            Throws.InstanceOf<WebDriverException>().With.InnerException.SameAs(error));
    }

    [Test]
    public async Task CanUseTheDriverInAHandler()
    {
        ConcurrentQueue<string> handles = new();
        await network.AddRequestHandlerAsync(async _ => handles.Enqueue(await Driver.GetCurrentWindowHandleAsync()));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(handles, Does.Contain(await Driver.GetCurrentWindowHandleAsync()));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CanLimitAHandlerToAWindow()
    {
        string window = await Driver.GetCurrentWindowHandleAsync();
        await network.AddRequestHandlerAsync(request => request.Respond(CreatePage("intercepted")), new RequestHandlerOptions { WindowHandle = window });

        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await GetBodyTextAsync(), Is.Not.EqualTo("intercepted"));

        await Driver.SwitchTo().WindowAsync(window);
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await GetBodyTextAsync(), Is.EqualTo("intercepted"));
    }

    [Test]
    public async Task CanMonitorTraffic()
    {
        using EventRecorder<NetworkRequestInfo> requests = new();
        using EventRecorder<ReceivedResponse> responses = new();
        await network.AddRequestSentHandlerAsync(requests.Add);
        await network.AddResponseReceivedHandlerAsync(responses.Add);

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        ReceivedResponse response = await responses.WaitForAsync(r => r.Url == Urls.SimpleTestPage, TimeSpan.FromSeconds(30));
        Assert.That(response.Response.StatusCode, Is.EqualTo(200));
        Assert.That(response.Request.WindowHandle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));
        await requests.WaitForAsync(r => r.Url == Urls.SimpleTestPage, TimeSpan.FromSeconds(30));
    }

    private static MockResponse CreatePage(string text)
    {
        return new MockResponse { Headers = { { "Content-Type", "text/html" } }, BodyText = $"<html><body>{text}</body></html>" };
    }

    private async Task<string> GetBodyTextAsync()
    {
        return await (await Driver.FindElementAsync(By.TagName("body"))).GetTextAsync();
    }
}
