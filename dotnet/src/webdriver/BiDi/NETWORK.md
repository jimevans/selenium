# The network API

`driver.Network` observes and changes network traffic, in Chrome and Firefox. It follows [decision record 18279][18279],
needs a BiDi session, and works in native AOT applications.

```csharp
INetwork network = driver.Network;

// Fail matching requests.
NetworkHandler handler = await network.AddRequestHandlerAsync(
    request => request.Fail(),
    new RequestHandlerOptions { UrlPatterns = { "https://ads.example.com/" } });

// Change every request, and let it go on.
await network.AddRequestHandlerAsync(request => request.Headers["X-Test"] = "true");

// Answer a request without sending it.
await network.AddRequestHandlerAsync(
    request => request.Respond(new MockResponse { BodyText = "Hello" }),
    new RequestHandlerOptions { UrlPatterns = { new UrlPattern { HostName = "api.example.com" } } });

// Log in.
await network.AddAuthenticationAsync("user", "password");

await network.RemoveRequestHandlerAsync(handler);
await network.ClearRequestHandlersAsync();
```

| Kind | Added with | A handler can |
|------|------------|---------------|
| Request | `AddRequestHandlerAsync` | Change it, then `Fail`, `Respond` or `Submit` |
| Response | `AddResponseHandlerAsync` | Change it, then `Fail` or `Submit` |
| Authentication | `AddAuthenticationHandlerAsync`, `AddAuthenticationAsync` | `Authenticate` or `Cancel` |

Each kind has its own `Remove...Async` and `Clear...Async`. Disposing the `NetworkHandler` that `Add...Async` returns removes the handler too, so `await using` works.

## Rules

- **The newest handler runs first.** If it settles the event, for example with `Fail`, no other handler runs. If not, its
  changes pass to the next one.
- **If no handler settles the event**, it goes on with the changes.
- **Settling twice throws**, and so does settling after the handlers have finished.
- **The browser matches URLs**, not Selenium. There are no wildcards and no conditions; put those inside the handler. A
  pattern that cannot be valid throws before anything is sent.
- **A handler applies to the whole session** unless it is given a `WindowHandle` or a `UserContext`, but not both.
- **Bodies of requests are only available with `CollectBody = true`.** Bodies of responses cannot be read, only replaced.
- **`Original` and `OriginalBody`** are what the browser sent, before any handler changed it.

## When a handler throws

The request fails, or the challenge is canceled, and no other handler runs. The exception is thrown as the inner
exception of a `WebDriverException`, by the first of these:

1. the driver command in progress
2. the next driver command
3. `QuitAsync`, once the session has ended

`DisposeAsync` does not throw it. The exception is always logged as well.

## Using the driver in a handler

A handler can send commands. It must not wait for the page whose request it is holding, because that page is waiting for
the handler. Chrome does not answer a command about a page until that page arrives.

## Observing without changing

Monitoring handlers report traffic without pausing it: `AddRequestSentHandlerAsync` and
`AddResponseReceivedHandlerAsync`, each with a `Remove…` and a `Clear…`. Record 18279 does not cover them, so they
follow its registration shape, and otherwise behave like the passive script handlers of record 17776:

- They are run in the order they were added, not last first, because none of them can settle anything.
- An exception one throws is logged, not thrown, so that watching cannot fail the session.
- `NetworkMonitorOptions` limits one to a window or a user context. It takes no URL patterns: record 18279 has the
  browser match those, and the browser can only match them for an intercept, not for traffic it merely reports.
- The response handler gets the request with the response, and no body.

## Moving from the CDP API

| Before | Now |
|--------|-----|
| `driver.Manage().Network` | `driver.Network`. The old path is obsolete and returns the same object |
| `StartMonitoring`, `StopMonitoring`, `NetworkRequestSent`, `NetworkResponseReceived` | `AddRequestSentHandlerAsync`, `AddResponseReceivedHandlerAsync`, which need nothing started |
| `NetworkRequestHandler` with a matcher and a transformer | A function, with URL patterns |
| `NetworkRequestHandler.ResponseSupplier` | `request.Respond(...)` |
| `NetworkResponseHandler` | A function given to `AddResponseHandlerAsync` |
| `NetworkAuthenticationHandler` | `AddAuthenticationAsync`, or a function for anything more |

The old handler types have been removed.

## How it is built

This part is for anyone who changes the code, or builds the same API in another binding.

1. **Each handler has an intercept of its own.** The event lists the intercepts it matched, so the browser does all the
   matching, and the client only looks them up.
2. **Every paused request is answered.** If the browser rejects the answer, fail the request, and report the error.
3. **Intercepts that are not ours are left alone.** They belong to whoever added them through `BiDiConnection`.
4. **Subscribe before adding the first intercept**, and stay subscribed. A request paused without a subscription would
   wait forever.
5. **A request can be paused before its handler is known.** The browser can act on an intercept before it has answered
   the command that added it. While a handler is being added, hold events with unknown intercepts, then look again.
6. **A request can be paused for a handler that has gone.** Remember the intercepts of removed handlers, and let those
   requests go on.
7. **Run handlers away from the thread that delivers events**, which every command depends on.
8. **Commands from a handler skip the queue, and do not wait for a page.** The command that holds the queue may be
   waiting for that handler.
9. **Send complete headers.** BiDi replaces the whole list. Their names are not case-sensitive.
10. **When replacing a body**, remove `Content-Encoding`, `Content-Length` and `Transfer-Encoding`, then set the new
    length.
11. **Replace a response's body with `network.provideResponse`.** For other changes, use `network.continueResponse`.
12. **Limit how often credentials are offered.** When they are wrong, the browser asks again, forever. Two attempts per
    request allow for a proxy and a server.
13. **Let go of a collected body only after answering the request.** Chrome can otherwise lose track of it.
14. **A user context is checked by the client.** BiDi can limit an intercept to windows, but not to a user context, so
    requests from others are paused for a moment too.

## Limits in browsers

| Browser | Limit |
|---------|-------|
| Both | A request cannot be failed during authentication, so an exception there cancels the challenge |
| Firefox 162 | It cannot replace the body of a response. The request fails, and the error says why |
| Chrome 159 and earlier | It sends a status of -1 with authentication challenges. WebDriverBiDi.NET 0.0.66 [reads it as 0][327]; other clients may have to do the same |
| Chrome | It sometimes does not pause the request that a redirect leads to ([issue 597453893][597453893]) |
| Firefox | A page's `fetch` rejects the response to a request whose URL was changed ([bug 2014825][2014825]) |

The last two were reported by [Dramaturge][dramaturge], which also routes traffic over BiDi. They have not been confirmed
here.

[18279]: ../../../../docs/decisions/18279-network-handler-behavior.md
[327]: https://github.com/webdriverbidi-net/webdriverbidi-net/issues/327
[597453893]: https://issues.chromium.org/issues/597453893
[2014825]: https://bugzilla.mozilla.org/show_bug.cgi?id=2014825
[dramaturge]: https://webdriverbidi-net.github.io/dramaturge/
