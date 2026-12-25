// <copyright file="CorrectEventFiringTests.cs" company="Selenium Committers">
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
using System.Text;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class CorrectEventFiringTests : DriverTestFixture
{
    [Test]
    public async Task ShouldFireFocusEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("focus", Driver);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Safari, "Safari driver does not support multiple instances")]
    public async Task ShouldFireFocusEventInNonTopmostWindow()
    {
        IWebDriver driver2 = await CreateDriverInstanceAsync();
        try
        {
            // topmost
            await driver2.Navigate().GoToUrlAsync(Urls.JavascriptPage);
            await ClickOnElementWhichRecordsEvents(driver2);
            await AssertEventFired("focus", driver2);

            // non-topmost
            await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
            await ClickOnElementWhichRecordsEvents(Driver);
            await AssertEventFired("focus", Driver);

        }
        finally
        {
            await driver2.QuitAsync();
        }
    }

    [Test]
    public async Task ShouldFireClickEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("click", Driver);
    }

    [Test]
    public async Task ShouldFireMouseDownEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("mousedown", Driver);
    }

    [Test]
    public async Task ShouldFireMouseUpEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("mouseup", Driver);
    }

    [Test]
    public async Task ShouldFireMouseOverEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("mouseover", Driver);
    }

    [Test]
    public async Task ShouldFireMouseMoveEventWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        // This bears some explanation. In certain cases, if the prior test
        // leaves the mouse cursor immediately over the wrong element, then
        // the mousemove event may not get fired, because the mouse does not
        // actually move. Prevent this situation by forcing the mouse to move
        // to the origin.
        await new Actions(Driver).MoveToElement(await Driver.FindElementAsync(By.TagName("body"))).PerformAsync();

        await ClickOnElementWhichRecordsEvents(Driver);

        await AssertEventFired("mousemove", Driver);
    }

    [Test]
    public async Task ShouldNotThrowIfEventHandlerThrows()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("throwing-mouseover"))).ClickAsync();
    }

    [Test]
    public async Task ShouldFireEventsInTheRightOrder()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ClickOnElementWhichRecordsEvents(Driver);

        string text = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();

        int lastIndex = -1;
        List<string> eventList = new List<string>() { "mousedown", "focus", "mouseup", "click" };
        foreach (string eventName in eventList)
        {
            int index = text.IndexOf(eventName);

            Assert.That(text, Does.Contain(eventName), eventName + " did not fire at all. Text is " + text);
            Assert.That(index, Is.GreaterThan(lastIndex), eventName + " did not fire in the correct order. Text is " + text);
            lastIndex = index;
        }
    }

    [Test]
    public async Task ShouldIssueMouseDownEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("mousedown"))).ClickAsync();

        String result = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();
        Assert.That(result, Is.EqualTo("mouse down"));
    }

    [Test]
    public async Task ShouldIssueClickEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("mouseclick"))).ClickAsync();

        String result = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();
        Assert.That(result, Is.EqualTo("mouse click"));
    }

    [Test]
    public async Task ShouldIssueMouseUpEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("mouseup"))).ClickAsync();

        String result = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();
        Assert.That(result, Is.EqualTo("mouse up"));
    }

    [Test]
    public async Task MouseEventsShouldBubbleUpToContainingElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await (await Driver.FindElementAsync(By.Id("child"))).ClickAsync();

        String result = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();
        Assert.That(result, Is.EqualTo("mouse down"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Over classic HTTP, geckodriver fires change when clicking an option that is already selected (https://bugzilla.mozilla.org/show_bug.cgi?id=1550680)", OnlyOverClassicHttp = true)]
    public async Task ShouldEmitOnChangeEventsWhenSelectingElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        //Intentionally not looking up the select tag.  See selenium r7937 for details.
        ReadOnlyCollection<IWebElement> allOptions = await Driver.FindElementsAsync(By.XPath("//select[@id='selector']//option"));

        String initialTextValue = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();

        IWebElement foo = allOptions[0];
        IWebElement bar = allOptions[1];

        await foo.ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.EqualTo(initialTextValue));
        await bar.ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.EqualTo("bar"));
    }

    [Test]
    public async Task ShouldEmitOnClickEventsWhenSelectingElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        // Intentionally not looking up the select tag. See selenium r7937 for details.
        ReadOnlyCollection<IWebElement> allOptions = await Driver.FindElementsAsync(By.XPath("//select[@id='selector2']//option"));

        IWebElement foo = allOptions[0];
        IWebElement bar = allOptions[1];

        await foo.ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.EqualTo("foo"));
        await bar.ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.EqualTo("bar"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not fire change event when clicking on checkbox")]
    public async Task ShouldEmitOnChangeEventsWhenChangingTheStateOfACheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement checkbox = await Driver.FindElementAsync(By.Id("checkbox"));

        await checkbox.ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.EqualTo("checkbox thing"));
    }

    [Test]
    public async Task ShouldEmitClickEventWhenClickingOnATextInputElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement clicker = await Driver.FindElementAsync(By.Id("clickField"));
        await clicker.ClickAsync();

        Assert.That(await clicker.GetAttributeAsync("value"), Is.EqualTo("Clicked"));
    }

    [Test]
    public async Task ShouldFireTwoClickEventsWhenClickingOnALabel()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await (await Driver.FindElementAsync(By.Id("labelForCheckbox"))).ClickAsync();

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(async () => await WaitForAsync(async () => { return (await result.GetTextAsync()).Contains("labelclick chboxclick"); }, "Did not find text: " + await result.GetTextAsync()), Throws.Nothing);
    }

    [Test]
    public async Task ClearingAnElementShouldCauseTheOnChangeHandlerToFire()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("clearMe"));
        await element.ClearAsync();

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        Assert.That((await result.GetTextAsync()).Trim(), Is.EqualTo("Cleared"));
    }

    [Test]
    public async Task SendingKeysToAnotherElementShouldCauseTheBlurEventToFire()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("theworks"));
        await element.SendKeysAsync("foo");
        IWebElement element2 = await Driver.FindElementAsync(By.Id("changeable"));
        await element2.SendKeysAsync("bar");
        await AssertEventFired("blur", Driver);
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Safari driver does not support multiple instances")]
    public async Task SendingKeysToAnotherElementShouldCauseTheBlurEventToFireInNonTopmostWindow()
    {
        IWebDriver driver2 = await CreateDriverInstanceAsync();
        IWebElement element;
        IWebElement element2;
        try
        {
            // topmost
            await driver2.Navigate().GoToUrlAsync(Urls.JavascriptPage);
            element = await driver2.FindElementAsync(By.Id("theworks"));
            await element.SendKeysAsync("foo");
            element2 = await driver2.FindElementAsync(By.Id("changeable"));
            await element2.SendKeysAsync("bar");
            await AssertEventFired("blur", driver2);

            // non-topmost
            await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
            element = await Driver.FindElementAsync(By.Id("theworks"));
            await element.SendKeysAsync("foo");
            element2 = await Driver.FindElementAsync(By.Id("changeable"));
            await element2.SendKeysAsync("bar");
            await AssertEventFired("blur", Driver);
        }
        finally
        {
            await driver2.QuitAsync();
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        element = await Driver.FindElementAsync(By.Id("theworks"));
        await element.SendKeysAsync("foo");
        element2 = await Driver.FindElementAsync(By.Id("changeable"));
        await element2.SendKeysAsync("bar");
        await AssertEventFired("blur", Driver);
    }

    [Test]
    public async Task SendingKeysToAnElementShouldCauseTheFocusEventToFire()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("theworks"));
        await element.SendKeysAsync("foo");
        await AssertEventFired("focus", Driver);
    }

    [Test]
    public async Task SendingKeysToAFocusedElementShouldNotBlurThatElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("theworks"));
        await element.ClickAsync();

        //Wait until focused
        bool focused = false;
        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        for (int i = 0; i < 5; ++i)
        {
            string fired = await result.GetTextAsync();
            if (fired.Contains("focus"))
            {
                focused = true;
                break;
            }

            Thread.Sleep(200);
        }

        Assert.That(focused, Is.True, "Clicking on element didn't focus it in time - can't proceed so failing");

        await element.SendKeysAsync("a");
        await AssertEventNotFired("blur");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Clicking on child does blur parent, whether focused or not.")]
    public async Task ClickingAnUnfocusableChildShouldNotBlurTheParent()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        // Click on parent, giving it the focus.
        IWebElement parent = await Driver.FindElementAsync(By.Id("hideOnBlur"));
        await parent.ClickAsync();
        await AssertEventNotFired("blur");
        // Click on child. It is not focusable, so focus should stay on the parent.
        await (await Driver.FindElementAsync(By.Id("hideOnBlurChild"))).ClickAsync();
        Thread.Sleep(2000);
        Assert.That(await parent.IsDisplayedAsync(), Is.True, "#hideOnBlur should still be displayed after click");
        await AssertEventNotFired("blur");
        // Click elsewhere, and let the element disappear.
        await (await Driver.FindElementAsync(By.Id("result"))).ClickAsync();
        await AssertEventFired("blur", Driver);
    }

    [Test]
    public async Task SubmittingFormFromFormElementShouldFireOnSubmitForThatForm()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement formElement = await Driver.FindElementAsync(By.Id("submitListeningForm"));
        await formElement.SubmitAsync();
        await AssertEventFired("form-onsubmit", Driver);
    }

    [Test]
    public async Task SubmittingFormFromFormInputSubmitElementShouldFireOnSubmitForThatForm()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement submit = await Driver.FindElementAsync(By.Id("submitListeningForm-submit"));
        await submit.SubmitAsync();
        await AssertEventFired("form-onsubmit", Driver);
    }

    [Test]
    public async Task SubmittingFormFromFormInputTextElementShouldFireOnSubmitForThatFormAndNotClickOnThatInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement submit = await Driver.FindElementAsync(By.Id("submitListeningForm-submit"));
        await submit.SubmitAsync();
        await AssertEventFired("form-onsubmit", Driver);
        await AssertEventNotFired("text-onclick");
    }

    [Test]
    public async Task UploadingFileShouldFireOnChangeEvent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement uploadElement = await Driver.FindElementAsync(By.Id("upload"));
        IWebElement result = await Driver.FindElementAsync(By.Id("fileResults"));
        Assert.That(await result.GetTextAsync(), Is.Empty);

        string filePath = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, "test.txt");
        System.IO.FileInfo inputFile = new System.IO.FileInfo(filePath);
        System.IO.StreamWriter inputFileWriter = inputFile.CreateText();
        inputFileWriter.WriteLine("Hello world");
        inputFileWriter.Close();

        await uploadElement.SendKeysAsync(inputFile.FullName);
        // Shift focus to something else because send key doesn't make the focus leave
        await (await Driver.FindElementAsync(By.Id("id-name1"))).ClickAsync();

        inputFile.Delete();
        Assert.That(await result.GetTextAsync(), Is.EqualTo("changed"));
    }

    [Test]
    public async Task ShouldReportTheXAndYCoordinatesWhenClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClickEventPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("eventish"));
        await element.ClickAsync();

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromSeconds(2));
        string clientX = await (await Driver.FindElementAsync(By.Id("clientX"))).GetTextAsync();
        string clientY = await (await Driver.FindElementAsync(By.Id("clientY"))).GetTextAsync();
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromSeconds(0));

        Assert.That(clientX, Is.Not.EqualTo("0"));
        Assert.That(clientY, Is.Not.EqualTo("0"));
    }

    [Test]
    public async Task ClickEventsShouldBubble()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        await (await Driver.FindElementAsync(By.Id("bubblesFrom"))).ClickAsync();
        bool eventBubbled = (bool)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return !!window.bubbledClick;");
        Assert.That(eventBubbled, Is.True, "Event didn't bubble up");
    }

    [Test]
    public async Task ClickOverlappingElements()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("Not supported on IE < 9");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/overlapping_elements.html"));
        Assert.That(async () => await (await Driver.FindElementAsync(By.Id("under"))).ClickAsync(), Throws.InstanceOf<ElementClickInterceptedException>().Or.InstanceOf<WebDriverException>().With.Message.Contains("Other element would receive the click"));
    }

    [Test]
    public async Task ClickAnElementThatDisappear()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("Not supported on IE < 9");
        }

        StringBuilder expectedLogBuilder = new StringBuilder();
        expectedLogBuilder.AppendLine("Log:");
        expectedLogBuilder.AppendLine("mousedown in over (handled by over)");
        expectedLogBuilder.AppendLine("mousedown in over (handled by body)");
        expectedLogBuilder.AppendLine("mouseup in under (handled by under)");
        expectedLogBuilder.Append("mouseup in under (handled by body)");

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/disappearing_element.html"));
        await (await Driver.FindElementAsync(By.Id("over"))).ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("log"))).GetTextAsync(), Does.StartWith(expectedLogBuilder.ToString()));
    }

    private async Task AssertEventNotFired(string eventName)
    {
        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        string text = await result.GetTextAsync();
        Assert.That(text, Does.Not.Contain(eventName));
    }

    private async Task ClickOnElementWhichRecordsEvents(IWebDriver focusedDriver)
    {
        await (await focusedDriver.FindElementAsync(By.Id("plainButton"))).ClickAsync();
    }

    private async Task AssertEventFired(string eventName, IWebDriver focusedDriver)
    {
        IWebElement result = await focusedDriver.FindElementAsync(By.Id("result"));
        string text = await result.GetTextAsync();
        Assert.That(text, Does.Contain(eventName));
    }
}
