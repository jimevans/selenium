// <copyright file="TypingTests.cs" company="Selenium Committers">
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

using System.Runtime.InteropServices;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class TypingTests : DriverTestFixture
{
    [Test]
    public async Task ShouldFireKeyPressEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("a");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        string text = await result.GetTextAsync();
        Assert.That(text, Does.Contain("press:"));
    }

    [Test]
    public async Task ShouldFireKeyDownEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("I");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        string text = await result.GetTextAsync();
        Assert.That(text, Does.Contain("down:"));
    }

    [Test]
    public async Task ShouldFireKeyUpEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("a");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        string text = await result.GetTextAsync();
        Assert.That(text, Does.Contain("up:"));
    }

    [Test]
    public async Task ShouldTypeLowerCaseLetters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("abc def");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("abc def"));
    }

    [Test]
    public async Task ShouldBeAbleToTypeCapitalLetters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("ABC DEF");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("ABC DEF"));
    }

    [Test]
    public async Task ShouldBeAbleToTypeQuoteMarks()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("\"");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("\""));
    }

    [Test]
    public async Task ShouldBeAbleToTypeTheAtCharacter()
    {
        // simon: I tend to use a US/UK or AUS keyboard layout with English
        // as my primary language. There are consistent reports that we're
        // not handling i18nised keyboards properly. This test exposes this
        // in a lightweight manner when my keyboard is set to the DE mapping
        // and we're using IE.

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("@");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("@"));
    }

    [Test]
    public async Task ShouldBeAbleToMixUpperAndLowerCaseLetters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("me@eXample.com");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("me@eXample.com"));
    }

    [Test]
    public async Task ArrowKeysShouldNotBePrintable()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync(Keys.ArrowLeft);

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToUseArrowKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement keyReporter = await Driver.FindElementAsync(By.Id("keyReporter"));
        await keyReporter.SendKeysAsync("Tet" + Keys.ArrowLeft + "s");

        Assert.That(await keyReporter.GetAttributeAsync("value"), Is.EqualTo("Test"));
    }

    [Test]
    public async Task WillSimulateAKeyUpWhenEnteringTextIntoInputElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyUp"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like cheese"));
    }

    [Test]
    public async Task WillSimulateAKeyDownWhenEnteringTextIntoInputElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyDown"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        // Because the key down gets the result before the input element is
        // filled, we're a letter short here
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like chees"));
    }

    [Test]
    public async Task WillSimulateAKeyPressWhenEnteringTextIntoInputElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyPress"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        // Because the key down gets the result before the input element is
        // filled, we're a letter short here
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like chees"));
    }

    [Test]
    public async Task WillSimulateAKeyUpWhenEnteringTextIntoTextAreas()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyUpArea"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like cheese"));
    }

    [Test]
    public async Task WillSimulateAKeyDownWhenEnteringTextIntoTextAreas()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyDownArea"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        // Because the key down gets the result before the input element is
        // filled, we're a letter short here
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like chees"));
    }

    [Test]
    public async Task WillSimulateAKeyPressWhenEnteringTextIntoTextAreas()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyPressArea"));
        await element.SendKeysAsync("I like cheese");

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        // Because the key down gets the result before the input element is
        // filled, we're a letter short here
        Assert.That(await result.GetTextAsync(), Is.EqualTo("I like chees"));
    }

    [Test]
    public async Task ShouldFireFocusKeyEventsInTheRightOrder()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("theworks"));

        await element.SendKeysAsync("a");
        Assert.That((await result.GetTextAsync()).Trim(), Is.EqualTo("focus keydown keypress keyup"));
    }

    [Test]
    public async Task ShouldReportKeyCodeOfArrowKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync(Keys.ArrowDown);
        await CheckRecordedKeySequence(result, 40);

        await element.SendKeysAsync(Keys.ArrowUp);
        await CheckRecordedKeySequence(result, 38);

        await element.SendKeysAsync(Keys.ArrowLeft);
        await CheckRecordedKeySequence(result, 37);

        await element.SendKeysAsync(Keys.ArrowRight);
        await CheckRecordedKeySequence(result, 39);

        // And leave no rubbish/printable keys in the "keyReporter"
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ShouldReportKeyCodeOfArrowKeysUpDownEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync(Keys.ArrowDown);
        string text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain("down: 40"));
        Assert.That(text, Does.Contain("up: 40"));

        await element.SendKeysAsync(Keys.ArrowUp);
        text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain("down: 38"));
        Assert.That(text, Does.Contain("up: 38"));

        await element.SendKeysAsync(Keys.ArrowLeft);
        text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain("down: 37"));
        Assert.That(text, Does.Contain("up: 37"));

        await element.SendKeysAsync(Keys.ArrowRight);
        text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain("down: 39"));
        Assert.That(text, Does.Contain("up: 39"));

        // And leave no rubbish/printable keys in the "keyReporter"
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task NumericNonShiftKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        string numericLineCharsNonShifted = "`1234567890-=[]\\;,.'/42";
        await element.SendKeysAsync(numericLineCharsNonShifted);

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(numericLineCharsNonShifted));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/646", OnlyOverClassicHttp = true)]
    public async Task NumericShiftKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        string numericShiftsEtc = "~!@#$%^&*()_+{}:\"<>?|END~";
        await element.SendKeysAsync(numericShiftsEtc);

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(numericShiftsEtc));
        string text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain(" up: 16"));
    }

    [Test]
    public async Task LowerCaseAlphaKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        String lowerAlphas = "abcdefghijklmnopqrstuvwxyz";
        await element.SendKeysAsync(lowerAlphas);

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(lowerAlphas));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/646", OnlyOverClassicHttp = true)]
    public async Task UppercaseAlphaKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        String upperAlphas = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        await element.SendKeysAsync(upperAlphas);

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(upperAlphas));
        string text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain(" up: 16"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/646", OnlyOverClassicHttp = true)]
    public async Task AllPrintableKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        String allPrintable =
            "!\"#$%&'()*+,-./0123456789:;<=>?@ ABCDEFGHIJKLMNO" +
            "PQRSTUVWXYZ [\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
        await element.SendKeysAsync(allPrintable);

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(allPrintable));
        string text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain(" up: 16"));
    }

    [Test]
    public async Task ArrowKeysAndPageUpAndDown()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("a" + Keys.Left + "b" + Keys.Right +
                         Keys.Up + Keys.Down + Keys.PageUp + Keys.PageDown + "1");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("ba1"));
    }

    [Test]
    public async Task HomeAndEndAndPageUpAndPageDownKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("abc" + HomeKey() + "0" + Keys.Left + Keys.Right +
                         Keys.PageUp + Keys.PageDown + EndKey() + "1" + HomeKey() +
                         "0" + Keys.PageUp + EndKey() + "111" + HomeKey() + "00");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("0000abc1111"));
    }

    [Test]
    public async Task DeleteAndBackspaceKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("abcdefghi");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcdefghi"));

        await element.SendKeysAsync(Keys.Left + Keys.Left + Keys.Delete);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcdefgi"));

        await element.SendKeysAsync(Keys.Left + Keys.Left + Keys.Backspace);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcdfgi"));
    }

    [Test]
    public async Task SpecialSpaceKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("abcd" + Keys.Space + "fgh" + Keys.Space + "ij");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcd fgh ij"));
    }

    [Test]
    public async Task NumberpadKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("abcd" + Keys.Multiply + Keys.Subtract + Keys.Add +
                         Keys.Decimal + Keys.Separator + Keys.NumberPad0 + Keys.NumberPad9 +
                         Keys.Add + Keys.Semicolon + Keys.Equal + Keys.Divide +
                         Keys.NumberPad3 + "abcd");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcd*-+.,09+;=/3abcd"));
    }

    [Test]
    public async Task FunctionKeys()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("FUNCTION" + Keys.F8 + "-KEYS" + Keys.F8);
        await element.SendKeysAsync("" + Keys.F8 + "-TOO" + Keys.F8);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("FUNCTION-KEYS-TOO"));
    }

    [Test]
    public async Task ShiftSelectionDeletes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("abcd efgh");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcd efgh"));

        //Could be chord problem
        await element.SendKeysAsync(Keys.Shift + Keys.Left + Keys.Left + Keys.Left);
        await element.SendKeysAsync(Keys.Delete);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abcd e"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/646", OnlyOverClassicHttp = true)]
    public async Task ChordControlHomeShiftEndDelete()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("!\"#$%&'()*+,-./0123456789:;<=>?@ ABCDEFG");

        await element.SendKeysAsync(HomeKey());
        await element.SendKeysAsync("" + Keys.Shift + EndKey() + Keys.Delete);

        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
        string text = (await result.GetTextAsync()).Trim();
        Assert.That(text, Does.Contain(" up: 16"));
    }

    [Test]
    public async Task ChordReverseShiftHomeSelectionDeletes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        await element.SendKeysAsync("done" + HomeKey());
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("done"));

        //Sending chords
        await element.SendKeysAsync("" + Keys.Shift + "ALL " + HomeKey());
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("ALL done"));

        await element.SendKeysAsync(Keys.Delete);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("done"), "done");

        await element.SendKeysAsync("" + EndKey() + Keys.Shift + HomeKey());
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("done"));
        // Note: trailing SHIFT up here
        string text = (await result.GetTextAsync()).Trim();

        await element.SendKeysAsync("" + Keys.Delete);
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ChordControlCutAndPaste()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        String paste = "!\"#$%&'()*+,-./0123456789:;<=>?@ ABCDEFG";
        await element.SendKeysAsync(paste);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(paste));

        //Chords
        await element.SendKeysAsync("" + HomeKey() + Keys.Shift + EndKey());

        await element.SendKeysAsync(PrimaryModifier() + "x");
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);

        await element.SendKeysAsync(PrimaryModifier() + "v");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(paste));

        await element.SendKeysAsync("" + Keys.Left + Keys.Left + Keys.Left +
                         Keys.Shift + EndKey());
        await element.SendKeysAsync(PrimaryModifier() + "x" + "v");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(paste));

        await element.SendKeysAsync(HomeKey());
        await element.SendKeysAsync(PrimaryModifier() + "v");
        await element.SendKeysAsync(PrimaryModifier() + "v" + "v");
        await element.SendKeysAsync(PrimaryModifier() + "v" + "v" + "v");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("EFGEFGEFGEFGEFGEFG" + paste));

        await element.SendKeysAsync("" + EndKey() + Keys.Shift + HomeKey() +
                         Keys.Null + Keys.Delete);
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ShouldTypeIntoInputElementsThatHaveNoTypeAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("no-type"));

        await element.SendKeysAsync("Should Say Cheese");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("Should Say Cheese"));
    }

    [Test]
    public async Task ShouldNotTypeIntoElementsThatPreventKeyDownEvents()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement silent = await Driver.FindElementAsync(By.Name("suppress"));

        await silent.SendKeysAsync("s");
        Assert.That(await silent.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task GenerateKeyPressEventEvenWhenElementPreventsDefault()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement silent = await Driver.FindElementAsync(By.Name("suppress"));
        IWebElement result = await Driver.FindElementAsync(By.Id("result"));

        await silent.SendKeysAsync("s");
        string text = await result.GetTextAsync();
    }

    [Test]
    public async Task ShouldBeAbleToTypeOnAnEmailInputField()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement email = await Driver.FindElementAsync(By.Id("email"));
        await email.SendKeysAsync("foobar");
        Assert.That(await email.GetAttributeAsync("value"), Is.EqualTo("foobar"));
    }

    [Test]
    public async Task ShouldBeAbleToTypeOnANumberInputField()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement numberElement = await Driver.FindElementAsync(By.Id("age"));
        await numberElement.SendKeysAsync("33");
        Assert.That(await numberElement.GetAttributeAsync("value"), Is.EqualTo("33"));
    }

    [Test]
    public async Task ShouldThrowIllegalArgumentException()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement email = await Driver.FindElementAsync(By.Id("age"));
        Assert.That(async () => await email.SendKeysAsync(null), Throws.InstanceOf<ArgumentNullException>());
    }

    [Test]
    public async Task CanSafelyTypeOnElementThatIsRemovedFromTheDomOnKeyPress()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("key_tests/remove_on_keypress.html"));

        IWebElement input = await Driver.FindElementAsync(By.Id("target"));
        IWebElement log = await Driver.FindElementAsync(By.Id("log"));

        Assert.That(await log.GetAttributeAsync("value"), Is.EqualTo(""));

        await input.SendKeysAsync("b");
        string expected = "keydown (target)\nkeyup (target)\nkeyup (body)";
        Assert.That(await GetValueText(log), Is.EqualTo(expected));

        await input.SendKeysAsync("a");

        // Some drivers (IE, Firefox) do not always generate the final keyup event since the element
        // is removed from the DOM in response to the keypress (note, this is a product of how events
        // are generated and does not match actual user behavior).
        expected += "\nkeydown (target)\na pressed; removing";
        Assert.That(await GetValueText(log), Is.EqualTo(expected).Or.EqualTo(expected + "\nkeyup (body)"));
    }

    [Test]
    public async Task CanClearNumberInputAfterTypingInvalidInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement input = await Driver.FindElementAsync(By.Id("age"));
        await input.SendKeysAsync("e");
        await input.ClearAsync();
        await input.SendKeysAsync("3");
        Assert.That(await input.GetAttributeAsync("value"), Is.EqualTo("3"));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [IgnoreBrowser(Browser.Firefox, "Browser does not automatically focus body element in frame", OnlyOverClassicHttp = true)]
    public async Task TypingIntoAnIFrameWithContentEditableOrDesignModeSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RichTextPage);

        await Driver.SwitchTo().FrameAsync("editFrame");
        IWebElement element = await Driver.SwitchTo().ActiveElementAsync();
        await element.SendKeysAsync("Fishy");

        await Driver.SwitchTo().DefaultContentAsync();
        IWebElement trusted = await Driver.FindElementAsync(By.Id("istrusted"));
        IWebElement id = await Driver.FindElementAsync(By.Id("tagId"));

        Assert.That(await trusted.GetTextAsync(), Is.EqualTo("[true]").Or.EqualTo("[n/a]").Or.EqualTo("[]"));
        Assert.That(await id.GetTextAsync(), Is.EqualTo("[frameHtml]").Or.EqualTo("[theBody]"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Browser does not automatically focus body element in frame")]
    public async Task NonPrintableCharactersShouldWorkWithContentEditableOrDesignModeSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RichTextPage);

        await Driver.SwitchTo().FrameAsync("editFrame");
        IWebElement element = await Driver.SwitchTo().ActiveElementAsync();

        //Chords
        await element.SendKeysAsync("Dishy" + Keys.Backspace + Keys.Left + Keys.Left);
        await element.SendKeysAsync(Keys.Left + Keys.Left + "F" + Keys.Delete + EndKey() + "ee!");

        Assert.That(await element.GetTextAsync(), Is.EqualTo("Fishee!"));
    }

    [Test]
    public async Task ShouldBeAbleToTypeIntoEmptyContentEditableElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement editable = await Driver.FindElementAsync(By.Id("content-editable"));

        await editable.ClearAsync();
        await editable.SendKeysAsync("cheese"); // requires focus on OS X

        Assert.That(await editable.GetTextAsync(), Is.EqualTo("cheese"));
    }

    [Test]
    // [IgnoreBrowser(Browser.Chrome, "Driver prepends text in contentEditable")]
    // [IgnoreBrowser(Browser.Edge, "Driver prepends text in contentEditable")]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2015")]
    public async Task ShouldBeAbleToTypeIntoContentEditableElementWithExistingValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement editable = await Driver.FindElementAsync(By.Id("content-editable"));

        string initialText = await editable.GetTextAsync();
        await editable.SendKeysAsync(", edited");

        Assert.That(await editable.GetTextAsync(), Is.EqualTo(initialText + ", edited"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Chrome, "Typing into rich text editors broken since 149", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Edge, "Typing into rich text editors broken since 149", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToTypeIntoTinyMCE()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("tinymce.html"));
        await Driver.SwitchTo().FrameAsync("mce_0_ifr");

        IWebElement editable = await Driver.FindElementAsync(By.Id("tinymce"));

        await editable.ClearAsync();
        await editable.SendKeysAsync("cheese"); // requires focus on OS X

        Assert.That(await editable.GetTextAsync(), Is.EqualTo("cheese"));
    }

    private async Task<string> GetValueText(IWebElement el)
    {
        // Standardize on \n and strip any trailing whitespace.
        return (await el.GetAttributeAsync("value")).Replace("\r\n", "\n").Trim();
    }

    private async Task CheckRecordedKeySequence(IWebElement element, int expectedKeyCode)
    {
        string withKeyPress = string.Format("down: {0} press: {0} up: {0}", expectedKeyCode);
        string withoutKeyPress = string.Format("down: {0} up: {0}", expectedKeyCode);
        Assert.That((await element.GetTextAsync()).Trim(), Is.AnyOf(withKeyPress, withoutKeyPress));
    }

    private string PrimaryModifier()
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? Keys.Command : Keys.Control;
    }

    private string HomeKey()
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? Keys.Up : Keys.Home;
    }

    private string EndKey()
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? Keys.Down : Keys.End;
    }

    [Test]
    public async Task CanTypeSingleNewLineCharacterIntoTextArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("emptyTextArea"));
        await element.SendKeysAsync("\n");
        await WaitForAsync(async () => await element.GetDomPropertyAsync("value") == "\n", "The text area did not get the new line");
    }

    [Test]
    public async Task CanTypeMultipleNewLineCharactersIntoTextArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("emptyTextArea"));
        await element.SendKeysAsync("\n\n\n");
        await WaitForAsync(async () => await element.GetDomPropertyAsync("value") == "\n\n\n", "The text area did not get the new lines");
    }
}
