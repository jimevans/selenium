// <copyright file="ExecutingAsyncJavascriptTests.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ExecutingAsyncJavascriptTests : DriverTestFixture
{
    private IJavaScriptExecutor executor;
    private TimeSpan originalTimeout = TimeSpan.MinValue;

    [SetUp]
    public async Task SetUpEnvironment()
    {
        if (Driver is IJavaScriptExecutor)
        {
            executor = (IJavaScriptExecutor)Driver;
        }

        try
        {
            originalTimeout = await Driver.Manage().Timeouts().GetAsynchronousJavaScriptAsync();
        }
        catch (NotImplementedException)
        {
            // For driver implementations that do not support getting timeouts,
            // just set a default 30-second timeout.
            originalTimeout = TimeSpan.FromSeconds(30);
        }

        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(1));
    }

    [TearDown]
    public async Task TearDownEnvironment()
    {
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(originalTimeout);
    }

    [Test]
    public async Task ShouldSetAndGetScriptTimeout()
    {
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromMilliseconds(3000));

        Assert.That(await Driver.Manage().Timeouts().GetAsynchronousJavaScriptAsync(), Is.EqualTo(TimeSpan.FromSeconds(3)));
    }

    [Test]
    public async Task ShouldNotTimeoutIfCallbackInvokedImmediately()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](123);");
        Assert.That(result, Is.InstanceOf<long>());
        Assert.That((long)result, Is.EqualTo(123));
    }

    [Test]
    public async Task ShouldBeAbleToReturnJavascriptPrimitivesFromAsyncScripts_NeitherNullNorUndefined()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That((long)await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](123);"), Is.EqualTo(123));
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That((await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1]('abc');")).ToString(), Is.EqualTo("abc"));
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That((bool)await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](false);"), Is.False);
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That((bool)await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](true);"), Is.True);
    }

    [Test]
    public async Task ShouldBeAbleToReturnJavascriptPrimitivesFromAsyncScripts_NullAndUndefined()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](null);"), Is.Null);
        Assert.That(await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1]();"), Is.Null);
    }

    [Test]
    public async Task ShouldBeAbleToReturnAnArrayLiteralFromAnAsyncScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1]([]);");
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<object>>());
        Assert.That((ReadOnlyCollection<object>)result, Has.Count.EqualTo(0));
    }

    [Test]
    public async Task ShouldBeAbleToReturnAnArrayObjectFromAnAsyncScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](new Array());");
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<object>>());
        Assert.That((ReadOnlyCollection<object>)result, Has.Count.EqualTo(0));
    }

    [Test]
    public async Task ShouldBeAbleToReturnArraysOfPrimitivesFromAsyncScripts()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1]([null, 123, 'abc', true, false]);");
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<object>>());
        ReadOnlyCollection<object> resultList = result as ReadOnlyCollection<object>;
        Assert.That(resultList, Has.Count.EqualTo(5));
        Assert.That(resultList[0], Is.Null);
        Assert.That((long)resultList[1], Is.EqualTo(123));
        Assert.That(resultList[2].ToString(), Is.EqualTo("abc"));
        Assert.That((bool)resultList[3], Is.True);
        Assert.That((bool)resultList[4], Is.False);
    }

    [Test]
    public async Task ShouldBeAbleToReturnWebElementsFromAsyncScripts()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](document.body);");
        Assert.That(result, Is.InstanceOf<IWebElement>());
        Assert.That((await ((IWebElement)result).GetTagNameAsync()).ToLower(), Is.EqualTo("body"));
    }

    [Test]
    public async Task ShouldBeAbleToReturnArraysOfWebElementsFromAsyncScripts()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        object result = await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1]([document.body, document.body]);");
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<IWebElement>>());
        ReadOnlyCollection<IWebElement> resultsList = (ReadOnlyCollection<IWebElement>)result;
        Assert.That(resultsList, Has.Count.EqualTo(2));
        Assert.That(resultsList[0], Is.InstanceOf<IWebElement>());
        Assert.That(resultsList[1], Is.InstanceOf<IWebElement>());
        Assert.That((await ((IWebElement)resultsList[0]).GetTagNameAsync()).ToLower(), Is.EqualTo("body"));
        Assert.That((IWebElement)resultsList[0], Is.EqualTo((IWebElement)resultsList[1]));
    }

    [Test]
    public async Task ShouldTimeoutIfScriptDoesNotInvokeCallback()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(async () => await executor.ExecuteAsyncScriptAsync("return 1 + 2;"), Throws.InstanceOf<WebDriverTimeoutException>());
    }

    [Test]
    public async Task ShouldTimeoutIfScriptDoesNotInvokeCallbackWithAZeroTimeout()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(async () => await executor.ExecuteAsyncScriptAsync("window.setTimeout(function() {}, 0);"), Throws.InstanceOf<WebDriverTimeoutException>());
    }

    [Test]
    public async Task ShouldNotTimeoutIfScriptCallsbackInsideAZeroTimeout()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        await executor.ExecuteAsyncScriptAsync(
            "var callback = arguments[arguments.length - 1];" +
            "window.setTimeout(function() { callback(123); }, 0)");
    }

    [Test]
    public async Task ShouldTimeoutIfScriptDoesNotInvokeCallbackWithLongTimeout()
    {
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromMilliseconds(500));
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(async () => await executor.ExecuteAsyncScriptAsync(
            "var callback = arguments[arguments.length - 1];" +
            "window.setTimeout(callback, 1500);"), Throws.InstanceOf<WebDriverTimeoutException>());
    }

    [Test]
    public async Task ShouldDetectPageLoadsWhileWaitingOnAnAsyncScriptAndReturnAnError()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(async () => await executor.ExecuteAsyncScriptAsync("window.location = '" + Urls.DynamicPage + "';"), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    public async Task ShouldCatchErrorsWhenExecutingInitialScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        Assert.That(async () => await executor.ExecuteAsyncScriptAsync("throw Error('you should catch this!');"), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    public async Task ShouldNotTimeoutWithMultipleCallsTheFirstOneBeingSynchronous()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromMilliseconds(1000));
        Assert.That((bool)await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](true);"), Is.True);
        Assert.That((bool)await executor.ExecuteAsyncScriptAsync("var cb = arguments[arguments.length - 1]; window.setTimeout(function(){cb(true);}, 9);"), Is.True);
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Edge, "Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Firefox, "Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.IE, "Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses")]
    [IgnoreBrowser(Browser.Safari, "Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses")]
    public async Task ShouldCatchErrorsWithMessageAndStacktraceWhenExecutingInitialScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        string js = "function functionB() { throw Error('errormessage'); };"
                    + "function functionA() { functionB(); };"
                    + "functionA();";

        Assert.That(
            async () => await executor.ExecuteAsyncScriptAsync(js),
            Throws.InstanceOf<WebDriverException>()
            .With.Message.Contains("errormessage")
            .And.Property(nameof(WebDriverException.StackTrace)).Contains("functionB"));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteAsynchronousScripts()
    {
        // Reset the timeout to the 30-second default instead of zero.
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(30));
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);

        IWebElement typer = await Driver.FindElementAsync(By.Name("typer"));
        await typer.SendKeysAsync("bob");
        Assert.That(await typer.GetAttributeAsync("value"), Is.EqualTo("bob"));

        await (await Driver.FindElementAsync(By.Id("red"))).ClickAsync();
        await (await Driver.FindElementAsync(By.Name("submit"))).ClickAsync();

        Assert.That(await GetNumberOfDivElements(), Is.EqualTo(1), "There should only be 1 DIV at this point, which is used for the butter message");

        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(10));
        string text = (string)await executor.ExecuteAsyncScriptAsync(
            "var callback = arguments[arguments.length - 1];"
            + "window.registerListener(arguments[arguments.length - 1]);");
        Assert.That(text, Is.EqualTo("bob"));
        Assert.That(await typer.GetAttributeAsync("value"), Is.Empty);

        Assert.That(await GetNumberOfDivElements(), Is.EqualTo(2), "There should be 1 DIV (for the butter message) + 1 DIV (for the new label)");
    }

    [Test]
    public async Task ShouldBeAbleToPassMultipleArgumentsToAsyncScripts()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        long result = (long)await executor.ExecuteAsyncScriptAsync("arguments[arguments.length - 1](arguments[0] + arguments[1]);", 1, 2);
        Assert.That(result, Is.EqualTo(3));
    }

    [Test]
    public async Task ShouldBeAbleToMakeXMLHttpRequestsAndWaitForTheResponse()
    {
        string script =
            "var url = arguments[0];" +
            "var callback = arguments[arguments.length - 1];" +
            // Adapted from http://www.quirksmode.org/js/xmlhttp.html
            "var XMLHttpFactories = [" +
            "  function () {return new XMLHttpRequest()}," +
            "  function () {return new ActiveXObject('Msxml2.XMLHTTP')}," +
            "  function () {return new ActiveXObject('Msxml3.XMLHTTP')}," +
            "  function () {return new ActiveXObject('Microsoft.XMLHTTP')}" +
            "];" +
            "var xhr = false;" +
            "while (!xhr && XMLHttpFactories.length) {" +
            "  try {" +
            "    xhr = XMLHttpFactories.shift().call();" +
            "  } catch (e) {}" +
            "}" +
            "if (!xhr) throw Error('unable to create XHR object');" +
            "xhr.open('GET', url, true);" +
            "xhr.onreadystatechange = function() {" +
            "  if (xhr.readyState == 4) callback(xhr.responseText);" +
            "};" +
            "xhr.send();";

        await Driver.Navigate().GoToUrlAsync(Urls.AjaxyPage);
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(3));
        string response = (string)await executor.ExecuteAsyncScriptAsync(script, Urls.SleepingPage + "?time=2");
        Assert.That(response.Trim(), Is.EqualTo("<html><head><title>Done</title></head><body>Slept for 2s</body></html>"));
    }

    [Test]
    public async Task ThrowsIfScriptTriggersAlert()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(5));
        await ((IJavaScriptExecutor)Driver).ExecuteAsyncScriptAsync(
            "setTimeout(arguments[0], 200) ; setTimeout(function() { window.alert('Look! An alert!'); }, 50);");
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());

        string title = await Driver.GetTitleAsync();
    }

    [Test]
    public async Task ThrowsIfAlertHappensDuringScript()
    {
        await OpenPageThatAlertsDuringAScriptAsync();
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(5));
        await ((IJavaScriptExecutor)Driver).ExecuteAsyncScriptAsync(
            "addEventListener('alertclosed', arguments[0]); document.documentElement.dataset.script = 'running';");
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());

        // Shouldn't throw
        string title = await Driver.GetTitleAsync();
    }

    [Test]
    public async Task ThrowsIfScriptTriggersAlertWhichTimesOut()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(5));
        await ((IJavaScriptExecutor)Driver).ExecuteAsyncScriptAsync("setTimeout(function() { window.alert('Look! An alert!'); }, 50);");
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());

        // Shouldn't throw
        string title = await Driver.GetTitleAsync();
    }

    [Test]
    public async Task ThrowsIfAlertHappensDuringScriptWhichTimesOut()
    {
        await OpenPageThatAlertsDuringAScriptAsync();
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(5));
        await ((IJavaScriptExecutor)Driver).ExecuteAsyncScriptAsync("document.documentElement.dataset.script = 'running';");
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>());

        // Shouldn't throw
        string title = await Driver.GetTitleAsync();
    }

    /// <summary>
    /// Opens a page that shows an alert itself, but only once a script says that it is running. An alert that opened
    /// a fixed time after the page loaded could come before the script on a slow machine.
    /// </summary>
    private Task OpenPageThatAlertsDuringAScriptAsync()
    {
        return Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithScripts(
                "const timer = setInterval(() => {",
                "  if (document.documentElement.dataset.script === 'running') {",
                "    clearInterval(timer);",
                "    alert('Look, an alert!');",
                "    dispatchEvent(new Event('alertclosed'));",
                "  }",
                "}, 10);")));
    }

    [Test]
    public async Task IncludesAlertTextInUnhandledAlertException()
    {
        await Driver.Manage().Timeouts().SetAsynchronousJavaScriptAsync(TimeSpan.FromSeconds(5));
        string alertText = "Look! An alert!";
        await ((IJavaScriptExecutor)Driver).ExecuteAsyncScriptAsync(
            "setTimeout(arguments[0], 200) ; setTimeout(function() { window.alert('" + alertText
            + "'); }, 50);");
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.InstanceOf<UnhandledAlertException>().With.Property("AlertText").EqualTo(alertText));
    }

    private async Task<long> GetNumberOfDivElements()
    {
        IJavaScriptExecutor jsExecutor = Driver as IJavaScriptExecutor;
        // Selenium does not support "findElements" yet, so we have to do this through a script.
        return (long)await jsExecutor.ExecuteScriptAsync("return document.getElementsByTagName('div').length;");
    }
}
