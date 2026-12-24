// <copyright file="BrowserState.cs" company="Selenium Committers">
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

using WebDriverBiDi.BrowsingContext;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Holds what BiDi events have said about windows, frames, navigations and prompts.
/// </summary>
/// <remarks>
/// Classic WebDriver keeps this state in the browser driver. Over BiDi it belongs to the client. Event handlers only
/// change state here and never send a command, so they can run on the thread that dispatches events, in order.
/// </remarks>
internal sealed class BrowserState
{
    private readonly object stateLock = new();
    private readonly List<Context> contexts = [];
    private readonly HashSet<string> destroyed = [];
    private readonly Dictionary<string, Prompt> prompts = [];

    // The realm of each context's current document, where the page's own scripts run.
    private readonly Dictionary<string, string> pageRealms = [];
    private TaskCompletionSource<bool> changed = NewSignal();

    /// <summary>
    /// Gets or sets a value indicating whether a navigation is over once the DOM is ready, instead of when the page
    /// has loaded. This is the "eager" page load strategy.
    /// </summary>
    public bool FinishesWhenInteractive { get; set; }

    /// <summary>
    /// Gets how many navigations, of any kind, have been announced in any window.
    /// </summary>
    public long TotalActivityCount { get; private set; }

    /// <summary>
    /// Gets the task that completes the next time anything in this object changes.
    /// Read it before checking a condition, so that a change made in between is not missed.
    /// </summary>
    public Task Changed
    {
        get
        {
            lock (this.stateLock)
            {
                return this.changed.Task;
            }
        }
    }

    /// <summary>
    /// Adds the contexts in a browsing context tree.
    /// </summary>
    /// <param name="tree">The top-level contexts returned by the browser.</param>
    /// <param name="isComplete"><see langword="true"/> if windows missing from the tree no longer exist.</param>
    public void Merge(IEnumerable<BrowsingContextInfo> tree, bool isComplete)
    {
        this.Update(() =>
        {
            List<BrowsingContextInfo> roots = [.. tree];
            foreach (BrowsingContextInfo root in roots)
            {
                this.AddTree(root, null);
            }

            if (isComplete)
            {
                foreach (Context window in this.contexts.Where(c => c.ParentId is null && !roots.Any(r => r.BrowsingContextId == c.Id)).ToList())
                {
                    this.RemoveTree(window.Id);
                }
            }
        });
    }

    public void ContextCreated(string id, string? parentId, string url)
    {
        this.Update(() =>
        {
            this.destroyed.Remove(id);
            this.Add(id, parentId, url);
        });
    }

    public void ContextDestroyed(string id)
    {
        this.Update(() => this.RemoveTree(id));
    }

    /// <summary>
    /// Records the realm that a context's new document runs its own scripts in.
    /// </summary>
    /// <param name="contextId">The context.</param>
    /// <param name="realmId">The realm.</param>
    public void PageRealmCreated(string contextId, string realmId)
    {
        lock (this.stateLock)
        {
            this.pageRealms[contextId] = realmId;
        }
    }

    /// <summary>
    /// Forgets a realm whose document has gone.
    /// </summary>
    /// <param name="realmId">The realm.</param>
    public void RealmDestroyed(string realmId)
    {
        this.Update(() =>
        {
            foreach (string contextId in this.pageRealms.Where(entry => entry.Value == realmId).Select(entry => entry.Key).ToList())
            {
                this.pageRealms.Remove(contextId);
            }

            // A document restored from the back-forward cache does not load again, so no event will say that a
            // navigation to it has finished. Once a document has gone, the pages that are navigating can be asked
            // instead. Every one is marked, because Firefox does not announce the realms of windows as they are
            // created, so a realm that goes cannot always be tied to its window or frame.
            foreach (Context context in this.contexts.Where(c => c.IsNavigating))
            {
                context.HasLostDocument = true;
            }
        });
    }

    /// <summary>
    /// Gets a value indicating whether a navigation in a context, or in one that contains it, has lost the document
    /// it replaces without a sign that the new one is ready, so that the page should be asked.
    /// </summary>
    /// <param name="id">The context.</param>
    /// <returns><see langword="true"/> if the page should be asked.</returns>
    public bool HasDocumentToCheck(string id)
    {
        lock (this.stateLock)
        {
            return this.SelfAndAncestors(id).Any(c => c.IsNavigating && c.HasLostDocument);
        }
    }

    /// <summary>
    /// Takes the navigation whose page should be asked whether it is ready, so that it is asked once.
    /// </summary>
    /// <param name="id">The context.</param>
    /// <returns>The navigation, or <see langword="null"/> if no page needs asking.</returns>
    public PendingNavigation? TakeDocumentToCheck(string id)
    {
        lock (this.stateLock)
        {
            Context? context = this.SelfAndAncestors(id).FirstOrDefault(c => c.IsNavigating && c.HasLostDocument);
            if (context is null)
            {
                return null;
            }

            context.HasLostDocument = false;
            return new PendingNavigation(context.Id, context.NavigationId, context.NavigationUrl);
        }
    }

    /// <summary>
    /// Gets the realm that a context's current document runs its own scripts in.
    /// </summary>
    /// <param name="contextId">The context.</param>
    /// <returns>The realm, or <see langword="null"/> if no event has announced it.</returns>
    public string? GetPageRealm(string contextId)
    {
        lock (this.stateLock)
        {
            return this.pageRealms.TryGetValue(contextId, out string? realmId) ? realmId : null;
        }
    }

    public void NavigationStarted(string id, string? navigationId, string url)
    {
        this.UpdateContext(id, context =>
        {
            this.TotalActivityCount++;
            context.ActivityCount++;
            context.IsNavigating = true;
            context.NavigationId = navigationId;
            context.NavigationUrl = url;
            context.HasLostDocument = false;
        });
    }

    public void NavigationCommitted(string id, string? navigationId, string url)
    {
        this.UpdateContext(id, context =>
        {
            // The start of a navigation can go unannounced, or be announced in a form that cannot be read. This is then
            // the first sign of it, and its page is still to load.
            if (!context.IsNavigating && navigationId is not null && navigationId != context.NavigationId)
            {
                this.TotalActivityCount++;
                context.ActivityCount++;
                context.IsNavigating = true;
                context.NavigationId = navigationId;
                context.NavigationUrl = url;
                context.HasLostDocument = false;
            }

            context.Url = url;
            context.CommitCount++;
            context.ElementIds.Clear();
        });
    }

    public void NavigatedWithinDocument(string id, string url)
    {
        this.UpdateContext(id, context =>
        {
            this.TotalActivityCount++;
            context.ActivityCount++;
            context.Url = url;
        });
    }

    public void DomContentLoaded(string id, string? navigationId)
    {
        if (this.FinishesWhenInteractive)
        {
            this.NavigationFinished(id, navigationId);
        }
    }

    public void NavigationFinished(string id, string? navigationId)
    {
        this.UpdateContext(id, context =>
        {
            // An event for an earlier navigation must not end the one that replaced it.
            if (context.NavigationId is null || navigationId is null || context.NavigationId == navigationId)
            {
                context.IsNavigating = false;
            }
        });
    }

    /// <summary>
    /// Records a prompt that has opened in its window. A prompt raised by a frame blocks the whole window.
    /// </summary>
    /// <param name="prompt">The prompt, with whatever is to handle it already set.</param>
    public void PromptOpened(Prompt prompt)
    {
        this.Update(() => this.prompts[prompt.WindowId] = prompt);
    }

    public void PromptClosed(string contextId, bool isAccepted)
    {
        this.Update(() =>
        {
            string windowId = this.FindTop(contextId);
            if (this.prompts.TryGetValue(windowId, out Prompt? prompt) && prompt.Type == UserPromptType.BeforeUnload && !isAccepted && this.Find(windowId) is { } window)
            {
                // Staying on the page cancels the navigation that asked. Browsers do not always announce that.
                window.IsNavigating = false;
            }

            this.prompts.Remove(windowId);
        });
    }

    /// <summary>
    /// Forgets a prompt that the browser says is no longer open, unless another has taken its place.
    /// </summary>
    /// <param name="windowId">The ID of the window.</param>
    /// <param name="prompt">The prompt.</param>
    public void PromptGone(string windowId, Prompt prompt)
    {
        this.Update(() =>
        {
            if (this.prompts.TryGetValue(windowId, out Prompt? current) && current == prompt)
            {
                this.prompts.Remove(windowId);
            }
        });
    }

    /// <summary>
    /// Gets the prompt that is open in a window, if any. A prompt raised by a frame blocks the whole window.
    /// </summary>
    public Prompt? GetPrompt(string windowId)
    {
        lock (this.stateLock)
        {
            return this.prompts.TryGetValue(windowId, out Prompt? prompt) ? prompt : null;
        }
    }

    /// <summary>
    /// Gets a value indicating whether a prompt is open in any window.
    /// </summary>
    public bool HasOpenPrompt
    {
        get
        {
            lock (this.stateLock)
            {
                return this.prompts.Count > 0;
            }
        }
    }

    /// <summary>
    /// Records that an element was found in a context.
    /// </summary>
    public void ElementFound(string contextId, string elementId)
    {
        lock (this.stateLock)
        {
            this.Find(contextId)?.ElementIds.Add(elementId);
        }
    }

    /// <summary>
    /// Gets a value indicating whether an element belongs to the current document of a different context. Browsers
    /// report that in the same way as an element that has gone, but classic WebDriver does not.
    /// </summary>
    public bool IsElementElsewhere(string contextId, string elementId)
    {
        lock (this.stateLock)
        {
            return this.contexts.Any(c => c.Id != contextId && c.ElementIds.Contains(elementId))
                && this.Find(contextId)?.ElementIds.Contains(elementId) != true;
        }
    }

    public bool Exists(string id)
    {
        lock (this.stateLock)
        {
            return this.Find(id) is not null;
        }
    }

    /// <summary>
    /// Gets the window that a frame is in, or the ID itself if it is a window or not known.
    /// </summary>
    public string GetWindowId(string id)
    {
        lock (this.stateLock)
        {
            return this.FindTop(id);
        }
    }

    public bool IsWindow(string id)
    {
        lock (this.stateLock)
        {
            return this.Find(id) is { ParentId: null };
        }
    }

    public string? GetParentId(string id)
    {
        lock (this.stateLock)
        {
            return this.Find(id)?.ParentId;
        }
    }

    public List<string> GetWindowIds()
    {
        lock (this.stateLock)
        {
            return this.contexts.Where(c => c.ParentId is null).Select(c => c.Id).ToList();
        }
    }

    public List<string> GetAllIds()
    {
        lock (this.stateLock)
        {
            return this.contexts.Select(c => c.Id).ToList();
        }
    }

    /// <summary>
    /// Gets a value indicating whether a context, or one that contains it, is still loading a page.
    /// </summary>
    public bool IsNavigating(string id)
    {
        lock (this.stateLock)
        {
            return this.SelfAndAncestors(id).Any(c => c.IsNavigating);
        }
    }

    /// <summary>
    /// Gets how many navigations, of any kind, have been announced for a context and those that contain it.
    /// </summary>
    public long GetActivityCount(string id)
    {
        lock (this.stateLock)
        {
            return this.SelfAndAncestors(id).Sum(c => c.ActivityCount);
        }
    }

    /// <summary>
    /// Gets how many times a new document has replaced the one in a context.
    /// </summary>
    public long GetCommitCount(string id)
    {
        lock (this.stateLock)
        {
            return this.Find(id)?.CommitCount ?? 0;
        }
    }

    private static TaskCompletionSource<bool> NewSignal()
    {
        return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private void Update(Action change)
    {
        TaskCompletionSource<bool> signal;
        lock (this.stateLock)
        {
            change();
            signal = this.changed;
            this.changed = NewSignal();
        }

        signal.TrySetResult(true);
    }

    private void UpdateContext(string id, Action<Context> change)
    {
        this.Update(() =>
        {
            if (this.Find(id) is { } context)
            {
                change(context);
            }
        });
    }

    private Context? Find(string id)
    {
        return this.contexts.Find(c => c.Id == id);
    }

    private IEnumerable<Context> SelfAndAncestors(string id)
    {
        for (Context? context = this.Find(id); context is not null; context = context.ParentId is null ? null : this.Find(context.ParentId))
        {
            yield return context;
        }
    }

    private string FindTop(string id)
    {
        return this.SelfAndAncestors(id).LastOrDefault()?.Id ?? id;
    }

    private void AddTree(BrowsingContextInfo info, string? parentId)
    {
        // The tree may have been read before an event that has already been handled.
        if (this.destroyed.Contains(info.BrowsingContextId))
        {
            return;
        }

        this.Add(info.BrowsingContextId, parentId, info.Url);
        foreach (BrowsingContextInfo child in info.Children ?? [])
        {
            this.AddTree(child, info.BrowsingContextId);
        }
    }

    private void Add(string id, string? parentId, string url)
    {
        if (this.Find(id) is { } existing)
        {
            existing.Url = url;
            return;
        }

        this.contexts.Add(new Context(id, parentId, url));
    }

    private void RemoveTree(string id)
    {
        foreach (Context child in this.contexts.Where(c => c.ParentId == id).ToList())
        {
            this.RemoveTree(child.Id);
        }

        this.destroyed.Add(id);
        this.prompts.Remove(id);
        this.contexts.RemoveAll(c => c.Id == id);
    }

    /// <summary>
    /// An open alert, confirm, prompt or <c>beforeunload</c> prompt.
    /// </summary>
    internal sealed class Prompt(string windowId, UserPromptType type, string message, string? defaultValue)
    {
        private int isHandlingAbandoned;

        /// <summary>
        /// Gets the window the prompt blocks.
        /// </summary>
        public string WindowId { get; } = windowId;

        public UserPromptType Type { get; } = type;

        public string Message { get; } = message;

        public string? DefaultValue { get; } = defaultValue;

        /// <summary>
        /// Gets or sets the text the user has asked to type. BiDi only takes it when the prompt is accepted.
        /// </summary>
        public string? TypedText { get; set; }

        /// <summary>
        /// Gets a value indicating whether one of the user's alert handlers was chosen for the prompt. The unhandled
        /// prompt behavior does not apply to it: if the handler leaves it open, it is treated as under "ignore".
        /// </summary>
        public bool IsCoveredByHandler { get; init; }

        /// <summary>
        /// Gets the task that completes once whatever was chosen to handle the prompt as it opened has finished: one of
        /// the user's alert handlers, or the client accepting a <c>beforeunload</c> prompt. It never fails.
        /// </summary>
        public Task? Handling { get; init; }

        /// <summary>
        /// Gets a value indicating whether a command gave up waiting for <see cref="Handling"/>, so that later commands
        /// do not wait for it again.
        /// </summary>
        public bool IsHandlingAbandoned => Volatile.Read(ref this.isHandlingAbandoned) == 1;

        /// <summary>
        /// Stops later commands from waiting for <see cref="Handling"/>.
        /// </summary>
        public void AbandonHandling()
        {
            Volatile.Write(ref this.isHandlingAbandoned, 1);
        }
    }

    private sealed class Context(string id, string? parentId, string url)
    {
        public string Id { get; } = id;

        public string? ParentId { get; } = parentId;

        public string Url { get; set; } = url;

        public bool IsNavigating { get; set; }

        public string? NavigationId { get; set; }

        public string? NavigationUrl { get; set; }

        public bool HasLostDocument { get; set; }

        public long ActivityCount { get; set; }

        public long CommitCount { get; set; }

        /// <summary>
        /// Gets the elements that have been found in the current document.
        /// </summary>
        public HashSet<string> ElementIds { get; } = [];
    }
}
