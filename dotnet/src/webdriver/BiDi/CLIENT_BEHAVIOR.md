# What the client does in place of a browser driver

Chromedriver and geckodriver do more than pass commands on. They remember the current window, wait for pages, handle
prompts, and check elements before using them. BiDi leaves all of that to the client. This document describes what the
.NET bindings do, so that other bindings can do the same.

"Observed" means measured on Chrome 159 and Firefox 162, headless on macOS, in December 2026. Later versions may differ.

**Principles**

1. Use BiDi events wherever they can answer the question.
2. Use injected script only where events cannot, and say why.
3. The browser is the authority. Local state is a copy that can be rebuilt.
4. Never wait for a fixed time. Wait for a condition, with a limit.

## The life of a command

```mermaid
flowchart TD
    Start(["Command"]) --> Turn["Wait for earlier commands"]
    Turn --> Prompt{"Is a prompt open<br>that this command<br>did not expect?"}
    Prompt -->|"yes"| Behavior["Apply the unhandled<br>prompt behavior"]
    Behavior -->|"notify, or ignore"| Fail(["unexpected alert open"])
    Behavior -->|"closed silently"| Page
    Prompt -->|"no"| Page["Wait for a page that is loading"]
    Page --> Run["Run the BiDi commands"]
    Run --> Race{"What happens first?"}
    Race -->|"the result"| Settle["After input or a script,<br>wait for any navigation it began"]
    Race -->|"a prompt"| Done
    Race -->|"the timeout"| Timeout(["timeout"])
    Settle --> Done(["Result"])
```

Commands take turns. Two at once would race on the current frame, navigation and prompt.

## State to keep

| State | Comes from | Used for |
|-------|-----------|----------|
| Windows and frames | `contextCreated`, `contextDestroyed`, and `getTree` at the start | Window handles, frames, "no such window" |
| Navigations in progress | Navigation events | Waiting before and after commands |
| Open prompts | `userPromptOpened`, `userPromptClosed` | Alert commands, and unexpected prompts |
| The realm of each window's or frame's current document | `script.realmCreated`, `script.realmDestroyed` | Running the user's scripts |
| Current window and frame | The user's switch commands | The target of every command |
| Timeouts | Capabilities, then Set Timeouts | Every wait |
| Where each element was found | Results of searches and scripts | Telling a removed element from one in another frame |
| Where the mouse is | Actions | Moves relative to it, and repeated clicks |

Handle events in the order they arrive, on one path. An event handler only updates this state. It never sends a command.

## Windows and frames

- **At the start**, subscribe first, then call `getTree` and merge the result. That way, a window opened in between is
  not lost. Remember windows destroyed in between too, so that merging does not bring them back.
- **Windows** are the contexts that have no parent.
- **Get Window Handles** also calls `getTree`. Observed: Chrome can be slightly late to announce a window that a script
  opened or closed.
- **Closing the last window** ends the session in classic WebDriver. Close it over BiDi, then end the session over
  HTTP, as Quit does, so that the browser driver cleans up. Later commands then go to the browser driver, which answers
  "invalid session id". Without that, the session and the browser would stay open with no window.
- **Switching to a window** only changes local state. Classic WebDriver does not bring the window to the front either.
- **Input and screenshots need the window in front.** Chrome gives no input to a page behind another, and a screenshot of
  it can wait forever. Call `browsingContext.activate` first, if the window is not already in front. This is a visible
  difference from classic.
- **Switching to a frame** asks the page for the frame's `contentWindow`, which BiDi returns as a context.
- **A new page takes its frames with it**, and the window itself then becomes current. If the page only removed the
  current frame, commands fail with "no such window" until the user switches.

## Navigation

A context has at most one navigation in progress.

| Event | Effect |
|-------|--------|
| `navigationStarted` | In progress. It replaces any earlier one |
| `navigationCommitted` | In progress, if its start was not announced |
| `domContentLoaded` | Finished, if the page load strategy is `eager` |
| `load`, `navigationFailed`, `navigationAborted` | Finished |
| `fragmentNavigated`, `historyUpdated` | Nothing to wait for |
| `downloadWillBegin` | Finished. No page will be shown |
| `network.fetchError` with a navigation ID | Finished. Firefox needs this for a 204 response, where no other event ends the navigation |
| `contextDestroyed` | Finished |

Bindings must tolerate a missing event. Firefox 162 rejects a subscription to `navigationAborted`, for example, and leaves
the required `url` out of `navigationStarted` and `navigationFailed` when a `beforeunload` prompt opens, so a strict
parser drops them.

### Did that click begin a navigation?

Classic drivers wait for a page that a click begins to load. Over BiDi, the client first has to find out whether there is
one.

Firefox always announces it before the click returns. Chrome may announce it later. Observed, how often the event had
arrived:

| Checked after | Chrome, link | Chrome, form | Chrome, zero-delay timer | Firefox, all three |
|---------------|--------------|--------------|--------------------------|--------------------|
| The click itself | 18 of 30 | 3 of 30 | 3 of 30 | 90 of 90 |
| One more BiDi command | 30 of 30 | 0 of 30 | 1 of 30 | 90 of 90 |
| A pause of 50 ms | 30 of 30 | 30 of 30 | 30 of 30 | 90 of 90 |

A pause would slow down every click, and would still fail on a slow machine. So events decide whenever they can, and a
script covers only silence:

1. If a navigation was announced, wait for it to end.
2. If not, ask the page. The preload script counts `navigate` events from the Navigation API. The page first lets its
   zero-delay timers run.
3. Stop waiting for that answer if an event arrives. Chrome can hold the question back until the new page is there.
4. If the page counted a navigation, or went away before it could answer, wait for the announcement, then for the end.
5. Otherwise there is none.

Observed: this gave the right page after all of 800 clicks of 10 kinds.

A script can report the `navigate` events it caused, except for a form it submits: browsers begin that navigation only
after the script has ended. A `formdata` event does come at once, but reading a form causes one too. So if a script
caused one, ask the page, as for a click. Observed in Firefox: without that, a navigate command sent right after such a
script was never answered in 19 of 25 tries.

### Other cases

| Case | What happens | What the client does |
|------|--------------|----------------------|
| Back and forward | Chrome does not announce every step. A page restored from the browser's cache is announced but never loads | Mark the old document, then look for a different one that has loaded |
| No more history | The browser returns "no such history entry" | Nothing, like classic |
| A page that immediately goes elsewhere (Chrome) | The first navigation fails, sometimes after the second has finished | Accept the error if a second navigation was announced |
| A server error with no page (Chrome) | The navigation fails, and the old address is still reported | Accept it, and remember the requested address |
| Page load strategy `none` | Browsers still answer only once the server has | Return when the navigation is announced |
| A navigation during another | Firefox can hang | Always wait for the first one |

## Prompts

None of this needs a script.

Start the session with `unhandledPromptBehavior` set to `{"default": "ignore", "beforeUnload": "ignore"}`, so that the
browser leaves every prompt open. Keep the behavior the user asked for, apply it in the client, and report that one in
the capabilities. Observed: chromedriver and geckodriver both take this map in classic New Session, and report it back.
With `ignore` alone, both browsers accept `beforeunload` prompts themselves, and the event's `handler` field says
`accept`.

For each window, keep the open prompt's type, message and default value, and any text typed so far. A prompt raised in a
frame reports the frame's context. File it under the window, because it blocks the whole window.

| Classic command | What the client does |
|-----------------|----------------------|
| Get Alert Text | Returns the stored message |
| Send Alert Text | Stores the text, and sends nothing. For an alert or a confirm: "element not interactable" |
| Accept Alert | `handleUserPrompt` with `accept: true`, and `userText` for a prompt |
| Dismiss Alert | `handleUserPrompt` with `accept: false` |
| Any of these with no prompt | "no such alert" |

**Always send `userText` when accepting a prompt.** Without it, both browsers submit an empty string, where classic
submits the default value.

### A command that opens a prompt

Observed: in both browsers, a click or script that opens a prompt does not finish until the prompt is closed. So wait for
the command or for `userPromptOpened`, whichever comes first.

If it is the prompt, report success; a script returns null. Leave the prompt open for the user's next command. When it is
closed, wait for the input that opened it to finish, and then for any navigation it began.

A script or a timer that opened the prompt goes on as well, so look for a navigation whenever a prompt closes, whatever
opened it. Observed in Firefox: without that, a navigate command sent right after the prompt closed was never answered in
at least 15 of 25 tries, for each way of navigating that was tried.

A prompt can also open in another window, such as a popup that a click opened. Observed in Chrome: an alert in a popup
from the same site stops the scripts of the page that opened it. That page then cannot say whether the click began a
navigation, so stop waiting for that answer when a prompt opens in any window. Commands that run script in the opener,
such as finding elements, wait until they time out; classic chromedriver hangs there too. Firefox goes on running the
opener's scripts.

### A prompt that a command did not expect

| Requested behavior | Action |
|--------------------|--------|
| `dismiss` or `accept` | Close it, then run the command |
| `dismiss and notify` (the default) or `accept and notify` | Close it, then fail with "unexpected alert open" |
| `ignore` | Leave it open, and fail with "unexpected alert open" |

The behavior can differ by type of prompt. The error carries the prompt's message.

These commands skip the check: Status, the alert commands, getting or setting timeouts, getting window handles, switching
windows, and Quit.

The check matters most in Chrome. Observed: a script sent while a prompt is open hangs there, but runs in Firefox.

A prompt can still open after the check. A command that goes over classic HTTP then meets it in the browser driver,
which leaves it open, as the session told it to, and fails with "unexpected alert open" (chromedriver says "invalid
argument: Unexpected dialog type" for `beforeunload`). Wait briefly for the prompt's event, apply the behavior as above,
and if the prompt was closed, send the command once more.

### A prompt that interrupts a command

A page can open a prompt at any time, for example from a timer. Classic drivers do not agree on what to do. Observed, with
the default behavior:

| Command | Classic | The .NET bindings over BiDi |
|---------|---------|-----------------------------|
| Reading something about an element | Both drivers return null, and the next command reports the prompt | The same |
| Finding an element | Chromedriver returns null as the element; geckodriver throws "unknown error" | Reports the prompt, or goes on searching if prompts are closed silently |
| A click whose scrolling opens the prompt | Both report success; chromedriver loses the click | Reports the prompt, or closes it and runs the click again |

### `beforeunload`

Classic WebDriver has no such prompts, so its behaviors do not apply to them. Accept one as it opens, unless an alert
handler is for its window. While one is open:

| | Chrome | Firefox |
|---|---|---|
| The navigation that asked, even with `wait: none` | Does not answer until the prompt closes | The same |
| `script.evaluate` in the page | Hangs until the prompt closes | Runs |
| A classic HTTP command | Fails with "invalid argument: Unexpected dialog type beforeunload" | Fails with "unexpected alert open" |
| Accepting it | The navigation finishes | The same |
| Dismissing it | The navigation fails with "unknown error: net::ERR_ABORTED", and the page stays | Fails with "unknown error: Beforeunload prompt was rejected" |
| Its message | Empty | The browser's own text |

So send nothing to the window until it has closed. When it is dismissed, the navigation has not happened: report
success, as for a navigation the page cancels, and stop waiting for it, since browsers do not always end it with an
event.

### Alert handlers

Draft decision record 18283 lets the user add handlers that are called as each prompt opens. Only the newest handler
for the prompt's window is called, and the unhandled prompt behavior does not apply to that window.

- **Choose the handler when the prompt opens**, and record the prompt together with it, so that no command sees a prompt
  without knowing whether a handler is running for it.
- **Commands wait while the handler runs.** If it closes the prompt, the command that opened it carries on: a script
  that opened a confirm returns the answer. If it leaves the prompt open, treat that as under `ignore`.
- **A command that the handler sends must not wait for the handler**, nor for the command that is waiting for it. Fail
  one that needs the prompt's window at once with "unexpected alert open", since the browser cannot run it.
- **Look for a navigation before the next command**, once a handler has closed a prompt, as whenever a prompt closes. The
  handler must not wait for it, since a command may be waiting for the handler. Observed in Firefox: without that, a
  navigate command sent right after a handler closed a timer's alert was never answered in 12 of 24 tries.
- **Limit the wait.** A handler that waits for the test, which waits for the handler, never finishes. After the
  command timeout, fail the waiting command, and treat the prompt as left open from then on.
- **Run handlers away from the thread that delivers events.** Closing a prompt waits for the event that says it has
  closed, which that thread delivers.

## Timeouts

| Timeout | Default | Applies to |
|---------|---------|------------|
| Implicit | 0 | Finding elements, and waiting for one to be usable before a click or typing |
| Page load | 300 s | Navigation, and waiting for a page before a command |
| Script | 30 s | Execute Script and Execute Async Script |

- **Implicit.** Always search at least once.
- **Page load.** BiDi has no command to stop a page. Chromedriver stops it and geckodriver does not, so call
  `window.stop()` in Chrome only.
- **Script.** BiDi cannot stop a script either. Observed: a promise that never settles is harmless, but a busy script
  blocks every later script in that page.
- **The BiDi client's own limit.** Most clients have a timeout for each command. Turn it off for commands that have a limit
  above, or a slow page fails with the wrong error. Actions have no limit, because they can contain pauses.
- **Timers can end early.** Observed: in .NET, 1,141 of 3,000 ended up to 0.6 ms before their time. Add a millisecond.

## Elements and scripts

- **IDs** are BiDi shared IDs. Observed: classic HTTP uses the same IDs in the same session, so commands that fall back to
  HTTP need no conversion.
- **Removed elements.** BiDi still finds them. Check `isConnected`, and that the element belongs to the current document:
  Firefox keeps recent documents, whose elements still count as connected. Both cases are "stale element reference".
- **Elements from another frame** are "no such element". Browsers report them like removed ones, so remember where each was
  found.
- **Script values** cross the connection as JSON text, with a list of the nodes it mentions. BiDi's own serialization
  loses what classic keeps: `DOMRect` values, `toJSON` results, and objects that appear twice. List each node once,
  because Chrome gives the ID of a repeated node only the first time.
- **Script errors.** Leave an error thrown by the user's script uncaught, so the command fails and BiDi reports the stack
  frames in `exceptionDetails`. Drop the frames of the code that called the script. Observed: Chrome gives the frames no
  URL, and counts their lines from a wrapper of its own; Firefox gives the page's URL, and counts lines from the start of
  the script. Call the script outside any promise executor: Firefox reports an error thrown in one with the frames of the
  code that awaited the promise.
- **Where the user's scripts run.** Send them to the realm of the current document, not to the window or frame. Take
  the realm from `script.realmCreated`, ignoring sandboxes and workers, or ask `script.getRealms` when no event has
  announced it, as for a window that was open before the session subscribed. Observed: Firefox runs a script sent to a
  window again in the window's next document, when the window navigates away from its first blank page; sent to a realm,
  the call fails instead. When a navigation from any other page cuts a call off, Firefox never answers it, and Chrome
  fails it with "unknown error". Report a call that a navigation cuts off as "javascript error: document unloaded while
  waiting for result", as classic drivers do.
- **Link text** has to be searched for by script. BiDi can match text, but not only in links, nor as it is displayed.
- **Empty CSS selector.** Observed: Chrome answers it with "unknown error". Reject it as "invalid selector" before
  sending, as classic drivers do.
- **XPath.** BiDi reports a bad expression as "unknown error". Search again by script, which also supports the namespaces
  that a document declares.
- **Closed shadow roots.** A page cannot see one, but BiDi describes it along with its element.

### The preload script

One script runs in every new document, before the page's own. It creates an object with all the functions that replace a
driver's work in the page. A call then sends only a name and its arguments.

It runs in a [sandbox][sandbox]: the page cannot see it or change what it uses. In turn, the sandbox does not see what
the page has changed:

- A property that the page set on an element is `undefined` there.
- A built-in property that the page overrides has its original value. That is worse, because it looks right.

Classic drivers do see those changes. Chromedriver reads `element[name]` in the page, and geckodriver removes the
protection around the element first. So Get Attribute, Get Property, Get Title and the user's own scripts run in the page
itself.

A preload script only affects documents created after it. Run it once in each page that is open at the start. If a
function is missing, run the script there and try again, once.

Observed cost and gain, in median milliseconds. "Before" sent each script with its call, except the one for visibility:

| Operation | Chrome before | Chrome after | Firefox before | Firefox after |
|-----------|---------------|--------------|----------------|---------------|
| Get the text of an element | 1.8 | 0.6 | 0.8 | 0.3 |
| Find by link text | 2.2 | 0.5 | 1.1 | 0.2 |
| Load a simple page | 25.6 | 28.2 | 4.2 | 6.1 |
| Load a page with ten frames | 31.0 | 32.0 | 20.9 | 38.7 |

Clearing a field from the sandbox has another benefit. Frameworks such as React replace an input's `value` property to
notice changes. A script in the page goes through the replacement, and the framework then sees nothing new.

### Scripts that the user adds to every page

| Feature | BiDi | What to know |
|---------|------|--------------|
| A script that runs in every new page | `script.addPreloadScript` | A preload script is a function, so what it declares is local. To make it global, have the function evaluate the source: `(0, eval)(source)`. Observed: this works even in pages whose policy forbids `eval` or requires trusted types |
| A pinned script | The same, and `script.callFunction` in each page that is open | Store it as a function under a name of its own |
| A function that the page calls to send a message | The same, with a channel as the argument. The messages arrive as `script.message` | Preload scripts run in the order they were added. If a script was added before a function that it uses, add it again afterwards |
| Console messages and uncaught errors | `log.entryAdded` | Browsers send the entries they already have as soon as they are asked |
| Changes to attributes | A `MutationObserver` in the sandbox, with a channel | It can send the element itself, so the page does not have to be marked |

A page with an open prompt does not answer `script.callFunction`. Do not wait for it. It runs the function once the prompt
has been closed.

## Input

Before a click:

1. Reject a file input. Select an `<option>` by script, as classic does.
2. Scroll the element into view if it is not wholly visible, or if something covers it. Try the center, the end and the
   start, because something fixed to an edge of the page can cover it.
3. Check which element is at that point. If it is another one, fail with "element click intercepted".
4. Repeat while the element has no size or cannot be shown, until the implicit wait ends.

| Case | What happens | What the client does |
|------|--------------|----------------------|
| Scrollbars (Chrome) | After scrolling, one covers the edge of the page for about 0.8 s | Wait while something that contains the element is in the way |
| Clicking twice in one place (Chrome) | A move to where the mouse already is sends no event | Move one pixel away first |
| Input in frames (Chrome) | Positions are wrong once the parent page has scrolled, and relative moves add the frame's offset twice | Work out the position in the window, and send input there |
| Input outside the window (Chrome) | It is accepted without an error | Check positions, and fail with "move target out of bounds" |
| A click that removes its own frame (Firefox) | The command fails, because the frame has gone | Treat the click as done |
| A pointer that moves to an element a parent's overflow hides | Chromedriver scrolls the element into view first; Chrome's BiDi input and geckodriver do not, so the pointer lands on what hides it | Before the actions, scroll each element a pointer moves to into view (`nearest`) if a hit test at its center misses it. When browsers implement a BiDi action that scrolls an element into view, use it at the start of the sequences for clicking, dragging and typing instead |
| Pen input (Chrome) | No pointer or mouse events while a pen hovers, and positions off by up to two pixels; classic HTTP has neither problem | Send actions that use a pen over classic HTTP. Release input there too, because the browser driver keeps that input's state apart from BiDi's |

## Cookies

BiDi returns every cookie of the browser's storage partition. Classic returns only those for the current page. So filter
them by domain, path and `Secure`, treating the local computer as secure.

When adding a cookie, check its domain against the page first: "invalid cookie domain". A leading dot is what makes a
cookie visible to subdomains.

## Screenshots

Chrome only captures whole windows. For an element in a frame, capture the window, and clip it to the element's position.

## Web extensions

| Browser | What it accepts | What to send |
|---------|-----------------|--------------|
| Chrome | Only a directory that it can read itself | The path. For a remote session, upload the directory to the server first, and send the path that the server returns |
| Firefox | An archive. It accepts a directory too, but then never starts the extension | The content of an archive. Make one from a directory |

## Checking a new implementation

Run the same browser tests over both protocols, and compare the results test by test rather than by total. A test that
disappears matters as much as one that fails. In .NET, the tests of the classic API have the same results over both, except
that making the window full screen in Chrome works only over BiDi.

[sandbox]: https://w3c.github.io/webdriver-bidi/#type-script-Target
