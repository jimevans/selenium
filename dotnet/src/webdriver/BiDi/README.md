# WebDriver over BiDi in the .NET bindings

Chrome and Firefox sessions run the classic Selenium API over [WebDriver BiDi][spec] instead of classic HTTP. The API
does not change: `driver.FindElementAsync(...)` does the same thing over either protocol.

BiDi gives a client less than classic WebDriver does. Browser drivers wait for pages, handle prompts, and check that an
element can be clicked; over BiDi, the client has to do all of that. Most of the code here rebuilds that behavior.

| Document | What it covers |
|----------|----------------|
| This one | How the code is organized, what still uses HTTP, and what changed for users |
| [CLIENT_BEHAVIOR.md](CLIENT_BEHAVIOR.md) | What a client must do that a browser driver used to do. Written for any binding |
| [NETWORK.md](NETWORK.md) | The network API |

These follow the decision records on [BiDi boundaries][17670], the [low-level layer][17786],
[web extensions][17817], [network handlers][18279] and the [script API][17776].

## Which protocol a session uses

| Session | Protocol |
|---------|----------|
| Chrome, Edge and Firefox, local or remote | BiDi |
| The same, with `options.UseWebSocketUrl = false` | Classic HTTP |
| The same, if the server returns no `webSocketUrl` | Classic HTTP, with a warning in the log |
| Safari and Internet Explorer | Classic HTTP |

Edge is based on the same code as Chrome, so what this documentation says of Chrome applies to Edge too, unless it says
otherwise.

If the server offers a BiDi connection that cannot be opened, creating the session fails. It does not change to HTTP
silently.

## How it works

Every classic operation already goes through `ICommandExecutor.ExecuteAsync`, so that is where BiDi plugs in.

```mermaid
flowchart TD
    API["Selenium API<br>(WebDriver, WebElement, ...)"] --> Executor["BiDiCommandExecutor<br>starts and ends the session, one command at a time"]
    Executor -->|"New Session, Quit,<br>or no BiDi connection"| Http["HttpCommandExecutor"]
    Executor --> Runner["BiDiCommandRunner<br>prompts, page loads, errors"]
    Runner --> Groups["Command groups<br>(NavigationCommands, InputCommands, ...)"]
    Runner -->|"commands BiDi lacks"| Fallback["HttpFallback"]
    Fallback --> Http
    Groups --> Library["WebDriverBiDi library"]
    Library --> Browser["Browser"]
    Http --> Driver["Browser driver or Grid"]
    Browser -.->|"events"| State["BrowserState"]
    State -.-> Runner
    State -.-> Groups
```

| Class | What it does |
|-------|--------------|
| `BiDiCommandExecutor` | Wraps the HTTP executor. Starts and ends sessions, and makes commands take turns |
| `BiDiSessionRequest` | Adds what BiDi needs to a New Session request |
| `BiDiCommandRunner` | Runs one command: deals with an open prompt, waits for the page, finds the handler, translates errors |
| `ICommandGroup` classes | The commands themselves, such as `ElementCommands` and `CookieCommands` |
| `BiDiSession` | The connection, and the state a browser driver would keep, such as the current window and frame |
| `BrowserState` | What events have said about windows, frames, navigations and prompts |
| `PageWaiter`, `NavigationSettler` | Wait for pages, prompts and commands |
| `ScriptRunner`, `ScriptValues` | Run scripts, and convert arguments and results |
| `PageFunctions`, `PageScripts` | The names of the functions in the preload script, and the few scripts that run in the page |
| `HttpFallback` | Runs over HTTP what BiDi cannot do |
| `Network...`, `...Interception` | The network API |
| `PageInstaller`, `ScriptTraffic` | What `driver.Script` is built on: functions put into every page, and events from scripts |
| `AlertHandlers`, `HandlerScope` | What `driver.Alerts` is built on: choosing a handler as each prompt opens, and letting commands wait for it |
| `EventSubscriptions`, `EventQueue` | Subscribe to events when they are first needed, and run the user's handlers in order |

The JavaScript is in [`Scripts`](Scripts). Bazel bundles it with the shared atoms from `javascript/atoms` into one
preload script.

### Starting a session

1. Selenium Manager and the driver service start the browser driver, as they do for HTTP.
2. New Session goes over HTTP. It asks for `webSocketUrl`, and for prompts to be left open, `beforeunload` prompts
   included, because the client handles them.
3. If the response has a `webSocketUrl`, the executor connects to it. If not, it ends that session and starts another
   without the BiDi settings.
4. The session subscribes to events, installs the preload script, and runs it in the pages that are already open.

## What still uses HTTP

Each of these is marked `CLASSIC HTTP FALLBACK` in the code, so that it can be removed when its reason goes away.

| Command | Why |
|---------|-----|
| New Session | It returns the address of the BiDi connection |
| Quit | The browser driver cleans up after itself |
| Quit after Close closes the last window | Classic WebDriver then ends the session. The window closes over BiDi, and the browser driver cleans up after itself, as for Quit |
| Status | It asks the server, not the session |
| Computed role and label | BiDi can search by them but not read them |
| Virtual authenticators | BiDi has no module for them |
| FedCM dialogs (`FederatedCredentialManagement`) | The FedCM spec defines only classic commands, and no browser offers them over BiDi |
| File upload, downloads and session events in Grid | They belong to Grid, not to the browser |
| Logs (`Manage().Logs`) | An extension of chromedriver |
| Actions that use a pen, in Chrome | Over BiDi, Chrome sends no events while a pen hovers, and misplaces a pen by up to two pixels |
| Commands registered by vendors or users, such as casting and Firefox's `SetContext` | An HTTP end point is all that describes them. A registered command that has a BiDi handler under the same name, such as Chrome's `setPermission` and `executeCdpCommand` or Firefox's `fullPageScreenshot`, goes over BiDi instead |

The browser driver does not know which window and frame the client has chosen, so `HttpFallback` sends it there first.

A command that is neither implemented nor listed throws. A gap cannot hide behind the fallback.

## Adding or moving a command

1. Add a method to the command group it belongs to, and register it in `AddHandlers`. It gets the classic parameters,
   and returns a value in the shape that classic HTTP would.
2. Throw `BiDiCommandException` with a classic error code. Errors from the browser are translated for you.
3. If it was in `HttpFallback`, remove it from there. A command a browser driver registers needs nothing more: once it has a handler, it no longer goes over HTTP.
4. Add it to `commandsThatIgnorePrompts` or `commandsThatPromptsCutShort` in `BiDiCommandRunner` if it belongs there.
5. Prefer an event to a script. If it needs a script, put the function in `Scripts`, and add its name to
   `PageFunctions`. Use `CallAsync` for a function that only reads, and `ActAsync` for one that can open a prompt.
6. Test what is sent with the fake remote end in `dotnet/test/unit/webdriver/BiDi`, and real behavior with browser tests.

[TESTING.md](../../../TESTING.md) explains how to run the browser tests over each protocol, and the checks for native
AOT.

## Using BiDi directly

```csharp
BiDiDriver connection = BiDiConnection.For(driver);
```

This returns the connection that the session itself uses, with the types of [WebDriverBiDi.NET][library]. It is
**not supported**: it is outside the deprecation policy and can change in any release. It is separate from the driver on
purpose, as record 17670 requires.

The connection also has modules for what only one browser can do. Each session gets the ones for its browser:

| Browser | Package | Modules |
|---------|---------|---------|
| Chrome and Edge | `WebDriverBiDi.Chromium` | `CdpModule`, `ChromiumBrowsingContextModule` |
| Firefox | `WebDriverBiDi.Firefox` | `DebuggingModule`, `FirefoxWebExtensionModule`, `ProfilerModule` |

```csharp
CdpModule cdp = BiDiConnection.For(driver).GetModule<CdpModule>(CdpModule.CdpModuleName);
```

`GetModule` throws an `ArgumentException` if the module is for another browser. `BiDiSession` creates the modules, because
the library accepts none once the connection is open.

Ending the session or removing subscriptions through it can break the classic API. Prompts stay open for code that uses
it, because the client handles them only when it runs a command.

## What changed for users

### The asynchronous API

Every operation has an asynchronous member, which holds the real code. The synchronous ones are obsolete and call it.

| Synchronous | Asynchronous |
|-------------|--------------|
| `element.Click()` | `element.ClickAsync()` |
| `driver.Title` | `driver.GetTitleAsync()` |
| `element.Displayed` | `element.IsDisplayedAsync()` |
| `driver.Url = url` | `driver.Navigate().GoToUrlAsync(url)` |
| `new ChromeDriver(options)` | `ChromeDriver.CreateAsync(options)` |
| `new SelectElement(element)` | `SelectElement.CreateAsync(element)` |
| `driver.Quit()` | `driver.QuitAsync()` |

Asynchronous members take a `CancellationToken`. Canceling stops the wait, not the browser: a click may still happen.

Commands take turns, even if the caller does not await them one by one.

### The script API

`driver.Script` follows [decision record 17776][17776]. It replaces `JavaScriptEngine`, which is gone.

- Every script is a function expression, such as `"(a, b) => a + b"`. `ExecuteAsync` waits for a promise, follows the
  session's script timeout, and converts arguments and results as Execute Script does. `ScriptOptions.Body` takes an
  Execute Script string unchanged.
- `PinAsync` keeps a script on pages that load later, not on the page already loaded. One that declares parameters waits
  to be called with `ExecuteAsync(pinned, ...)`; one that declares none is also called on each load, unless
  `RunOnLoad` is false. A pinned script replaces an initialization script.
- Console messages, JavaScript errors, DOM mutations and events a script defines each have an add and a remove
  method, which return and take a `ScriptHandler`. `AddEventHandlerAsync` replaces a callback binding, and a DOM
  mutation handler is one of its specializations.
- Handlers run in the order events arrive, and an exception one throws is logged, not thrown.
- Window handles and sandboxes narrow where scripts and handlers apply.

**Firefox limitation:** once any preload script runs in a page itself, rather than a sandbox, Firefox cannot describe
an exception that a later script throws in that page, and fails the command with "unknown error: Missing stack, unable
to build exceptionDetails". A workaround in `ScriptRunner` reports it as the `JavaScriptException` it is, but without a
stack trace. This applies to `ExecuteScriptAsync` too. A script pinned in a sandbox, or an event handler whose script
runs in one, avoids it.

### Alert handlers

`driver.Alerts` follows the [draft decision record 18283][18283], which may still change. A handler added with
`AddHandlerAsync` is called with a `HandledAlert` as each alert opens, and can accept, dismiss or type into it.

- Only the newest handler for the alert's window is called. Options limit a handler to a window or a user context.
  Removing one, or disposing the `AlertHandler` it returns, hands its alerts back to the one before.
- In a window that a handler is for, the unhandled prompt behavior is off, and the handler also gets `beforeunload`
  prompts. Elsewhere those are accepted, as BiDi does by default. Dismissing one stays on the page, and the navigation
  returns normally.
- Commands wait while a handler runs for an alert in their window, so a script that opens a confirm returns the
  handler's answer. An alert the handler leaves open is treated as under "ignore": the Alert API can act on it.
- A handler should act only through its `HandledAlert`. A command it sends for the alert's window fails at once, and a
  handler that waits for the test cannot finish: the command waiting for it gives up after the command timeout.
- An exception a handler throws is thrown by the command that was waiting for it, or else by the next one.

### Handlers and events

The handlers of `driver.Script`, and the monitoring handlers of `driver.Network`, can be asynchronous. Within each of the
two, an event waits until the handlers of the one before it have finished, so handlers see events in the order they
arrived.

To read events later rather than handle them as they arrive, give an `EventRecorder<T>`'s `Add` method as the handler:

```csharp
await using EventRecorder<ConsoleMessage> messages = new();
await driver.Script.AddConsoleMessageHandlerAsync(messages.Add);
await button.ClickAsync();
ConsoleMessage ready = await messages.WaitForAsync(m => m.Text == "ready", TimeSpan.FromSeconds(10));
```

- `TakeAll`, `ReadAllAsync` and `WaitForAsync` each remove the events they return, so an event one of them returns
  is not seen by the others.
- A recorder keeps events until they are read, without limit. Dispose of it, or remove its handler, when done.
- An element in an event becomes stale if its page changes before the event is read.
- It refuses network events that a handler has to settle, such as `InterceptedRequest`: by the time one is read, the
  browser has already let it go on.

`ObservableEvent<T>` stands in for a .NET event, whose handlers cannot be awaited. `AddObserver` takes a synchronous or
an asynchronous handler and returns an `EventObserver`; disposing of it removes the handler. The event awaits each
handler in turn, and once all have run, throws what they threw.

### Code that may have to change

| Who | Why |
|-----|-----|
| Implementers of `ICommandExecutor` or `INavigation` | Their asynchronous methods gained a `CancellationToken`. Callers only need to recompile |
| Implementers of `IWebDriver`, `IWebElement` and similar interfaces | There are new members |
| Subclasses that override synchronous members, such as `Execute` | Asynchronous calls do not reach the override. This may affect Appium's .NET client |
| Users of `AsBiDiAsync()` and its types | Removed. Use the classic API, the network API, or `BiDiConnection` |
| Users of `NetworkRequestHandler` and similar types | Replaced. See [NETWORK.md](NETWORK.md#moving-from-the-cdp-api) |
| Users of `NetworkRequestSent`, `NetworkResponseReceived` and `StartMonitoringAsync` | Replaced by monitoring handlers. See [NETWORK.md](NETWORK.md#observing-without-changing) |
| Users of `JavaScriptEngine` | Removed. Use `driver.Script`; see "The script API" above |
| Handlers of `HttpCommandExecutor.SendingRemoteHttpRequest` | It is an `ObservableEvent` now: `AddObserver` instead of `+=`. Subclasses override `OnSendingRemoteHttpRequestAsync` |
| Users of `UserPromptHandler.PerPromptType` | Obsolete, as draft record 18283 asks. Use one behavior for every prompt, and alert handlers to treat types of prompt differently. It still works |
| Users of `InstallAddOn` in Firefox | Obsolete. Use `InstallWebExtensionAsync`, which works in Chrome too |

### Frameworks

The package targets `net10.0` and `netstandard2.0`. It no longer has separate builds for .NET Framework 4.6.2 and
.NET 8, which now get the `netstandard2.0` build. The test suites give the same results with that build on .NET 8. It has
not been tested on .NET Framework.

Projects for .NET 8 and 9 get build warnings such as "System.Text.Json 11.0.1 doesn't support net8.0". They come from
dependencies that Microsoft has not tested on those versions, which are out of support. The builds still succeed. To hide
the warnings, set `SuppressTfmSupportBuildWarnings` to `true` in the project.

## Known limits

- **Windows come to the front.** Chrome needs this for input and screenshots. Classic WebDriver leaves them where they
  are.
- **Delayed navigations are missed.** A page that goes elsewhere some time after a click is not waited for.
- **A page can change between the checks before a click and the click.** Browser drivers have the same problem, but for a
  shorter time.
- **A busy script cannot be stopped.** After a script timeout, a script that never yields still blocks the page.
- **The command boundary is untyped.** Commands and results pass through it as dictionaries in their classic shapes. That
  gives both protocols one API, at the cost of type safety inside.
- **Chrome DevTools Protocol (CDP) remains** for users who call it. The `DevTools` namespace has a connection of its own to
  the browser. `ExecuteCdpCommandAsync` goes over BiDi, in a CDP session that only it uses: the session that Chrome shares
  over BiDi is the one its own BiDi code needs, and disabling the `Network`, `Page` and `Runtime` domains there made the
  next navigation time out.
- **CDP errors have no codes over BiDi.** Their classic errors are chosen by message, so an unusual one can become an
  "unknown error" where chromedriver reports something more exact.
- **A CDP result with broken Unicode never arrives.** Observed in Chrome 159: if a string in it holds half of a surrogate
  pair, the command times out. Chromedriver replaces the character.

[spec]: https://w3c.github.io/webdriver-bidi/
[library]: https://webdriverbidi-net.github.io/webdriverbidi-net/
[17670]: ../../../../docs/decisions/17670-bidi-implementation-boundaries.md
[17776]: ../../../../docs/decisions/17776-bidi-script.md
[17786]: ../../../../docs/decisions/17786-bidi-low-level-behavioral-contract.md
[17817]: ../../../../docs/decisions/17817-driver-extension-install.md
[18279]: ../../../../docs/decisions/18279-network-handler-behavior.md
[18283]: https://github.com/SeleniumHQ/selenium/pull/18283
