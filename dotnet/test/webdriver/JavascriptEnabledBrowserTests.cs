// <copyright file="JavascriptEnabledBrowserTests.cs" company="Selenium Committers">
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

using System.Drawing;
using NUnit.Framework.Constraints;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class JavascriptEnabledBrowserTests : DriverTestFixture
{
    [Test]
    public async Task DocumentShouldReflectLatestTitle()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Testing Javascript"));
        await (await Driver.FindElementAsync(By.LinkText("Change the page title!"))).ClickAsync();
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Changed"));
    }

    [Test]
    public async Task DocumentShouldReflectLatestDom()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        String currentText = await (await Driver.FindElementAsync(By.XPath("//div[@id='dynamo']"))).GetTextAsync();
        Assert.That(currentText, Is.EqualTo("What's for dinner?"));

        IWebElement element = await Driver.FindElementAsync(By.LinkText("Update a div"));
        await element.ClickAsync();

        String newText = await (await Driver.FindElementAsync(By.XPath("//div[@id='dynamo']"))).GetTextAsync();
        Assert.That(newText, Is.EqualTo("Fish and chips!"));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Not working properly in Chrome")]
    [IgnoreBrowser(Browser.Edge, "Not working properly in Edge")]
    public async Task ShouldWaitForLoadsToCompleteAfterJavascriptCausesANewPageToLoad()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Id("changeme"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Page3"; }, "Browser title was not 'Page3'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Page3"));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Not working properly in Chrome")]
    [IgnoreBrowser(Browser.Edge, "Not working properly in Edge")]
    public async Task ShouldBeAbleToFindElementAfterJavascriptCausesANewPageToLoad()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Id("changeme"))).ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Page3"; }, "Browser title was not 'Page3'");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("3"));
    }

    [Test]
    public async Task ShouldFireOnChangeEventWhenSettingAnElementsValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("change"))).SendKeysAsync("foo");
        String result = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();

        Assert.That(result, Is.EqualTo("change"));
    }

    [Test]
    public async Task ShouldBeAbleToSubmitFormsByCausingTheOnClickEventToFire()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("jsSubmitButton"));
        await element.ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnSubmitButtons()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("submittingButton"));
        await element.ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task Issue80ClickShouldGenerateClickEvent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("clickField"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("Hello"));

        await element.ClickAsync();

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("Clicked"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToFocusedElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await (await Driver.FindElementAsync(By.Id("switchFocus"))).ClickAsync();

        IWebElement element = await Driver.SwitchTo().ActiveElementAsync();
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("theworks"));
    }

    [Test]
    public async Task IfNoElementHasFocusTheActiveElementIsTheBody()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement element = await Driver.SwitchTo().ActiveElementAsync();

        Assert.That(await element.GetAttributeAsync("name"), Is.EqualTo("body"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Window demands focus to work.")]
    public async Task ChangeEventIsFiredAppropriatelyWhenFocusIsLost()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement input = await Driver.FindElementAsync(By.Id("changeable"));
        await input.SendKeysAsync("test");
        await (await Driver.FindElementAsync(By.Id("clickField"))).ClickAsync(); // move focus
        EqualConstraint firstConstraint = new EqualConstraint("focus change blur");
        EqualConstraint secondConstraint = new EqualConstraint("focus change blur");

        Assert.That((await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync()).Trim(), firstConstraint | secondConstraint);

        await input.SendKeysAsync(Keys.Backspace + "t");
        await (await Driver.FindElementAsync(By.Id("clickField"))).ClickAsync();  // move focus

        firstConstraint = new EqualConstraint("focus change blur focus blur");
        secondConstraint = new EqualConstraint("focus blur change focus blur");
        EqualConstraint thirdConstraint = new EqualConstraint("focus blur change focus blur change");
        EqualConstraint fourthConstraint = new EqualConstraint("focus change blur focus change blur"); //What Chrome does
        // I weep.
        Assert.That((await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync()).Trim(),
                   firstConstraint | secondConstraint | thirdConstraint | fourthConstraint);
    }

    /**
     * If the click handler throws an exception, the firefox driver freezes. This is suboptimal.
     */
    [Test]
    public async Task ShouldBeAbleToClickIfEvenSomethingHorribleHappens()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await (await Driver.FindElementAsync(By.Id("error"))).ClickAsync();

        // If we get this far then the test has passed, but let's do something basic to prove the point
        String text = await (await Driver.FindElementAsync(By.Id("error"))).GetTextAsync();

        Assert.That(text, Is.Not.Null);
    }

    [Test]
    public async Task ShouldBeAbleToGetTheLocationOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("window.focus();");
        IWebElement element = await Driver.FindElementAsync(By.Id("keyUp"));

        if (!(element is ILocatable))
        {
            return;
        }

        Point point = await ((ILocatable)element).GetLocationOnScreenOnceScrolledIntoViewAsync();

        Assert.That(point.X, Is.GreaterThan(1));
        Assert.That(point.Y, Is.GreaterThanOrEqualTo(0));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToClickALinkThatClosesAWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        String handle = await Driver.GetCurrentWindowHandleAsync();
        await (await Driver.FindElementAsync(By.Id("new_window"))).ClickAsync();
        await WaitForAsync(async () => { await Driver.SwitchTo().WindowAsync("close_me"); return true; }, "Could not find window with name 'close_me'");

        IWebElement closeElement = await WaitForAsync<IWebElement>(async () =>
        {
            try
            {
                return await Driver.FindElementAsync(By.Id("close"));
            }
            catch (NoSuchElementException)
            {
                return null;
            }
        }, "No element to close window found");
        await closeElement.ClickAsync();

        await Driver.SwitchTo().WindowAsync(handle);
    }
}
