// <copyright file="TextHandlingTests.cs" company="Selenium Committers">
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

using System.Text.RegularExpressions;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class TextHandlingTests : DriverTestFixture
{
    private readonly string NewLine = Environment.NewLine;

    [Test]
    public async Task ShouldReturnTheTextContentOfASingleElementWithNoChildren()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string selectText = await (await Driver.FindElementAsync(By.Id("oneline"))).GetTextAsync();
        Assert.That(selectText, Is.EqualTo("A single line of text"));

        string getText = await (await Driver.FindElementAsync(By.Id("oneline"))).GetTextAsync();
        Assert.That(getText, Is.EqualTo("A single line of text"));
    }

    [Test]
    public async Task ShouldReturnTheEntireTextContentOfChildElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("multiline"))).GetTextAsync();

        Assert.That(text, Does.Contain("A div containing"));
        Assert.That(text, Does.Contain("More than one line of text"));
        Assert.That(text, Does.Contain("and block level elements"));
    }

    [Test]
    public async Task ShouldIgnoreScriptElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptEnhancedForm);
        IWebElement labelForUsername = await Driver.FindElementAsync(By.Id("labelforusername"));
        string text = await labelForUsername.GetTextAsync();

        Assert.That((await labelForUsername.FindElementsAsync(By.TagName("script"))).Count, Is.EqualTo(1));
        Assert.That(text, Does.Not.Contain("document.getElementById"));
        Assert.That(text, Is.EqualTo("Username:"));
    }

    [Test]
    public async Task ShouldRepresentABlockLevelElementAsANewline()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("multiline"))).GetTextAsync();

        Assert.That(text, Does.StartWith("A div containing" + NewLine));
        Assert.That(text, Does.Contain("More than one line of text" + NewLine));
        Assert.That(text, Does.EndWith("and block level elements"));
    }

    [Test]
    public async Task ShouldCollapseMultipleWhitespaceCharactersIntoASingleSpace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("lotsofspaces"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("This line has lots of spaces."));
    }

    [Test]
    public async Task ShouldTrimText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("multiline"))).GetTextAsync();

        Assert.That(text, Does.StartWith("A div containing"));
        Assert.That(text, Does.EndWith("block level elements"));
    }

    [Test]
    public async Task ShouldConvertANonBreakingSpaceIntoANormalSpaceCharacter()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("nbsp"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("This line has a non-breaking space"));
    }

    [Test]
    public async Task ShouldNotCollapseANonBreakingSpaces()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("nbspandspaces"));
        string text = await element.GetTextAsync();

        Assert.That(text, Is.EqualTo("This line has a   non-breaking space and spaces"));
    }

    [Test]
    public async Task ShouldNotTrimNonBreakingSpacesAtTheEndOfALineInTheMiddleOfText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("multilinenbsp"));
        string text = await element.GetTextAsync();
        string expectedStart = "These lines  " + NewLine;
        Assert.That(text, Does.StartWith(expectedStart));
    }

    [Test]
    public async Task ShouldNotTrimNonBreakingSpacesAtTheStartOfALineInTheMiddleOfText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("multilinenbsp"));
        string text = await element.GetTextAsync();
        string expectedContent = NewLine + "  have";
        Assert.That(text, Does.Contain(expectedContent));
    }

    [Test]
    public async Task ShouldNotTrimTrailingNonBreakingSpacesInMultilineText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("multilinenbsp"));
        string text = await element.GetTextAsync();
        string expectedEnd = "trailing NBSPs  ";
        Assert.That(text, Does.EndWith(expectedEnd));
    }

    [Test]
    public async Task HavingInlineElementsShouldNotAffectHowTextIsReturned()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("inline"))).GetTextAsync();
        Assert.That(text, Is.EqualTo("This line has text within elements that are meant to be displayed inline"));
    }

    [Test]
    public async Task ShouldReturnTheEntireTextOfInlineElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("span"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("An inline element"));
    }

    [Test]
    public async Task ShouldRetainTheFormatingOfTextWithinAPreElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("preformatted"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("   This section has a preformatted" + NewLine +
            "    text block    " + NewLine +
            "  split in four lines" + NewLine +
            "         "));
    }

    [Test]
    public async Task ShouldRetainTheFormatingOfTextWithinAPreElementThatIsWithinARegularBlock()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        string text = await (await Driver.FindElementAsync(By.Id("div-with-pre"))).GetTextAsync();
        Assert.That(text, Is.EqualTo("before pre" + NewLine +
            "   This section has a preformatted" + NewLine +
            "    text block    " + NewLine +
            "  split in four lines" + NewLine +
            "         " + NewLine +
            "after pre"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox is doubling the new lines")]
    public async Task ShouldBeAbleToSetMoreThanOneLineOfTextInATextArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement textarea = await Driver.FindElementAsync(By.Id("withText"));
        await textarea.ClearAsync();
        string expectedText = "I like cheese" + NewLine + NewLine + "It's really nice";
        await textarea.SendKeysAsync(expectedText);

        string seenText = await textarea.GetAttributeAsync("value");
        Assert.That(seenText, Is.EqualTo(expectedText));
    }

    [Test]
    public async Task ShouldBeAbleToEnterDatesAfterFillingInOtherValuesFirst()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement input = await Driver.FindElementAsync(By.Id("working"));
        string expectedValue = "10/03/2007 to 30/07/1993";
        await input.SendKeysAsync(expectedValue);
        string seenValue = await input.GetAttributeAsync("value");

        Assert.That(expectedValue, Is.EqualTo(seenValue));
    }

    [Test]
    public async Task ShouldReturnEmptyStringWhenTextIsOnlySpaces()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        string text = await (await Driver.FindElementAsync(By.Id("spaces"))).GetTextAsync();
        Assert.That(text, Is.Empty);
    }

    [Test]
    public async Task ShouldReturnEmptyStringWhenTextIsEmpty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        string text = await (await Driver.FindElementAsync(By.Id("empty"))).GetTextAsync();
        Assert.That(text, Is.Empty);
    }

    [Test]
    public async Task ShouldReturnEmptyStringWhenTagIsSelfClosing()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlFormPage);

        string text = await (await Driver.FindElementAsync(By.Id("self-closed"))).GetTextAsync();
        Assert.That(text, Is.Empty);
    }

    [Test]
    public async Task ShouldNotTrimSpacesWhenLineWraps()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string text = await (await Driver.FindElementAsync(By.XPath("//table/tbody/tr[1]/td[1]"))).GetTextAsync();
        Assert.That(text, Is.EqualTo("beforeSpace afterSpace"));
    }

    [Test]
    public async Task ShouldHandleSiblingBlockLevelElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string text = await (await Driver.FindElementAsync(By.Id("twoblocks"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("Some text" + NewLine + "Some more text"));
    }

    [Test]
    public async Task ShouldHandleNestedBlockLevelElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string text = await (await Driver.FindElementAsync(By.Id("nestedblocks"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("Cheese" + NewLine + "Some text" + NewLine + "Some more text" + NewLine
                            + "and also" + NewLine + "Brie"));
    }

    [Test]
    public async Task ShouldHandleWhitespaceInInlineElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string text = await (await Driver.FindElementAsync(By.Id("inlinespan"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("line has text"));
    }

    [Test]
    public async Task ReadALargeAmountOfData()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        string source = (await Driver.GetPageSourceAsync()).Trim().ToLower();

        Assert.That(source, Does.EndWith("</html>"));
    }

    [Test]
    public async Task GetTextWithLineBreakForInlineElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement label = await Driver.FindElementAsync(By.Id("label1"));
        string labelText = await label.GetTextAsync();

        Assert.That(new Regex("foo[\\n\\r]+bar").IsMatch(labelText), "Label text '" + labelText + "' did not match regular expression 'foo[\\n\\r]+bar'");
    }

    [Test]
    public async Task ShouldOnlyIncludeVisibleText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        string empty = await (await Driver.FindElementAsync(By.Id("suppressedParagraph"))).GetTextAsync();
        string explicitText = await (await Driver.FindElementAsync(By.Id("outer"))).GetTextAsync();

        Assert.That(empty, Is.Empty);
        Assert.That(explicitText, Is.EqualTo("sub-element that is explicitly visible"));
    }

    [Test]
    public async Task ShouldGetTextFromTableCells()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.Tables);

        IWebElement tr = await Driver.FindElementAsync(By.Id("hidden_text"));
        String text = await tr.GetTextAsync();

        Assert.That(text, Does.Contain("some text"));
        Assert.That(text, Does.Not.Contain("some more text"));
    }

    [Test]
    public async Task TextOfAnInputFieldShouldBeEmpty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement input = await Driver.FindElementAsync(By.Id("inputWithText"));
        Assert.That(await input.GetTextAsync(), Is.Empty);
    }

    [Test]
    public async Task TextOfATextAreaShouldBeEqualToItsDefaultText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement area = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await area.GetTextAsync(), Is.EqualTo("Example text"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Fails on IE")]
    public async Task TextOfATextAreaShouldBeEqualToItsDefaultTextEvenAfterTyping()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement area = await Driver.FindElementAsync(By.Id("withText"));
        string oldText = await area.GetTextAsync();
        await area.SendKeysAsync("New Text");
        Assert.That(await area.GetTextAsync(), Is.EqualTo(oldText));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Fails on IE")]
    public async Task TextOfATextAreaShouldBeEqualToItsDefaultTextEvenAfterChangingTheValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement area = await Driver.FindElementAsync(By.Id("withText"));
        string oldText = await area.GetAttributeAsync("value");
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].value = arguments[1]", area, "New Text");
        Assert.That(await area.GetTextAsync(), Is.EqualTo(oldText));
    }

    [Test]
    public async Task ShouldGetTextWhichIsAValidJSONObject()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("simpleJsonText"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("{a=\"b\", c=1, d=true}"));
        //assertEquals("{a=\"b\", \"c\"=d, e=true, f=\\123\\\\g\\\\\"\"\"\\\'}", element.getText());
    }

    [Test]
    public async Task ShouldGetTextWhichIsAValidComplexJSONObject()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("complexJsonText"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("{a=\"\\\\b\\\\\\\"\'\\\'\"}"));
    }

    [Test]
    [IgnoreBrowser(Browser.All, "Hidden LTR Unicode marks are currently returned by WebDriver but shouldn't, issue 4473")]
    public async Task ShouldNotReturnLtrMarks()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("utf8/unicode_ltr.html"));
        IWebElement element = await (await Driver.FindElementAsync(By.Id("EH"))).FindElementAsync(By.TagName("nobr"));
        string text = await element.GetTextAsync();
        String expected = "Some notes";
        Assert.That((int)text[0], Is.Not.EqualTo(8206), "RTL mark should not be present");
        // Note: If this assertion fails but the content of the strings *looks* the same
        // it may be because of hidden unicode LTR character being included in the string.
        // That's the reason for the previous assert.
        Assert.That(await element.GetTextAsync(), Is.EqualTo(expected));
    }

    [Test]
    [IgnoreBrowser(Browser.All, "Not all unicode whitespace characters are trimmed, issue 6072")]
    public async Task ShouldTrimTextWithMultiByteWhitespaces()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        String text = await (await Driver.FindElementAsync(By.Id("trimmedSpace"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("test"));
    }

    [Test]
    [IgnoreTarget("net48", "Cannot create inline page with UrlBuilder")]
    public async Task CanHandleTextThatLooksLikeANumber()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(
            new InlinePage().WithBody("<div id='point'>12.345</div>",
                                      "<div id='comma'>12,345</div>",
                                      "<div id='space'>12 345</div>")));

        Assert.That(await (await Driver.FindElementAsync(By.Id("point"))).GetTextAsync(), Is.EqualTo("12.345"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("comma"))).GetTextAsync(), Is.EqualTo("12,345"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("space"))).GetTextAsync(), Is.EqualTo("12 345"));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "getText does not normalize spaces")]
    public async Task CanHandleTextTransformProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("capitalized"))).GetTextAsync(), Is.EqualTo("Hello, World! Bla-Bla-BLA").Or.EqualTo("Hello, World! Bla-bla-BLA"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("lowercased"))).GetTextAsync(), Is.EqualTo("hello, world! bla-bla-bla"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("uppercased"))).GetTextAsync(), Is.EqualTo("HELLO, WORLD! BLA-BLA-BLA"));
    }
}
