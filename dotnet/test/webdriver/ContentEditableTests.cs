// <copyright file="ContentEditableTests.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ContentEditableTests : DriverTestFixture
{
    [TearDown]
    public async Task SwitchToDefaultContent()
    {
        await Driver.SwitchTo().DefaultContentAsync();
    }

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

        // Chrome does not set a trusted flag.
        Assert.That(await trusted.GetTextAsync(), Is.AnyOf("[true]", "[n/a]", "[]"));
        Assert.That(await id.GetTextAsync(), Is.AnyOf("[frameHtml]", "[theBody]"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Browser does not automatically focus body element in frame")]
    [IgnoreBrowser(Browser.Safari, "Non-printable characters do not navigate within element")]
    public async Task NonPrintableCharactersShouldWorkWithContentEditableOrDesignModeSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RichTextPage);

        await Driver.SwitchTo().FrameAsync("editFrame");
        IWebElement element = await Driver.SwitchTo().ActiveElementAsync();
        await element.SendKeysAsync("Dishy" + Keys.Backspace + Keys.Left + Keys.Left);
        await element.SendKeysAsync(Keys.Left + Keys.Left + "F" + Keys.Delete + Keys.End + "ee!");

        Assert.That(await element.GetTextAsync(), Is.EqualTo("Fishee!"));
    }

    [Test]
    public async Task ShouldBeAbleToTypeIntoEmptyContentEditableElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement editable = await Driver.FindElementAsync(By.Id("content-editable-blank"));

        await editable.SendKeysAsync("cheese");

        Assert.That(await editable.GetTextAsync(), Is.EqualTo("cheese"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Driver prepends text in contentEditable areas")]
    [IgnoreBrowser(Browser.Safari, "Driver prepends text to contentEditable areas")]
    public async Task ShouldBeAbleToTypeIntoContentEditableElementWithExistingValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement editable = await Driver.FindElementAsync(By.Id("content-editable"));

        String initialText = await editable.GetTextAsync();
        await editable.SendKeysAsync(", edited");

        Assert.That(await editable.GetTextAsync(), Is.EqualTo(initialText + ", edited"));
    }

    [Test]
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

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Typing into rich text editors broken since 149", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Edge, "Typing into rich text editors broken since 149", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Firefox, "Driver prepends text in contentEditable areas")]
    [IgnoreBrowser(Browser.IE, "Prepends text")]
    [IgnoreBrowser(Browser.Safari, "Driver prepends text to contentEditable areas")]
    public async Task ShouldAppendToTinyMCE()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("tinymce.html"));
        await Driver.SwitchTo().FrameAsync("mce_0_ifr");

        IWebElement editable = await Driver.FindElementAsync(By.Id("tinymce"));

        await editable.SendKeysAsync(" and cheese"); // requires focus on OS X
        await WaitForAsync(async () => await editable.GetTextAsync() != "Initial content", "Text remained the original text");

        Assert.That(await editable.GetTextAsync(), Is.EqualTo("Initial content and cheese"));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Driver prepends text to contentEditable areas")]
    public async Task AppendsTextToEndOfContentEditableWithMultipleTextNodes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("content-editable.html"));
        IWebElement input = await Driver.FindElementAsync(By.Id("editable"));
        await input.SendKeysAsync(", world!");
        await WaitForAsync(async () => await input.GetTextAsync() != "Why hello", "Text remained the original text");
        Assert.That(await input.GetTextAsync(), Is.EqualTo("Why hello, world!"));
    }
}
