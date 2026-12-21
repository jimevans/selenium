// <copyright file="I18Tests.cs" company="Selenium Committers">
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
public class I18Tests : DriverTestFixture
{
    // The Hebrew word shalom (peace) encoded in order Shin (sh) Lamed (L) Vav (O) final-Mem (M).
    private readonly string shalom = "\u05E9\u05DC\u05D5\u05DD";

    // The Hebrew word tmunot (images) encoded in order Taf (t) Mem (m) Vav (u) Nun (n) Vav (o) Taf (t).
    private readonly string tmunot = "\u05EA\u05DE\u05D5\u05E0\u05D5\u05EA";

    // This is the Chinese link text
    private readonly string linkText = "\u4E2D\u56FD\u4E4B\u58F0";

    [Test]
    public async Task ShouldBeAbleToReadChinese()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ChinesePage);
        await (await Driver.FindElementAsync(By.LinkText(linkText))).ClickAsync();
    }

    [Test]
    public async Task ShouldBeAbleToEnterHebrewTextFromLeftToRight()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ChinesePage);
        IWebElement input = await Driver.FindElementAsync(By.Name("i18n"));

        await input.SendKeysAsync(shalom);

        Assert.That(await input.GetAttributeAsync("value"), Is.EqualTo(shalom));
    }

    [Test]
    public async Task ShouldBeAbleToEnterHebrewTextFromRightToLeft()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ChinesePage);
        IWebElement input = await Driver.FindElementAsync(By.Name("i18n"));

        await input.SendKeysAsync(tmunot);

        Assert.That(await input.GetAttributeAsync("value"), Is.EqualTo(tmunot));
    }

    [Test]
    [IgnoreBrowser(Browser.Edge, "EdgeDriver only supports characters in the BMP")]
    public async Task ShouldBeAbleToEnterSupplementaryCharacters()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            // IE: versions less thank 10 have issue 5069
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.ChinesePage);

        string input = string.Empty;
        input += char.ConvertFromUtf32(0x20000);
        input += char.ConvertFromUtf32(0x2070E);
        input += char.ConvertFromUtf32(0x2000B);
        input += char.ConvertFromUtf32(0x2A190);
        input += char.ConvertFromUtf32(0x2A6B2);

        IWebElement el = await Driver.FindElementAsync(By.Name("i18n"));
        await el.SendKeysAsync(input);

        Assert.That(await el.GetAttributeAsync("value"), Is.EqualTo(input));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task ShouldBeAbleToReturnTheTextInAPage()
    {
        string url = Urls.WhereIs("encoding");
        await Driver.Navigate().GoToUrlAsync(url);

        string text = await (await Driver.FindElementAsync(By.TagName("body"))).GetTextAsync();

        Assert.That(text, Is.EqualTo(shalom));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Not yet implemented")]
    [IgnoreBrowser(Browser.Chrome, "Not yet implemented")]
    [IgnoreBrowser(Browser.Edge, "Not yet implemented")]
    public async Task ShouldBeAbleToInputJapanese()
    {
        Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.Linux), "IME is supported on Linux only.");

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement input = await Driver.FindElementAsync(By.Id("working"));

        // This key activates the IBus input method for Japanese by default.
        await input.SendKeysAsync(Keys.ZenkakuHankaku);

        // The romaji for "Tokyo"; the space tells the input method to convert it.
        await input.SendKeysAsync("toukyou ");
        string elementValue = await input.GetDomPropertyAsync("value");
        await input.SendKeysAsync(Keys.ZenkakuHankaku);

        // Without an input method the romaji stays as it was typed.
        Assert.That(elementValue, Is.AnyOf("\u6771\u4EAC", Keys.ZenkakuHankaku + "toukyou ", "toukyou "));
    }
}
