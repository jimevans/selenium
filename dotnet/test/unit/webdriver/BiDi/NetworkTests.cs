// <copyright file="NetworkTests.cs" company="Selenium Committers">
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
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class NetworkTests : BiDiTestFixture
{
    private const string Url = "http://page.test/";
    private const string RequestId = "request-1";

    // Answers that end the wait for a paused request.
    private static readonly string[] answers =
        ["network.continueRequest", "network.continueResponse", "network.provideResponse", "network.failRequest", "network.continueWithAuth"];

    private RemoteWebDriver driver;
    private int interceptCount;
    private SemaphoreSlim answered;

    [SetUp]
    public async Task CreateSessionAsync()
    {
        interceptCount = 0;
        answered = new SemaphoreSlim(0);
        driver = await CreateDriverAsync();
        RemoteEnd.Answer("network.addIntercept", _ => Task.FromResult<JsonNode>(new JsonObject { ["intercept"] = "intercept-" + Interlocked.Increment(ref interceptCount) }));
        foreach (string answer in answers)
        {
            RemoteEnd.Answer(answer, _ =>
            {
                answered.Release();
                return Task.FromResult<JsonNode>(new JsonObject());
            });
        }
    }

    [TearDown]
    public void DisposeSemaphore()
    {
        answered.Dispose();
    }

    [Test]
    public async Task ShouldLetARequestGoOnUnchangedWhenNoHandlerActs()
    {
        await driver.Network.AddRequestHandlerAsync(_ => { });

        JsonObject answer = await SendRequestAsync("network.continueRequest", 1);

        Assert.That(answer.Select(property => property.Key), Is.EqualTo(new[] { "request" }));
    }

    [Test]
    public async Task ShouldSendTheChangesOfEveryHandler()
    {
        await driver.Network.AddRequestHandlerAsync(request => request.Headers.Add("X-Second", "2"));
        await driver.Network.AddRequestHandlerAsync(request =>
        {
            request.Headers.Add("X-First", "1");
            request.Url = Url + "other";
            request.Method = "PUT";
            request.BodyText = "body";
        });

        JsonObject answer = await SendRequestAsync("network.continueRequest", 1, 2);

        Assert.That(GetHeaders(answer), Is.EqualTo(new[] { "Accept=*/*", "X-First=1", "X-Second=2" }));
        Assert.That((string)answer["url"], Is.EqualTo(Url + "other"));
        Assert.That((string)answer["method"], Is.EqualTo("PUT"));
        Assert.That(GetBody(answer), Is.EqualTo("body"));
    }

    [Test]
    public async Task ShouldRunTheLastHandlerFirstAndStopWhenOneSettles()
    {
        List<string> order = [];
        await driver.Network.AddRequestHandlerAsync(_ => order.Add("first added"));
        await driver.Network.AddRequestHandlerAsync(request =>
        {
            order.Add("second added");
            request.Headers.Add("X-Test", "true");
            request.Submit();
        });
        await driver.Network.AddRequestHandlerAsync(_ => order.Add("third added"));

        JsonObject answer = await SendRequestAsync("network.continueRequest", 1, 2, 3);

        Assert.That(order, Is.EqualTo(new[] { "third added", "second added" }));
        Assert.That(GetHeaders(answer), Does.Contain("X-Test=true"));
    }

    [Test]
    public async Task ShouldOnlyRunHandlersThatTheBrowserMatched()
    {
        List<string> order = [];
        await driver.Network.AddRequestHandlerAsync(_ => order.Add("matched"));
        await driver.Network.AddRequestHandlerAsync(_ => order.Add("not matched"));

        await SendRequestAsync("network.continueRequest", 1);

        Assert.That(order, Is.EqualTo(new[] { "matched" }));
    }

    [Test]
    public async Task ShouldFailARequest()
    {
        await driver.Network.AddRequestHandlerAsync(request => request.Fail());

        await SendRequestAsync("network.failRequest", 1);
    }

    [Test]
    public async Task ShouldAnswerARequest()
    {
        await driver.Network.AddRequestHandlerAsync(request =>
            request.Respond(new MockResponse { StatusCode = 201, ReasonPhrase = "Made up", BodyText = "caf\u00e9", Headers = { { "Content-Type", "text/plain" }, { "content-length", "999" } } }));

        JsonObject answer = await SendRequestAsync("network.provideResponse", 1);

        Assert.That((int)answer["statusCode"], Is.EqualTo(201));
        Assert.That((string)answer["reasonPhrase"], Is.EqualTo("Made up"));
        Assert.That(GetBody(answer), Is.EqualTo("caf\u00e9"));
        Assert.That(GetHeaders(answer), Is.EqualTo(new[] { "Content-Type=text/plain", "Content-Length=5" }));
    }

    [Test]
    public async Task ShouldShowHandlersTheOriginalRequest()
    {
        bool? hasHeaderNow = null;
        bool? hadHeader = null;
        await driver.Network.AddRequestHandlerAsync(request =>
        {
            hasHeaderNow = request.Headers.Contains("x-test");
            hadHeader = request.Original.Headers.Contains("x-test");
        });
        await driver.Network.AddRequestHandlerAsync(request => request.Headers.Add("X-Test", "true"));

        await SendRequestAsync("network.continueRequest", 1, 2);

        Assert.That(hasHeaderNow, Is.True);
        Assert.That(hadHeader, Is.False);
    }

    [Test]
    public async Task ShouldFailTheRequestAndReportAnExceptionFromAHandler()
    {
        bool isNextHandlerRun = false;
        InvalidOperationException error = new("handler error");
        await driver.Network.AddRequestHandlerAsync(_ => { isNextHandlerRun = true; });
        await driver.Network.AddRequestHandlerAsync((Action<InterceptedRequest>)(_ => throw error));

        await SendRequestAsync("network.failRequest", 1, 2);

        Assert.That(isNextHandlerRun, Is.False);
        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<WebDriverException>().With.InnerException.SameAs(error));
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldReportAnExceptionFromTheCommandThatTheHandlerRanDuring()
    {
        InvalidOperationException error = new("handler error");
        await driver.Network.AddRequestHandlerAsync((Action<InterceptedRequest>)(_ => throw error));
        RemoteEnd.Answer("browsingContext.navigate", async _ =>
        {
            await SendRequestEventAsync(1);
            await WaitForAnswerAsync();
            throw new BiDiErrorException("unknown error", "net::ERR_FAILED");
        });

        Assert.That(async () => await driver.Navigate().GoToUrlAsync(Url), Throws.InstanceOf<WebDriverException>().With.InnerException.SameAs(error));
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldReportAnExceptionFromAHandlerAfterQuitting()
    {
        InvalidOperationException error = new("handler error");
        await driver.Network.AddRequestHandlerAsync((Action<InterceptedRequest>)(_ => throw error));
        await SendRequestAsync("network.failRequest", 1);

        Assert.That(async () => await driver.QuitAsync(), Throws.InstanceOf<WebDriverException>().With.InnerException.SameAs(error));
        Assert.That(RemoteEnd.HttpCalls.Last().Method, Is.EqualTo("DELETE"));
        Assert.That(async () => await driver.QuitAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldNotReportAnExceptionFromAHandlerWhenDisposed()
    {
        await driver.Network.AddRequestHandlerAsync((Action<InterceptedRequest>)(_ => throw new InvalidOperationException("handler error")));
        await SendRequestAsync("network.failRequest", 1);

        Assert.That(async () => await driver.DisposeAsync(), Throws.Nothing);
        Assert.That(RemoteEnd.HttpCalls.Last().Method, Is.EqualTo("DELETE"));
    }

    [Test]
    public async Task ShouldNotSettleTwice()
    {
        await driver.Network.AddRequestHandlerAsync(request =>
        {
            request.Submit();
            request.Fail();
        });

        await SendRequestAsync("network.failRequest", 1);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<WebDriverException>().With.InnerException.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public async Task ShouldNotSettleAfterTheHandlersHaveFinished()
    {
        InterceptedRequest kept = null;
        await driver.Network.AddRequestHandlerAsync(request => { kept = request; });

        await SendRequestAsync("network.continueRequest", 1);

        Assert.That(() => kept.Fail(), Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldWaitForAnAsynchronousHandler()
    {
        TaskCompletionSource<bool> finish = new();
        await driver.Network.AddRequestHandlerAsync(async request =>
        {
            await finish.Task;
            request.Headers.Add("X-Test", "true");
        });
        await SendRequestEventAsync(1);

        // Commands still work while a handler holds a request.
        await driver.GetWindowHandlesAsync();
        Assert.That(answered.CurrentCount, Is.Zero);

        finish.SetResult(true);
        await WaitForAnswerAsync();
        Assert.That(GetHeaders(GetOnlyAnswer("network.continueRequest")), Does.Contain("X-Test=true"));
    }

    [Test]
    public async Task ShouldRunCommandsFromAHandlerWhileAnotherCommandWaitsForIt()
    {
        string title = null;
        RemoteEnd.AnswerScripts("a title");
        await driver.Network.AddRequestHandlerAsync(async _ => { title = await driver.GetTitleAsync(); });
        RemoteEnd.Answer("browsingContext.navigate", async _ =>
        {
            // The page cannot load until its request has been let go.
            await SendRequestEventAsync(1);
            await WaitForAnswerAsync();
            return new JsonObject { ["navigation"] = "1", ["url"] = Url };
        });

        await driver.Navigate().GoToUrlAsync(Url);

        Assert.That(title, Is.EqualTo("a title"));
    }

    [Test]
    public async Task ShouldLetGoOfARequestThatArrivesBeforeItsHandlerIsKnown()
    {
        bool isRun = false;
        RemoteEnd.Answer("network.addIntercept", async _ =>
        {
            // The browser can pause a request as soon as the intercept exists, before it answers this command.
            await SendRequestEventAsync(1);
            return new JsonObject { ["intercept"] = "intercept-1" };
        });

        await driver.Network.AddRequestHandlerAsync(_ => { isRun = true; });

        await WaitForAnswerAsync();
        Assert.That(isRun, Is.True);
    }

    [Test]
    public async Task ShouldRemoveAHandlerThatIsDisposed()
    {
        NetworkHandler handler = await driver.Network.AddRequestHandlerAsync(_ => { });

        await handler.DisposeAsync();
        await handler.DisposeAsync();

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "network.removeIntercept").Select(call => (string)call.Parameters["intercept"]), Is.EqualTo(new[] { "intercept-1" }));
        Assert.That(async () => await driver.Network.RemoveRequestHandlerAsync(handler), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldDisposeAHandlerThatWasAlreadyRemoved()
    {
        NetworkHandler handler = await driver.Network.AddResponseHandlerAsync(_ => { });
        NetworkHandler monitor = await driver.Network.AddResponseReceivedHandlerAsync(_ => { });
        await driver.Network.RemoveResponseHandlerAsync(handler);
        await driver.Network.RemoveResponseReceivedHandlerAsync(monitor);

        Assert.That(async () => await handler.DisposeAsync(), Throws.Nothing);
        Assert.That(async () => await monitor.DisposeAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldStopReportingToADisposedMonitoringHandler()
    {
        using EventRecorder<NetworkRequestInfo> disposed = new();
        using EventRecorder<NetworkRequestInfo> kept = new();
        await using (await driver.Network.AddRequestSentHandlerAsync(disposed.Add))
        {
        }

        await driver.Network.AddRequestSentHandlerAsync(kept.Add);
        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url));

        await kept.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(disposed.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldLetGoOfARequestPausedForAHandlerThatHasBeenRemoved()
    {
        bool isRun = false;
        NetworkHandler handler = await driver.Network.AddRequestHandlerAsync(_ => { isRun = true; });

        await driver.Network.RemoveRequestHandlerAsync(handler);
        await SendRequestAsync("network.continueRequest", 1);

        Assert.That(isRun, Is.False);
        Assert.That((string)RemoteEnd.BiDiCalls.Single(call => call.Method == "network.removeIntercept").Parameters["intercept"], Is.EqualTo("intercept-1"));
        Assert.That(async () => await driver.Network.RemoveRequestHandlerAsync(handler), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldLeaveRequestsPausedByOthersAlone()
    {
        await driver.Network.AddRequestHandlerAsync(request => request.Fail());

        // This is how a request looks that was paused through the raw BiDi connection.
        await SendRequestEventAsync(99);
        await SendRequestAsync("network.failRequest", 1);

        Assert.That(RemoteEnd.BiDiCalls.Count(call => answers.Contains(call.Method)), Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldClearOnlyTheHandlersOfOneKind()
    {
        await driver.Network.AddRequestHandlerAsync(_ => { });
        await driver.Network.AddResponseHandlerAsync(_ => { });
        await driver.Network.AddRequestHandlerAsync(_ => { });

        await driver.Network.ClearRequestHandlersAsync();

        IEnumerable<string> removed = RemoteEnd.BiDiCalls.Where(call => call.Method == "network.removeIntercept").Select(call => (string)call.Parameters["intercept"]);
        Assert.That(removed, Is.EqualTo(new[] { "intercept-1", "intercept-3" }));
    }

    [Test]
    public async Task ShouldPassUrlPatternsToTheBrowser()
    {
        RequestHandlerOptions options = new() { UrlPatterns = { "https://*.example.com/", new Uri("http://page.test/a b"), new UrlPattern { HostName = "cdn.test" } } };

        await driver.Network.AddRequestHandlerAsync(_ => { }, options);

        JsonNode patterns = RemoteEnd.BiDiCalls.Single(call => call.Method == "network.addIntercept").Parameters["urlPatterns"];
        JsonNode expected = JsonNode.Parse("""[{"type":"string","pattern":"https://*.example.com/"},{"type":"string","pattern":"http://page.test/a%20b"},{"type":"pattern","hostname":"cdn.test"}]""");
        Assert.That(JsonNode.DeepEquals(patterns, expected), Is.True, patterns.ToJsonString());
    }

    [Test]
    public void ShouldRejectAPatternThatIsNotAnAddress()
    {
        Assert.That(() => new UrlPattern("*.example.com"), Throws.ArgumentException);
    }

    [Test]
    public void ShouldRejectPatternComponentsThatAreNotValid()
    {
        Assert.That(() => new UrlPattern { Protocol = "" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { Protocol = "http:" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { HostName = "" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { HostName = "page.test/path" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { HostName = "page.test:80" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { Port = "http" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { PathName = "/path?query" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { Search = "query#fragment" }, Throws.ArgumentException);
        Assert.That(() => new UrlPattern { Protocol = "https", HostName = "[::1]", Port = "80", PathName = "/a/b", Search = "?c=d" }, Throws.Nothing);
    }

    [Test]
    public void ShouldRejectANullPattern()
    {
        RequestHandlerOptions options = new() { UrlPatterns = { (UrlPattern)null } };

        Assert.That(async () => await driver.Network.AddRequestHandlerAsync(_ => { }, options), Throws.ArgumentException);
        Assert.That(RemoteEnd.BiDiCalls.Any(call => call.Method == "network.addIntercept"), Is.False);
    }

    [Test]
    public void ShouldRejectANegativeStatusCode()
    {
        Assert.That(() => new MockResponse { StatusCode = -1 }, Throws.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public async Task ShouldLimitAHandlerToAWindow()
    {
        await driver.Network.AddRequestHandlerAsync(_ => { }, new RequestHandlerOptions { WindowHandle = FakeRemoteEnd.Window });

        Assert.That((string)RemoteEnd.BiDiCalls.Single(call => call.Method == "network.addIntercept").Parameters["contexts"][0], Is.EqualTo(FakeRemoteEnd.Window));
    }

    [Test]
    public async Task ShouldLimitAHandlerToAUserContext()
    {
        await driver.Network.AddRequestHandlerAsync(request => request.Fail(), new RequestHandlerOptions { UserContext = "other" });

        await SendRequestAsync("network.continueRequest", 1);
    }

    [Test]
    public void ShouldRejectAWindowTogetherWithAUserContext()
    {
        RequestHandlerOptions options = new() { WindowHandle = FakeRemoteEnd.Window, UserContext = "default" };

        Assert.That(async () => await driver.Network.AddRequestHandlerAsync(_ => { }, options), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldGiveTheBodyOnlyToHandlersThatAskForIt()
    {
        string bodyWithCollection = null;
        string bodyWithout = "not run";
        RemoteEnd.Answer("network.addDataCollector", new JsonObject { ["collector"] = "collector-1" });
        RemoteEnd.Answer("network.getData", new JsonObject { ["bytes"] = new JsonObject { ["type"] = "string", ["value"] = "posted" } });
        await driver.Network.AddRequestHandlerAsync(request => { bodyWithout = request.BodyText; });
        await driver.Network.AddRequestHandlerAsync(request => { bodyWithCollection = request.BodyText; }, new RequestHandlerOptions { CollectBody = true });

        await SendRequestAsync("network.continueRequest", 1, 2);

        Assert.That(bodyWithCollection, Is.EqualTo("posted"));
        Assert.That(bodyWithout, Is.Null);
    }

    [Test]
    public async Task ShouldShowHandlersTheOriginalBody()
    {
        string body = null;
        byte[] originalBody = null;
        RemoteEnd.Answer("network.addDataCollector", new JsonObject { ["collector"] = "collector-1" });
        RemoteEnd.Answer("network.getData", new JsonObject { ["bytes"] = new JsonObject { ["type"] = "string", ["value"] = "posted" } });
        await driver.Network.AddRequestHandlerAsync(
            request =>
            {
                body = request.BodyText;
                originalBody = request.OriginalBody;
            },
            new RequestHandlerOptions { CollectBody = true });
        await driver.Network.AddRequestHandlerAsync(request => { request.BodyText = "replaced"; });

        await SendRequestAsync("network.continueRequest", 1, 2);

        Assert.That(body, Is.EqualTo("replaced"));
        Assert.That(Encoding.UTF8.GetString(originalBody), Is.EqualTo("posted"));
    }

    [Test]
    public async Task ShouldFailARequestThatTheBrowserWillNotContinue()
    {
        RemoteEnd.Answer("network.continueRequest", _ => throw new BiDiErrorException("invalid argument", "bad method"));
        await driver.Network.AddRequestHandlerAsync(request => { request.Method = "not valid"; });

        await SendRequestAsync("network.failRequest", 1);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<WebDriverException>().With.Message.Contains("bad method"));
    }

    [Test]
    public async Task ShouldIgnoreARequestThatEndsBeforeItsHandlers()
    {
        RemoteEnd.Answer("network.continueRequest", _ =>
        {
            answered.Release();
            throw new BiDiErrorException("no such request", "gone");
        });
        await driver.Network.AddRequestHandlerAsync(_ => { });

        await SendRequestAsync("network.continueRequest", 1);

        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldChangeAResponse()
    {
        await driver.Network.AddResponseHandlerAsync(response =>
        {
            response.StatusCode = 404;
            response.Headers["x-server"] = null;
        });

        JsonObject answer = await SendResponseAsync("network.continueResponse", 1);

        Assert.That((int)answer["statusCode"], Is.EqualTo(404));
        Assert.That(GetHeaders(answer), Is.EqualTo(new[] { "Content-Encoding=gzip", "Content-Length=1000" }));
    }

    [Test]
    public async Task ShouldReplaceTheBodyOfAResponse()
    {
        await driver.Network.AddResponseHandlerAsync(response => { response.BodyText = "new"; });

        JsonObject answer = await SendResponseAsync("network.provideResponse", 1);

        Assert.That((int)answer["statusCode"], Is.EqualTo(200));
        Assert.That(GetBody(answer), Is.EqualTo("new"));
        Assert.That(GetHeaders(answer), Is.EqualTo(new[] { "X-Server=test", "Content-Length=3" }));
    }

    [Test]
    public async Task ShouldFailAResponse()
    {
        await driver.Network.AddResponseHandlerAsync(response => response.Fail());

        await SendResponseAsync("network.failRequest", 1);
    }

    [Test]
    public async Task ShouldGiveCredentialsUntilTheyHaveBeenRefused()
    {
        await driver.Network.AddAuthenticationAsync("user", "password");

        JsonObject answer = await SendChallengeAsync(1);
        Assert.That((string)answer["action"], Is.EqualTo("provideCredentials"));
        Assert.That((string)answer["credentials"]["username"], Is.EqualTo("user"));
        Assert.That((string)answer["credentials"]["password"], Is.EqualTo("password"));

        await SendChallengeAsync(1);
        Assert.That((string)(await SendChallengeAsync(1))["action"], Is.EqualTo("cancel"));
    }

    [Test]
    public async Task ShouldGiveCredentialsFromAnObject()
    {
        await driver.Network.AddAuthenticationHandlerAsync(challenge => challenge.Authenticate(new PasswordCredentials("user", "password")));
        Assert.That((string)(await SendChallengeAsync(1))["credentials"]["username"], Is.EqualTo("user"));
        await driver.Network.ClearAuthenticationHandlersAsync();

        await driver.Network.AddAuthenticationAsync(new PasswordCredentials("other", "password"));
        Assert.That((string)(await SendChallengeAsync(2))["credentials"]["username"], Is.EqualTo("other"));
    }

    [Test]
    public void ShouldRejectCredentialsItCannotUse()
    {
        Assert.That(async () => await driver.Network.AddAuthenticationAsync(new OtherCredentials()), Throws.ArgumentException);
        Assert.That(async () => await driver.Network.AddAuthenticationAsync(new PasswordCredentials()), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldLeaveAChallengeToTheBrowserWhenNoHandlerActs()
    {
        await driver.Network.AddAuthenticationHandlerAsync(_ => { });

        Assert.That((string)(await SendChallengeAsync(1))["action"], Is.EqualTo("default"));
    }

    [Test]
    public async Task ShouldCancelAChallengeWhenAHandlerThrows()
    {
        await driver.Network.AddAuthenticationHandlerAsync((Action<AuthenticationChallenge>)(_ => throw new InvalidOperationException("handler error")));

        Assert.That((string)(await SendChallengeAsync(1))["action"], Is.EqualTo("cancel"));
        Assert.That(async () => await driver.GetTitleAsync(), Throws.InstanceOf<WebDriverException>().With.Message.Contains("handler error"));
    }

    [Test]
    public async Task ShouldReportTrafficInOrderWithoutPausingIt()
    {
        using EventRecorder<NetworkRequestInfo> requests = new();
        await driver.Network.AddRequestSentHandlerAsync(requests.Add);

        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url + "1"));
        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url + "2"));

        // The first request was reported before the second, so it is still there once the second has been taken.
        await requests.WaitForAsync(request => request.Url == Url + "2", TimeSpan.FromSeconds(30));
        Assert.That(requests.TakeAll().Select(request => request.Url), Is.EqualTo(new[] { Url + "1" }));
        Assert.That(RemoteEnd.BiDiCalls.Select(call => call.Method), Has.None.EqualTo("network.addIntercept"));
        Assert.That(RemoteEnd.BiDiCalls.Select(call => call.Method), Has.Some.EqualTo("session.subscribe"));
    }

    [Test]
    public async Task ShouldReportAResponseWithItsRequest()
    {
        using EventRecorder<ReceivedResponse> responses = new();
        await driver.Network.AddResponseReceivedHandlerAsync(responses.Add);

        JsonObject networkEvent = CreateEvent(Url);
        networkEvent["response"] = CreateResponse(404);
        await RemoteEnd.SendEventAsync("network.responseCompleted", networkEvent);

        ReceivedResponse response = await responses.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(response.Url, Is.EqualTo(Url));
        Assert.That(response.Response.StatusCode, Is.EqualTo(404));
        Assert.That(response.Request.Method, Is.EqualTo("GET"));
        Assert.That(response.Request.WindowHandle, Is.EqualTo(FakeRemoteEnd.Window));
    }

    [Test]
    public async Task ShouldLogAFailedMonitoringHandlerRatherThanThrowIt()
    {
        using EventRecorder<NetworkRequestInfo> requests = new();
        await driver.Network.AddRequestSentHandlerAsync((Action<NetworkRequestInfo>)(_ => throw new InvalidOperationException("handler error")));
        await driver.Network.AddRequestSentHandlerAsync(requests.Add);

        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url + "1"));
        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url + "2"));

        await requests.WaitForAsync(request => request.Url == Url + "2", TimeSpan.FromSeconds(30));
        Assert.That(requests.TakeAll().Select(request => request.Url), Is.EqualTo(new[] { Url + "1" }));
        Assert.That(async () => await driver.GetTitleAsync(), Throws.Nothing);
    }

    [Test]
    public async Task ShouldOnlyReportTheWindowAMonitoringHandlerIsFor()
    {
        await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "window-2", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = null, ["children"] = null, ["parent"] = null });

        // Events are handled in order, so the new window is known once a later command has been answered.
        await driver.GetTitleAsync();
        using EventRecorder<NetworkRequestInfo> requests = new();
        await driver.Network.AddRequestSentHandlerAsync(requests.Add, new NetworkMonitorOptions { WindowHandle = "window-2" });

        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url + "other"));
        JsonObject inWindow = CreateEvent(Url + "mine");
        inWindow["context"] = "window-2";
        await RemoteEnd.SendEventAsync("network.beforeRequestSent", inWindow);

        await requests.WaitForAsync(request => request.Url == Url + "mine", TimeSpan.FromSeconds(30));
        Assert.That(requests.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldStopReportingToARemovedMonitoringHandler()
    {
        using EventRecorder<NetworkRequestInfo> removed = new();
        using EventRecorder<NetworkRequestInfo> kept = new();
        NetworkHandler handler = await driver.Network.AddRequestSentHandlerAsync(removed.Add);
        await driver.Network.AddRequestSentHandlerAsync(kept.Add);

        await driver.Network.RemoveRequestSentHandlerAsync(handler);
        await RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url));

        await kept.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));
        Assert.That(removed.TakeAll(), Is.Empty);
        Assert.That(async () => await driver.Network.RemoveRequestSentHandlerAsync(handler), Throws.ArgumentException);
        Assert.That(async () => await driver.Network.RemoveResponseReceivedHandlerAsync(handler), Throws.ArgumentException);
    }

    [Test]
    public void ShouldRejectAMonitoringHandlerForAWindowThatDoesNotExistOrTwoScopes()
    {
        Assert.That(
            async () => await driver.Network.AddRequestSentHandlerAsync(_ => { }, new NetworkMonitorOptions { WindowHandle = "no-such-window" }),
            Throws.TypeOf<NoSuchWindowException>());
        Assert.That(
            async () => await driver.Network.AddResponseReceivedHandlerAsync(_ => { }, new NetworkMonitorOptions { WindowHandle = FakeRemoteEnd.Window, UserContext = "default" }),
            Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldNeedBiDi()
    {
        RemoteWebDriver classicDriver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(async () => await classicDriver.Network.AddRequestHandlerAsync(_ => { }), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi"));
        Assert.That(async () => await classicDriver.Network.ClearRequestHandlersAsync(), Throws.Nothing);
    }

    private static JsonObject CreateEvent(string url, params int[] intercepts)
    {
        JsonObject networkEvent = new()
        {
            ["context"] = FakeRemoteEnd.Window,
            ["userContext"] = "default",
            ["navigation"] = null,
            ["isBlocked"] = intercepts.Length > 0,
            ["redirectCount"] = 0,
            ["timestamp"] = 1,
            ["request"] = new JsonObject
            {
                ["request"] = RequestId,
                ["url"] = url,
                ["method"] = "GET",
                ["headers"] = CreateHeaders("Accept", "*/*"),
                ["cookies"] = new JsonArray(),
                ["headersSize"] = 10,
                ["bodySize"] = 6,
                ["destination"] = "document",
                ["initiatorType"] = null,
                ["timings"] = CreateTimings(),
            },
        };
        if (intercepts.Length > 0)
        {
            networkEvent["intercepts"] = new JsonArray(intercepts.Select(i => (JsonNode)$"intercept-{i}").ToArray());
        }

        return networkEvent;
    }

    private static JsonObject CreateTimings()
    {
        string[] names = ["timeOrigin", "requestTime", "redirectStart", "redirectEnd", "fetchStart", "dnsStart", "dnsEnd", "connectStart", "connectEnd", "tlsStart", "requestStart", "responseStart", "responseEnd"];
        JsonObject timings = [];
        foreach (string name in names)
        {
            timings[name] = 0;
        }

        return timings;
    }

    private static JsonArray CreateHeaders(params string[] namesAndValues)
    {
        JsonArray headers = [];
        for (int i = 0; i < namesAndValues.Length; i += 2)
        {
            headers.Add(new JsonObject { ["name"] = namesAndValues[i], ["value"] = new JsonObject { ["type"] = "string", ["value"] = namesAndValues[i + 1] } });
        }

        return headers;
    }

    private static IEnumerable<string> GetHeaders(JsonObject answer)
    {
        return answer["headers"].AsArray().Select(header => $"{header["name"]}={header["value"]["value"]}");
    }

    private static string GetBody(JsonObject answer)
    {
        JsonNode body = answer["body"];
        string value = (string)body["value"];
        return (string)body["type"] == "base64" ? Encoding.UTF8.GetString(Convert.FromBase64String(value)) : value;
    }

    private Task SendRequestEventAsync(params int[] intercepts)
    {
        return RemoteEnd.SendEventAsync("network.beforeRequestSent", CreateEvent(Url, intercepts));
    }

    private async Task<JsonObject> SendRequestAsync(string expectedAnswer, params int[] intercepts)
    {
        await SendRequestEventAsync(intercepts);
        await WaitForAnswerAsync();
        return GetOnlyAnswer(expectedAnswer);
    }

    private async Task<JsonObject> SendResponseAsync(string expectedAnswer, params int[] intercepts)
    {
        JsonObject networkEvent = CreateEvent(Url, intercepts);
        networkEvent["response"] = CreateResponse(200);
        await RemoteEnd.SendEventAsync("network.responseStarted", networkEvent);
        await WaitForAnswerAsync();
        return GetOnlyAnswer(expectedAnswer);
    }

    private async Task<JsonObject> SendChallengeAsync(params int[] intercepts)
    {
        JsonObject networkEvent = CreateEvent(Url, intercepts);
        networkEvent["response"] = CreateResponse(401);
        await RemoteEnd.SendEventAsync("network.authRequired", networkEvent);
        await WaitForAnswerAsync();
        return RemoteEnd.BiDiCalls.Last(call => call.Method == "network.continueWithAuth").Parameters;
    }

    private JsonObject CreateResponse(int status)
    {
        return new JsonObject
        {
            ["url"] = Url,
            ["protocol"] = "http/1.1",
            ["status"] = status,
            ["statusText"] = "Status",
            ["fromCache"] = false,
            ["headers"] = CreateHeaders("X-Server", "test", "Content-Encoding", "gzip", "Content-Length", "1000"),
            ["mimeType"] = "text/html",
            ["bytesReceived"] = 0,
            ["headersSize"] = 0,
            ["bodySize"] = 0,
            ["content"] = new JsonObject { ["size"] = 0 },
        };
    }

    private async Task WaitForAnswerAsync()
    {
        Assert.That(await answered.WaitAsync(TimeSpan.FromSeconds(30)), Is.True, "The request was left paused");
    }

    private JsonObject GetOnlyAnswer(string method)
    {
        BiDiCall answer = RemoteEnd.BiDiCalls.Last(call => answers.Contains(call.Method));
        Assert.That(answer.Method, Is.EqualTo(method));
        return answer.Parameters;
    }

    private sealed class OtherCredentials : ICredentials;
}
