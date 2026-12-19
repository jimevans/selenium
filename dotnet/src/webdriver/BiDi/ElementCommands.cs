// <copyright file="ElementCommands.cs" company="Selenium Committers">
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

using System.Diagnostics;
using WebDriverBiDi;
using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that find and describe elements.
/// </summary>
internal sealed class ElementCommands : ICommandGroup
{
    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly ScriptRunner scripts;

    public ElementCommands(BiDiSession session, PageWaiter waiter, ScriptRunner scripts)
    {
        this.session = session;
        this.waiter = waiter;
        this.scripts = scripts;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.FindElement] = this.FindElementAsync;
        handlers[DriverCommand.FindElements] = this.FindElementsAsync;
        handlers[DriverCommand.FindChildElement] = this.FindChildElementAsync;
        handlers[DriverCommand.FindChildElements] = this.FindChildElementsAsync;
        handlers[DriverCommand.FindShadowChildElement] = this.FindShadowChildElementAsync;
        handlers[DriverCommand.FindShadowChildElements] = this.FindShadowChildElementsAsync;
        handlers[DriverCommand.GetActiveElement] = this.GetActiveElementAsync;
        handlers[DriverCommand.GetElementShadowRoot] = this.GetShadowRootAsync;
        handlers[DriverCommand.GetElementText] = this.GetTextAsync;
        handlers[DriverCommand.GetElementTagName] = this.GetTagNameAsync;
        handlers[DriverCommand.GetElementAttribute] = this.GetAttributeAsync;
        handlers[DriverCommand.GetElementProperty] = this.GetPropertyAsync;
        handlers[DriverCommand.GetElementValueOfCssProperty] = this.GetCssValueAsync;
        handlers[DriverCommand.GetElementRect] = this.GetRectAsync;
        handlers[DriverCommand.IsElementEnabled] = this.IsEnabledAsync;
        handlers[DriverCommand.IsElementSelected] = this.IsSelectedAsync;
        handlers[DriverCommand.IsElementDisplayed] = this.IsDisplayedAsync;
    }

    private static string GetId(Dictionary<string, object?> reference)
    {
        return reference.Values.First()!.ToString()!;
    }

    private Task<object?> FindElementAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindFirstAsync(parameters, null, cancellationToken);
    }

    private Task<object?> FindElementsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindAllAsync(parameters, null, cancellationToken);
    }

    private Task<object?> FindChildElementAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindFirstAsync(parameters, ElementReference.ForElement(parameters), cancellationToken);
    }

    private Task<object?> FindChildElementsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindAllAsync(parameters, ElementReference.ForElement(parameters), cancellationToken);
    }

    private Task<object?> FindShadowChildElementAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindFirstAsync(parameters, ElementReference.ForShadowRoot(parameters), cancellationToken);
    }

    private Task<object?> FindShadowChildElementsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.FindAllAsync(parameters, ElementReference.ForShadowRoot(parameters), cancellationToken);
    }

    private Task<object?> GetActiveElementAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetActiveElement, [], cancellationToken);
    }

    private async Task<object?> GetShadowRootAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        // Checks that the element is still in the document.
        await this.scripts.CallAsync(PageFunctions.CheckArguments, [ElementReference.ForElement(parameters)], cancellationToken).ConfigureAwait(false);

        // A page cannot see a closed shadow root, but BiDi describes it along with the element.
        CallFunctionCommandParameters command = new("element => element", new ContextTarget(this.session.CurrentContext), false)
        {
            SerializationOptions = new() { MaxDomDepth = 0 },
        };
        command.Arguments.Add(ElementReference.ToSharedReference(parameters));
        EvaluateResult result = await this.waiter.GetAnswerAsync(this.session.Connection.Script.CallFunctionAsync(command, null, cancellationToken), cancellationToken).ConfigureAwait(false);
        string id = ((result as EvaluateResultSuccess)?.Result as NodeRemoteValue)?.Value?.ShadowRoot?.SharedId
            ?? throw new BiDiCommandException(WebDriverError.NoSuchShadowRoot, "no such shadow root: the element does not have one");
        return new Dictionary<string, object?> { [ShadowRoot.ShadowRootReferencePropertyName] = id };
    }

    private Task<object?> GetTextAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetText, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private Task<object?> GetTagNameAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetTagName, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private Task<object?> GetAttributeAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetDomAttribute, [ElementReference.ForElement(parameters), parameters["name"]], cancellationToken);
    }

    private Task<object?> GetPropertyAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallInPageAsync(PageScripts.GetProperty, [ElementReference.ForElement(parameters), parameters["name"]], cancellationToken);
    }

    private Task<object?> GetCssValueAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetCssValue, [ElementReference.ForElement(parameters), parameters["name"]], cancellationToken);
    }

    private Task<object?> GetRectAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetRect, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private Task<object?> IsEnabledAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.IsEnabled, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private Task<object?> IsSelectedAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.IsSelected, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private Task<object?> IsDisplayedAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.IsDisplayed, [ElementReference.ForElement(parameters)], cancellationToken);
    }

    private async Task<object?> FindFirstAsync(Dictionary<string, object?> parameters, Dictionary<string, object?>? root, CancellationToken cancellationToken)
    {
        object?[] found = await this.FindAsync(parameters, root, true, cancellationToken).ConfigureAwait(false);
        if (found.Length == 0)
        {
            throw new BiDiCommandException(
                WebDriverError.NoSuchElement,
                $"no such element: Unable to locate element: {{\"method\":\"{parameters["using"]}\",\"selector\":\"{parameters["value"]}\"}}");
        }

        return found[0];
    }

    private async Task<object?> FindAllAsync(Dictionary<string, object?> parameters, Dictionary<string, object?>? root, CancellationToken cancellationToken)
    {
        return await this.FindAsync(parameters, root, false, cancellationToken).ConfigureAwait(false);
    }

    private async Task<object?[]> FindAsync(Dictionary<string, object?> parameters, Dictionary<string, object?>? root, bool onlyFirst, CancellationToken cancellationToken)
    {
        string strategy = (string)parameters["using"]!;
        string value = parameters["value"]?.ToString() ?? string.Empty;
        Stopwatch elapsed = Stopwatch.StartNew();
        while (true)
        {
            this.session.EnsureContext();
            object?[] found = await this.FindOnceAsync(strategy, value, root, onlyFirst, cancellationToken).ConfigureAwait(false);
            if (found.Length > 0 || this.session.Timeouts.ImplicitWaitHasExpired(elapsed))
            {
                return found;
            }

            await Task.Delay(SessionTimeouts.ImplicitWaitInterval, cancellationToken).ConfigureAwait(false);
            await this.waiter.WaitForPageAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<object?[]> FindOnceAsync(string strategy, string value, Dictionary<string, object?>? root, bool onlyFirst, CancellationToken cancellationToken)
    {
        Locator locator;
        switch (strategy)
        {
            case "css selector":
            case "tag name":
                if (value.Length == 0)
                {
                    // Classic drivers call an empty selector invalid. Over BiDi, Chrome answers it with "unknown error".
                    throw new BiDiCommandException(WebDriverError.InvalidSelector, $"invalid selector: the {strategy} must not be empty");
                }

                locator = new CssLocator(value);
                break;
            case "xpath":
                locator = new XPathLocator(value);
                break;
            case "link text":
                return await this.FindLinksAsync("linkText", value, root, cancellationToken).ConfigureAwait(false);
            case "partial link text":
                return await this.FindLinksAsync("partialLinkText", value, root, cancellationToken).ConfigureAwait(false);
            default:
                throw new BiDiCommandException(WebDriverError.InvalidArgument, $"invalid argument: there is no locator strategy '{strategy}'");
        }

        LocateNodesCommandParameters command = new(this.session.CurrentContext, locator)
        {
            SerializationOptions = new() { MaxDomDepth = 0 },
            MaxNodeCount = onlyFirst ? 1u : null,
        };
        if (root is not null)
        {
            // BiDi searches elements that have been removed from the page. Classic says they are stale.
            await this.scripts.CallAsync(PageFunctions.CheckArguments, [root], cancellationToken).ConfigureAwait(false);
            command.StartNodes.Add(new SharedReference(GetId(root)));
        }

        string context = this.session.CurrentContext;
        LocateNodesCommandResult result;
        try
        {
            result = await this.waiter.GetAnswerAsync(this.session.Connection.BrowsingContext.LocateNodesAsync(command, null, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (strategy == "xpath" && ex.ErrorCode == ErrorCode.UnknownError)
        {
            object? nodes = await this.scripts.CallAsync(PageFunctions.FindByXPath, [value, root], cancellationToken).ConfigureAwait(false);
            return nodes as object?[] ?? [];
        }

        object?[] found = new object?[result.Nodes.Count];
        for (int i = 0; i < found.Length; i++)
        {
            NodeRemoteValue node = result.Nodes[i];
            this.session.State.ElementFound(context, node.SharedId ?? string.Empty);
            found[i] = ScriptValues.ToReference(node, false);
        }

        return found;
    }

    /// <summary>
    /// Finds links by their text. BiDi can match text, but not the way classic does: on links only, by the text that
    /// is displayed.
    /// </summary>
    private async Task<object?[]> FindLinksAsync(string key, string value, Dictionary<string, object?>? root, CancellationToken cancellationToken)
    {
        object? links = await this.scripts.CallAsync(PageFunctions.FindElements, [new Dictionary<string, object?> { [key] = value }, root], cancellationToken).ConfigureAwait(false);
        return links as object?[] ?? [];
    }
}
