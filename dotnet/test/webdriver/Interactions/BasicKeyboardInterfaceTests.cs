// <copyright file="BasicKeyboardInterfaceTests.cs" company="Selenium Committers">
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
using System.Runtime.InteropServices;
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

[TestFixture]
public class BasicKeyboardInterfaceTests : DriverTestFixture
{
    [SetUp]
    public async Task Setup()
    {
        //new Actions(driver).SendKeys(Keys.Null).Perform();
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
    }

    [TearDown]
    public async Task ReleaseModifierKeys()
    {
        //new Actions(driver).SendKeys(Keys.Null).Perform();
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
    }

    [Test]
    public void ShouldSetActiveKeyboard()
    {
        Actions actionProvider = new Actions(Driver);
        actionProvider.SetActiveKeyboard("test keyboard");

        KeyInputDevice device = actionProvider.GetActiveKeyboard();

        Assert.That(device.DeviceName, Is.EqualTo("test keyboard"));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowBasicKeyboardInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));

        // Scroll the element into view before attempting any actions on it.
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].scrollIntoView();", keyReporter);

        Actions actionProvider = new Actions(Driver);
        IAction sendLowercase = actionProvider.SendKeys(keyReporter, "abc def").Build();

        await sendLowercase.PerformAsync();

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("abc def"));

    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowSendingKeyDownOnly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keysEventInput = await Driver.FindElementAsync(By.Id("theworks"));

        // Scroll the element into view before attempting any actions on it.
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].scrollIntoView();", keysEventInput);

        Actions actionProvider = new Actions(Driver);

        IAction pressShift = actionProvider.KeyDown(keysEventInput, Keys.Shift).Build();
        await pressShift.PerformAsync();

        IWebElement keyLoggingElement = await Driver.FindElementAsync(By.Id("result"));
        string logText = await keyLoggingElement.GetTextAsync();

        IAction releaseShift = actionProvider.KeyDown(keysEventInput, Keys.Shift).Build();
        await releaseShift.PerformAsync();

        Assert.That(logText, Does.EndWith("keydown"));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowSendingKeyUp()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement keysEventInput = await Driver.FindElementAsync(By.Id("theworks"));

        // Scroll the element into view before attempting any actions on it.
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].scrollIntoView();", keysEventInput);

        IAction pressShift = new Actions(Driver).KeyDown(keysEventInput, Keys.Shift).Build();
        await pressShift.PerformAsync();

        IWebElement keyLoggingElement = await Driver.FindElementAsync(By.Id("result"));

        string eventsText = await keyLoggingElement.GetTextAsync();
        Assert.That(await keyLoggingElement.GetTextAsync(), Does.EndWith("keydown"));

        IAction releaseShift = new Actions(Driver).KeyUp(keysEventInput, Keys.Shift).Build();

        await releaseShift.PerformAsync();

        eventsText = await keyLoggingElement.GetTextAsync();
        Assert.That(await keyLoggingElement.GetTextAsync(), Does.EndWith("keyup"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Keypress and Keyup are getting switched")]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowSendingKeysWithShiftPressed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keysEventInput = await Driver.FindElementAsync(By.Id("theworks"));

        await keysEventInput.ClickAsync();

        IAction pressShift = new Actions(Driver).KeyDown(Keys.Shift).Build();
        await pressShift.PerformAsync();

        IAction sendLowercase = new Actions(Driver).SendKeys("ab").Build();
        await sendLowercase.PerformAsync();

        IAction releaseShift = new Actions(Driver).KeyUp(Keys.Shift).Build();
        await releaseShift.PerformAsync();

        await AssertThatFormEventsFiredAreExactly("focus keydown keydown keypress keyup keydown keypress keyup keyup");

        Assert.That(await keysEventInput.GetAttributeAsync("value"), Is.EqualTo("AB"));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowSendingKeysToActiveElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.BodyTypingPage);

        Actions actionProvider = new Actions(Driver);
        IAction someKeys = actionProvider.SendKeys("ab").Build();
        await someKeys.PerformAsync();

        await AssertThatBodyEventsFiredAreExactly("keypress keypress");
        IWebElement formLoggingElement = await Driver.FindElementAsync(By.Id("result"));
        await AssertThatFormEventsFiredAreExactly(string.Empty);
    }

    [Test]
    public async Task ThrowsIllegalArgumentExceptionWithNullKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        Assert.That(async () => await (await Driver.FindElementAsync(By.Id("keyReporter"))).SendKeysAsync(null), Throws.InstanceOf<ArgumentNullException>());
    }

    [Test]
    public async Task CanGenerateKeyboardShortcuts()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("keyboard_shortcut.html"));

        IWebElement body = await Driver.FindElementAsync(By.XPath("//body"));
        await AssertBackgroundColor(body, Color.White);

        await new Actions(Driver).KeyDown(Keys.Shift).SendKeys("1").KeyUp(Keys.Shift).PerformAsync();
        await AssertBackgroundColor(body, Color.Green);

        await new Actions(Driver).KeyDown(Keys.Alt).SendKeys("1").KeyUp(Keys.Alt).PerformAsync();
        await AssertBackgroundColor(body, Color.LightBlue);

        await new Actions(Driver)
            .KeyDown(Keys.Shift).KeyDown(Keys.Alt)
            .SendKeys("1")
            .KeyUp(Keys.Shift).KeyUp(Keys.Alt).PerformAsync();
        await AssertBackgroundColor(body, Color.Silver);
    }

    [Test]
    public async Task SelectionSelectBySymbol()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("single_text_input.html"));

        IWebElement input = await Driver.FindElementAsync(By.Id("textInput"));

        await new Actions(Driver).Click(input).SendKeys("abc def").PerformAsync();

        await WaitForAsync(async () => await input.GetAttributeAsync("value") == "abc def", "did not send initial keys");

        if (!await TestUtilities.IsInternetExplorer(Driver))
        {
            // When using drivers other than the IE, the click in
            // the below action sequence may fall inside the double-
            // click threshold (the IE driver has guards to prevent
            // inadvertent double-clicks with multiple actions calls),
            // so we call the "release actions" end point before
            // doing the second action.
            if (Driver is IActionExecutor executor)
            {
                await executor.ResetInputStateAsync();
            }
        }

        await new Actions(Driver).Click(input)
            .KeyDown(Keys.Shift)
            .SendKeys(Keys.Left)
            .SendKeys(Keys.Left)
            .KeyUp(Keys.Shift)
            .SendKeys(Keys.Delete).PerformAsync();

        Assert.That(await input.GetAttributeAsync("value"), Is.EqualTo("abc d"));
    }

    [Test]
    public async Task SelectionSelectByWord()
    {
        string controlModifier = Keys.Control;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            controlModifier = Keys.Alt;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("single_text_input.html"));

        IWebElement input = await Driver.FindElementAsync(By.Id("textInput"));

        await new Actions(Driver).Click(input).SendKeys("abc def").PerformAsync();

        await WaitForAsync(async () => await input.GetAttributeAsync("value") == "abc def", "did not send initial keys");

        if (!await TestUtilities.IsInternetExplorer(Driver))
        {
            // When using drivers other than the IE, the click in
            // the below action sequence may fall inside the double-
            // click threshold (the IE driver has guards to prevent
            // inadvertent double-clicks with multiple actions calls),
            // so we call the "release actions" end point before
            // doing the second action.
            if (Driver is IActionExecutor executor)
            {
                await executor.ResetInputStateAsync();
            }
        }

        await new Actions(Driver).Click(input)
            .KeyDown(Keys.Shift)
            .KeyDown(controlModifier)
            .SendKeys(Keys.Left)
            .KeyUp(controlModifier)
            .KeyUp(Keys.Shift)
            .SendKeys(Keys.Delete).PerformAsync();

        await WaitForAsync(async () => await input.GetAttributeAsync("value") == "abc ", "did not send editing keys");
    }

    [Test]
    public async Task SelectionSelectAll()
    {
        string controlModifier = Keys.Control;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            controlModifier = Keys.Command;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("single_text_input.html"));

        IWebElement input = await Driver.FindElementAsync(By.Id("textInput"));

        await new Actions(Driver).Click(input).SendKeys("abc def").PerformAsync();

        await WaitForAsync(async () => await input.GetAttributeAsync("value") == "abc def", "did not send initial keys");

        await new Actions(Driver).Click(input)
            .KeyDown(controlModifier)
            .SendKeys("a")
            .KeyUp(controlModifier)
            .SendKeys(Keys.Delete).PerformAsync();

        Assert.That(await input.GetAttributeAsync("value"), Is.EqualTo(string.Empty));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowSendingKeysWithLeftShiftPressed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keysEventInput = await Driver.FindElementAsync(By.Id("theworks"));

        await keysEventInput.ClickAsync();

        IAction pressShift = new Actions(Driver).KeyDown(Keys.LeftShift).Build();
        await pressShift.PerformAsync();

        IAction sendLowercase = new Actions(Driver).SendKeys("ab").Build();
        await sendLowercase.PerformAsync();

        IAction releaseShift = new Actions(Driver).KeyUp(Keys.LeftShift).Build();
        await releaseShift.PerformAsync();

        await AssertThatFormEventsFiredAreExactly("focus keydown keydown keypress keyup keydown keypress keyup keyup");

        Assert.That(await keysEventInput.GetAttributeAsync("value"), Is.EqualTo("AB"));
    }

    private async Task AssertThatFormEventsFiredAreExactly(string message, string expected)
    {
        Assert.That((await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync()).Trim(), Is.EqualTo(expected), message);
    }

    private async Task AssertThatFormEventsFiredAreExactly(string expected)
    {
        await AssertThatFormEventsFiredAreExactly(string.Empty, expected);
    }

    private async Task AssertThatBodyEventsFiredAreExactly(string expected)
    {
        Assert.That((await (await Driver.FindElementAsync(By.Id("body_result"))).GetTextAsync()).Trim(), Is.EqualTo(expected));
    }

    private Func<Task<bool>> BackgroundColorToChangeFrom(IWebElement element, Color currentColor)
    {
        return async () =>
        {
            string hexValue = string.Format("#{0:x2}{1:x2}{2:x2}", currentColor.R, currentColor.G, currentColor.B);
            string rgbValue = string.Format("rgb({0}, {1}, {2})", currentColor.R, currentColor.G, currentColor.B);
            string rgbaValue = string.Format("rgba({0}, {1}, {2}, 1)", currentColor.R, currentColor.G, currentColor.B);
            string actual = await element.GetCssValueAsync("background-color");
            return actual != hexValue && actual != rgbValue && actual != rgbaValue;
        };
    }

    private async Task AssertBackgroundColor(IWebElement el, Color expected)
    {
        string hexValue = string.Format("#{0:x2}{1:x2}{2:x2}", expected.R, expected.G, expected.B);
        string rgbValue = string.Format("rgb({0}, {1}, {2})", expected.R, expected.G, expected.B);
        string rgbaValue = string.Format("rgba({0}, {1}, {2}, 1)", expected.R, expected.G, expected.B);
        string actual = await el.GetCssValueAsync("background-color");
        Assert.That(actual, Is.EqualTo(hexValue).Or.EqualTo(rgbValue).Or.EqualTo(rgbaValue));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ShouldAllowBasicKeyboardInputOnActiveElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.ClickAsync();

        await new Actions(Driver).SendKeys("abc def").Build().PerformAsync();

        await WaitForAsync(async () => await keyReporter.GetDomPropertyAsync("value") == "abc def", "The keys did not reach the active element");
    }

    [Test]
    public async Task ShouldMoveTheCaretWithTheLeftArrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("single_text_input.html"));
        IWebElement textInput = await Driver.FindElementAsync(By.Id("textInput"));

        await textInput.SendKeysAsync("bfmtv.frest");
        for (int i = 0; i < 3; i++)
        {
            await textInput.SendKeysAsync(Keys.Left);
        }

        await textInput.SendKeysAsync(Keys.Space);

        Assert.That(await textInput.GetDomPropertyAsync("value"), Is.EqualTo("bfmtv.fr est"));
    }
}
