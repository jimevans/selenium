// <copyright file="IeSpecificTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.IE;
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.IE;

[Ignore("")]
[TestFixture]
public class IeSpecificTests : DriverTestFixture
{
    [Test]
    public async Task KeysTest()
    {
        List<string> keyComboNames = new List<string>()
        {
            "Control",
            "Shift",
            "Alt",
            "Control + Shift",
            "Control + Alt",
            "Shift + Alt",
            "Control + Shift + Alt"
        };

        List<string> colorNames = new List<string>()
        {
            "red",
            "green",
            "lightblue",
            "yellow",
            "lightgreen",
            "silver",
            "magenta"
        };

        List<List<string>> modifierCombonations = new List<List<string>>()
        {
            new List<string>() { Keys.Control },
            new List<string>() { Keys.Shift },
            new List<string>() { Keys.Alt },
            new List<string>() { Keys.Control, Keys.Shift },
            new List<string>() { Keys.Control, Keys.Alt },
            new List<string>() { Keys.Shift, Keys.Alt },
            new List<string>() { Keys.Control, Keys.Shift, Keys.Alt}
        };

        List<string> expectedColors = new List<string>()
        {
            "rgba(255, 0, 0, 1)",
            "rgba(0, 128, 0, 1)",
            "rgba(173, 216, 230, 1)",
            "rgba(255, 255, 0, 1)",
            "rgba(144, 238, 144, 1)",
            "rgba(192, 192, 192, 1)",
            "rgba(255, 0, 255, 1)"
        };

        bool passed = true;
        string errors = string.Empty;

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("keyboard_shortcut.html"));
        IWebElement body = await Driver.FindElementAsync(By.CssSelector("body"));
        Actions actions = new Actions(Driver);
        for (int i = 0; i < keyComboNames.Count; i++)
        {
            for (int j = 0; j < modifierCombonations[i].Count; j++)
            {
                actions.KeyDown(modifierCombonations[i][j]);
            }

            actions.SendKeys("1");

            // Alternatively, the following single line of code would release
            // all modifier keys, instead of looping through each key.
            // actions.SendKeys(Keys.Null);
            for (int j = 0; j < modifierCombonations[i].Count; j++)
            {
                actions.KeyUp(modifierCombonations[i][j]);
            }

            await actions.PerformAsync();
            string background = await body.GetCssValueAsync("background-color");
            passed = passed && background == expectedColors[i];
            if (background != expectedColors[i])
            {
                if (errors.Length > 0)
                {
                    errors += "\n";
                }

                errors += string.Format("Key not properly processed for {0}. Background should be {1}, Expected: '{2}', Actual: '{3}'",
                    keyComboNames[i],
                    colorNames[i],
                    expectedColors[i],
                    background);
            }
        }

        Assert.That(passed, errors);
    }

    [Test]
    public async Task InputOnChangeAlert()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AlertsPage);
        await (await Driver.FindElementAsync(By.Id("input"))).ClearAsync();
        IAlert alert = await WaitForAsync<IAlert>(async () => { return await Driver.SwitchTo().AlertAsync(); }, "No alert found");
        await alert.AcceptAsync();
    }

    [Test]
    public async Task ScrollingFrameTest()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("frameScrollPage.html"));

            await WaitForAsync(FrameToExistAndBeSwitchedTo("scrolling_frame"), "No frame with name or id 'scrolling_frame' found");
            IWebElement element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync());

            await Driver.SwitchTo().DefaultContentAsync();

            await WaitForAsync(FrameToExistAndBeSwitchedTo("scrolling_child_frame"), "No frame with name or id 'scrolling_child_frame' found");
            await WaitForAsync(FrameToExistAndBeSwitchedTo("scrolling_frame"), "No frame with name or id 'scrolling_frame' found");
            element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync());
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task AlertSelectTest()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AlertsPage);
        await (await Driver.FindElementAsync(By.Id("value1"))).ClickAsync();
        IAlert alert = await WaitForAsync<IAlert>(async () => { return await Driver.SwitchTo().AlertAsync(); }, "No alert found");
        await alert.AcceptAsync();
    }

    [Test]
    public async Task ShouldBeAbleToBrowseTransformedXml()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.Id("linkId"))).ClickAsync();

        // Using transformed XML (Issue 1203)
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("transformable.xml"));
        await (await Driver.FindElementAsync(By.Id("x"))).ClickAsync();
        // Sleep is required; driver may not be fast enough after this Click().
        Thread.Sleep(2000);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));

        // Act on the result page to make sure the window handling is still valid.
        await (await Driver.FindElementAsync(By.Id("linkId"))).ClickAsync();
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldBeAbleToStartMoreThanOneInstanceOfTheIEDriverSimultaneously()
    {
        IWebDriver secondDriver = await InternetExplorerDriver.CreateAsync();

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await secondDriver.Navigate().GoToUrlAsync(Urls.FormsPage);

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        Assert.That(await secondDriver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));

        // We only need to quit the second driver if the test passes
        await secondDriver.QuitAsync();
    }

    [Test]
    public async Task ShouldPropagateSessionCookies()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("sessionCookie.html"));
        IWebElement setColorButton = await Driver.FindElementAsync(By.Id("setcolorbutton"));
        await setColorButton.ClickAsync();
        IWebElement openWindowButton = await Driver.FindElementAsync(By.Id("openwindowbutton"));
        await openWindowButton.ClickAsync();
        Thread.Sleep(2000);
        string startWindow = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().WindowAsync("cookiedestwindow");
        string bodyStyle = await (await Driver.FindElementAsync(By.TagName("body"))).GetAttributeAsync("style");
        await Driver.CloseAsync();
        await Driver.SwitchTo().WindowAsync(startWindow);
        Assert.That(bodyStyle, Does.Contain("BACKGROUND-COLOR: #80ffff").Or.Contain("background-color: rgb(128, 255, 255)"));
    }

    [Test]
    public async Task ShouldHandleShowModalDialogWindows()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AlertsPage);
        string originalWindowHandle = await Driver.GetCurrentWindowHandleAsync();
        IWebElement element = await Driver.FindElementAsync(By.Id("dialog"));
        await element.ClickAsync();

        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 1; }, "Window count was not greater than 1");

        ReadOnlyCollection<string> windowHandles = await Driver.GetWindowHandlesAsync();
        Assert.That(windowHandles, Has.Exactly(2).Items);

        string dialogHandle = string.Empty;
        foreach (string handle in windowHandles)
        {
            if (handle != originalWindowHandle)
            {
                dialogHandle = handle;
                break;
            }
        }

        Assert.That(dialogHandle, Is.Not.Empty);

        await Driver.SwitchTo().WindowAsync(dialogHandle);
        IWebElement closeElement = await Driver.FindElementAsync(By.Id("close"));
        await closeElement.ClickAsync();

        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count == 1; }, "Window count was not 1");

        windowHandles = await Driver.GetWindowHandlesAsync();
        Assert.That(windowHandles, Has.One.Items);
        await Driver.SwitchTo().WindowAsync(originalWindowHandle);
    }

    [Test]
    public async Task ScrollTest()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll.html"));
        await (await Driver.FindElementAsync(By.Id("line8"))).ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("clicked"))).GetTextAsync(), Is.EqualTo("line8"));
        await (await Driver.FindElementAsync(By.Id("line1"))).ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("clicked"))).GetTextAsync(), Is.EqualTo("line1"));
    }

    [Test]
    public async Task ShouldNotScrollOverflowElementsWhichAreVisible()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll2.html"));
        var list = await Driver.FindElementAsync(By.TagName("ul"));
        var item = await list.FindElementAsync(By.Id("desired"));
        await item.ClickAsync();
        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0].scrollTop;", list), Is.Zero, "Should not have scrolled");
    }

    [Test]
    public async Task ShouldNotScrollIfAlreadyScrolledAndElementIsInView()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll3.html"));
        await (await Driver.FindElementAsync(By.Id("button1"))).ClickAsync();
        var scrollTop = await GetScrollTop();
        await (await Driver.FindElementAsync(By.Id("button2"))).ClickAsync();
        Assert.That(await GetScrollTop(), Is.EqualTo(scrollTop));
    }

    [Test]
    public async Task ShouldBeAbleToHandleCascadingModalDialogs()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("modal_dialogs/modalindex.html"));
        string parentHandle = await Driver.GetCurrentWindowHandleAsync();

        // Launch first modal
        await (await Driver.FindElementAsync(By.CssSelector("input[type='button'][value='btn1']"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 1; }, "Window count was not greater than 1");
        ReadOnlyCollection<string> windows = await Driver.GetWindowHandlesAsync();
        string firstWindowHandle = windows.Except(new List<string>() { parentHandle }).First();
        await Driver.SwitchTo().WindowAsync(firstWindowHandle);
        Assert.That(windows, Has.Exactly(2).Items);

        // Launch second modal
        await (await Driver.FindElementAsync(By.CssSelector("input[type='button'][value='btn2']"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 2; }, "Window count was not greater than 2");
        ReadOnlyCollection<string> windows_1 = await Driver.GetWindowHandlesAsync();
        string secondWindowHandle = windows_1.Except(windows).First();
        await Driver.SwitchTo().WindowAsync(secondWindowHandle);
        Assert.That(windows_1, Has.Exactly(3).Items);

        // Launch third modal
        await (await Driver.FindElementAsync(By.CssSelector("input[type='button'][value='btn3']"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 3; }, "Window count was not greater than 3");
        ReadOnlyCollection<string> windows_2 = await Driver.GetWindowHandlesAsync();
        string finalWindowHandle = windows_2.Except(windows_1).First();
        Assert.That(windows_2, Has.Exactly(4).Items);

        await (await Driver.SwitchTo().WindowAsync(finalWindowHandle)).CloseAsync();
        await (await Driver.SwitchTo().WindowAsync(secondWindowHandle)).CloseAsync();
        await (await Driver.SwitchTo().WindowAsync(firstWindowHandle)).CloseAsync();
        await Driver.SwitchTo().WindowAsync(parentHandle);
    }

    [Test]
    public async Task ShouldBeAbleToHandleCascadingModalDialogsLaunchedWithJavaScriptLinks()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("modal_dialogs/modalindex.html"));
        string parentHandle = await Driver.GetCurrentWindowHandleAsync();

        // Launch first modal
        await (await Driver.FindElementAsync(By.CssSelector("a[id='lnk1']"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 1; }, "Window count was not greater than 1");
        ReadOnlyCollection<string> windows = await Driver.GetWindowHandlesAsync();
        string firstWindowHandle = windows.Except(new List<string>() { parentHandle }).First();
        await Driver.SwitchTo().WindowAsync(firstWindowHandle);
        Assert.That(windows, Has.Exactly(2).Items);

        // Launch second modal
        await (await Driver.FindElementAsync(By.CssSelector("a[id='lnk2']"))).ClickAsync();
        Thread.Sleep(5000);
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 2; }, "Window count was not greater than 2");
        ReadOnlyCollection<string> windows_1 = await Driver.GetWindowHandlesAsync();
        string secondWindowHandle = windows_1.Except(windows).First();
        await Driver.SwitchTo().WindowAsync(secondWindowHandle);
        Assert.That(windows_1, Has.Exactly(3).Items);

        // Launch third modal
        await (await Driver.FindElementAsync(By.CssSelector("a[id='lnk3']"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 3; }, "Window count was not greater than 3");
        ReadOnlyCollection<string> windows_2 = await Driver.GetWindowHandlesAsync();
        string finalWindowHandle = windows_2.Except(windows_1).First();
        Assert.That(windows_2, Has.Exactly(4).Items);

        await (await Driver.SwitchTo().WindowAsync(finalWindowHandle)).CloseAsync();
        await (await Driver.SwitchTo().WindowAsync(secondWindowHandle)).CloseAsync();
        await (await Driver.SwitchTo().WindowAsync(firstWindowHandle)).CloseAsync();
        await Driver.SwitchTo().WindowAsync(parentHandle);
    }

    [Test]
    public async Task TestInvisibleZOrder()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("elementObscuredByInvisibleElement.html"));
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#gLink"));
        await element.ClickAsync();
    }

    private async Task<long> GetScrollTop()
    {
        return (long)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.body.scrollTop;");
    }

    private Func<Task<bool>> FrameToExistAndBeSwitchedTo(string frameName)
    {
        return async () =>
        {
            try
            {
                await Driver.SwitchTo().FrameAsync(frameName);
            }
            catch (NoSuchFrameException)
            {
                return false;
            }

            return true;
        };
    }
}
