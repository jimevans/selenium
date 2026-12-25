// <copyright file="WindowSwitchingTests.cs" company="Selenium Committers">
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
public class WindowSwitchingTests : DriverTestFixture
{
    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldSwitchFocusToANewWindowWhenItIsOpenedAndNotStopFutureOperations()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        await WaitForAsync(WindowWithName("result"), "Could not find window with name 'result'");
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));

        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        string handle = await Driver.GetCurrentWindowHandleAsync();
        await Driver.FindElementAsync(By.Id("iframe_page_heading"));
        await Driver.SwitchTo().FrameAsync("iframe1");
        Assert.That(handle, Is.EqualTo(await Driver.GetCurrentWindowHandleAsync()));
        await Driver.SwitchTo().DefaultContentAsync();
        await Driver.CloseAsync();

        await Driver.SwitchTo().WindowAsync(current);
        //Assert.That(driver.Title, Is.EqualTo("TML Test Page"));
    }

    [Test]
    public async Task ShouldThrowNoSuchWindowException()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();

        Assert.That(
            async () => await Driver.SwitchTo().WindowAsync("invalid name"),
            Throws.TypeOf<NoSuchWindowException>());

        await Driver.SwitchTo().WindowAsync(current);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldThrowNoSuchWindowExceptionOnAnAttemptToGetItsHandle()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();
        int currentWindowHandles = (await Driver.GetWindowHandlesAsync()).Count;

        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        Assert.That(await Driver.GetWindowHandlesAsync(), Has.Exactly(2).Items);

        await WaitForAsync(WindowWithName("result"), "Could not find window with name 'result'");
        await Driver.SwitchTo().WindowAsync("result");
        await Driver.CloseAsync();

        try
        {
            Assert.That(
                async () => await Driver.GetCurrentWindowHandleAsync(),
                Throws.TypeOf<NoSuchWindowException>());
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(current);
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldThrowNoSuchWindowExceptionOnAnyOperationIfAWindowIsClosed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();
        int currentWindowHandles = (await Driver.GetWindowHandlesAsync()).Count;

        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        Assert.That(await Driver.GetWindowHandlesAsync(), Has.Exactly(2).Items);

        await WaitForAsync(WindowWithName("result"), "Could not find window with name 'result'");
        await Driver.SwitchTo().WindowAsync("result");
        await Driver.CloseAsync();

        try
        {
            Assert.That(
                async () => await Driver.GetTitleAsync(),
                Throws.TypeOf<NoSuchWindowException>());

            Assert.That(
                async () => await Driver.FindElementAsync(By.TagName("body")),
                Throws.TypeOf<NoSuchWindowException>());
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(current);
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldThrowNoSuchWindowExceptionOnAnyElementOperationIfAWindowIsClosed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();
        int currentWindowHandles = (await Driver.GetWindowHandlesAsync()).Count;

        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        Assert.That(await Driver.GetWindowHandlesAsync(), Has.Exactly(2).Items);

        await WaitForAsync(WindowWithName("result"), "Could not find window with name 'result'");
        await Driver.SwitchTo().WindowAsync("result");
        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        await Driver.CloseAsync();

        try
        {
            Assert.That(
                async () => await body.GetTextAsync(),
                Throws.TypeOf<NoSuchWindowException>());
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(current);
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToIterateOverAllOpenWindows()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();
        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        await (await Driver.FindElementAsync(By.Name("windowTwo"))).ClickAsync();
        await WaitForAsync(WindowCountToBe(3), "Window count was not 3");

        ReadOnlyCollection<string> allWindowHandles = await Driver.GetWindowHandlesAsync();

        // There should be three windows. We should also see each of the window titles at least once.
        List<string> seenHandles = new List<string>();
        foreach (string handle in allWindowHandles)
        {
            Assert.That(seenHandles, Has.No.Member(handle));
            await Driver.SwitchTo().WindowAsync(handle);
            seenHandles.Add(handle);
        }

        Assert.That(allWindowHandles, Has.Exactly(3).Items);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ClickingOnAButtonThatClosesAnOpenWindowDoesNotCauseTheBrowserToHang()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        String currentHandle = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Name("windowThree"))).ClickAsync();

        // A window that is still loading can fail a search by name, so the switch is tried until it works.
        await WaitForAsync(WindowWithName("result"), TimeSpan.FromSeconds(30), "Could not find window with name 'result'");

        try
        {
            IWebElement closeElement = await WaitForAsync(async () => { return await Driver.FindElementAsync(By.Id("close")); }, "Could not find element with id 'close'");
            await closeElement.ClickAsync();
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(currentHandle);
            await Driver.FindElementAsync(By.Id("linkId"));
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task CanCallGetWindowHandlesAfterClosingAWindow()
    {
        bool isIEDriver = await TestUtilities.IsInternetExplorer(Driver);
        bool isIE6 = await TestUtilities.IsIE6(Driver);

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        String currentHandle = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Name("windowThree"))).ClickAsync();

        // A window that is still loading can fail a search by name, so the switch is tried until it works.
        await WaitForAsync(WindowWithName("result"), TimeSpan.FromSeconds(30), "Could not find window with name 'result'");

        try
        {
            IWebElement closeElement = await WaitForAsync(async () => { return await Driver.FindElementAsync(By.Id("close")); }, "Could not find element with id 'close'");
            await closeElement.ClickAsync();
            if (isIEDriver && !isIE6)
            {
                IAlert alert = await WaitForAsync<IAlert>(AlertToBePresent(), "No alert found");
                await alert.AcceptAsync();
            }
            ReadOnlyCollection<string> handles = await Driver.GetWindowHandlesAsync();
            // If we make it this far, we're all good.
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(currentHandle);
        }
    }

    [Test]
    public async Task CanObtainAWindowHandle()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        String currentHandle = await Driver.GetCurrentWindowHandleAsync();

        Assert.That(currentHandle, Is.Not.Null);
    }

    [Test]
    public async Task FailingToSwitchToAWindowLeavesTheCurrentWindowAsIs()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String current = await Driver.GetCurrentWindowHandleAsync();

        Assert.That(
            async () => await Driver.SwitchTo().WindowAsync("i will never exist"),
            Throws.TypeOf<NoSuchWindowException>(),
            "Should not be able to change to a non-existent window");

        String newHandle = await Driver.GetCurrentWindowHandleAsync();

        Assert.That(newHandle, Is.EqualTo(current));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task CanCloseWindowWhenMultipleWindowsAreOpen()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");

        ReadOnlyCollection<string> allWindowHandles = await Driver.GetWindowHandlesAsync();

        // There should be two windows. We should also see each of the window titles at least once.
        Assert.That(allWindowHandles, Has.Exactly(2).Items);
        string handle1 = allWindowHandles[1];
        await Driver.SwitchTo().WindowAsync(handle1);
        await Driver.CloseAsync();

        await WaitForAsync(WindowCountToBe(1), "Window count was not 1");

        allWindowHandles = await Driver.GetWindowHandlesAsync();
        Assert.That(allWindowHandles, Has.One.Items);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task CanCloseWindowAndSwitchBackToMainWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        ReadOnlyCollection<string> currentWindowHandles = await Driver.GetWindowHandlesAsync();
        string mainHandle = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");

        ReadOnlyCollection<string> allWindowHandles = await Driver.GetWindowHandlesAsync();

        // There should be two windows. We should also see each of the window titles at least once.
        Assert.That(allWindowHandles, Has.Exactly(2).Items);

        foreach (string handle in allWindowHandles)
        {
            if (handle != mainHandle)
            {
                await Driver.SwitchTo().WindowAsync(handle);
                await Driver.CloseAsync();
            }
        }

        await Driver.SwitchTo().WindowAsync(mainHandle);

        string newHandle = await Driver.GetCurrentWindowHandleAsync();
        Assert.That(newHandle, Is.EqualTo(mainHandle));

        Assert.That(await Driver.GetWindowHandlesAsync(), Has.One.Items);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task ClosingOnlyWindowShouldNotCauseTheBrowserToHang()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await Driver.CloseAsync();
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    public async Task ShouldFocusOnTheTopMostFrameAfterSwitchingToAWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("window_switching_tests/page_with_frame.html"));

        ReadOnlyCollection<string> currentWindowHandles = await Driver.GetWindowHandlesAsync();
        string mainWindow = await Driver.GetCurrentWindowHandleAsync();

        await (await Driver.FindElementAsync(By.Id("a-link-that-opens-a-new-window"))).ClickAsync();
        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");

        await Driver.SwitchTo().FrameAsync("myframe");

        await Driver.SwitchTo().WindowAsync("newWindow");
        await Driver.CloseAsync();
        await Driver.SwitchTo().WindowAsync(mainWindow);

        await Driver.FindElementAsync(By.Name("myframe"));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldGetBrowserHandles()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");

        string handle1, handle2;
        handle1 = await Driver.GetCurrentWindowHandleAsync();

        // A window that is still loading can fail a search by name, so the switch is tried until it works.
        await WaitForAsync(WindowWithName("result"), TimeSpan.FromSeconds(30), "Could not find window with name 'result'");
        handle2 = await Driver.GetCurrentWindowHandleAsync();

        ReadOnlyCollection<string> handles = await Driver.GetWindowHandlesAsync();

        // At least the two handles we want should be there.
        Assert.That(handles, Does.Contain(handle1), "Should have contained current handle");
        Assert.That(handles, Does.Contain(handle2), "Should have contained result handle");

        // Some (semi-)clean up..
        await Driver.SwitchTo().WindowAsync(handle2);
        await Driver.CloseAsync();
        await Driver.SwitchTo().WindowAsync(handle1);
        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CloseShouldCloseCurrentHandleOnly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync();

        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");

        string handle1, handle2;
        handle1 = await Driver.GetCurrentWindowHandleAsync();

        // A window that is still loading can fail a search by name, so the switch is tried until it works.
        await WaitForAsync(WindowWithName("result"), TimeSpan.FromSeconds(30), "Could not find window with name 'result'");
        handle2 = await Driver.GetCurrentWindowHandleAsync();

        await Driver.CloseAsync();

        SleepBecauseWindowsTakeTimeToOpen();

        ReadOnlyCollection<string> handles = await Driver.GetWindowHandlesAsync();

        Assert.That(handles, Has.No.Member(handle2), "Invalid handle still in handle list");
        Assert.That(handles, Contains.Item(handle1), "Valid handle not in handle list");
    }

    [Test]
    public async Task ShouldBeAbleToCreateANewWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string originalHandle = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        await WaitForAsync(WindowCountToBe(2), "Window count was not 2");
        string newWindowHandle = await Driver.GetCurrentWindowHandleAsync();
        await Driver.CloseAsync();
        await Driver.SwitchTo().WindowAsync(originalHandle);
        Assert.That(newWindowHandle, Is.Not.EqualTo(originalHandle));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldShowThePageOfTheWindowSwitchedTo()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string originalHandle = await Driver.GetCurrentWindowHandleAsync();
        await Driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        string newWindowHandle = await Driver.GetCurrentWindowHandleAsync();
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

            await Driver.SwitchTo().WindowAsync(originalHandle);

            // A page behind another tab is hidden, and its animation frames stop.
            await WaitForAsync(
                async () => (string)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.visibilityState;") == "visible",
                TimeSpan.FromSeconds(30),
                "The page of the window switched to was not visible");
        }
        finally
        {
            await Driver.SwitchTo().WindowAsync(newWindowHandle);
            await Driver.CloseAsync();
            await Driver.SwitchTo().WindowAsync(originalHandle);
        }
    }

    private void SleepBecauseWindowsTakeTimeToOpen()
    {
        try
        {
            Thread.Sleep(1000);
        }
        catch (Exception)
        {
            Assert.Fail("Interrupted");
        }
    }

    private Func<Task<bool>> WindowCountToBe(int desiredCount)
    {
        return async () =>
        {
            return (await Driver.GetWindowHandlesAsync()).Count == desiredCount;
        };
    }

    private Func<Task<bool>> WindowWithName(string name)
    {
        return async () =>
        {
            try
            {
                await Driver.SwitchTo().WindowAsync(name);
                return true;
            }
            catch (NoSuchWindowException)
            {
                return false;
            }
        };
    }

    private Func<Task<IAlert>> AlertToBePresent()
    {
        return async () =>
        {
            try
            {
                return await Driver.SwitchTo().AlertAsync();
            }
            catch (NoAlertPresentException)
            {
                return null;
            }
        };
    }
}
