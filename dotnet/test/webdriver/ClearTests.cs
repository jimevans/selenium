// <copyright file="ClearTests.cs" company="Selenium Committers">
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
public class ClearTests : DriverTestFixture
{
    [Test]
    public async Task WritableTextInputShouldClear()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("writableTextInput"));
        await element.ClearAsync();
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task TextInputShouldNotClearWhenDisabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("textInputNotEnabled"));
        Assert.That(await element.IsEnabledAsync(), Is.False);
        Assert.That(
            async () => await element.ClearAsync(),
            Throws.InstanceOf<InvalidElementStateException>());
    }

    [Test]
    public async Task TextInputShouldNotClearWhenReadOnly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("readOnlyTextInput"));
        Assert.That(
            async () => await element.ClearAsync(),
            Throws.InstanceOf<InvalidElementStateException>());
    }

    [Test]
    public async Task WritableTextAreaShouldClear()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("writableTextArea"));
        await element.ClearAsync();
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task TextAreaShouldNotClearWhenDisabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("textAreaNotEnabled"));
        Assert.That(async () => await element.ClearAsync(), Throws.InstanceOf<InvalidElementStateException>());
    }

    [Test]
    public async Task TextAreaShouldNotClearWhenReadOnly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("textAreaReadOnly"));
        Assert.That(
            async () => await element.ClearAsync(),
             Throws.InstanceOf<InvalidElementStateException>());
    }

    [Test]
    public async Task ContentEditableAreaShouldClear()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ReadOnlyPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("content-editable"));
        await element.ClearAsync();

        Assert.That(await element.GetTextAsync(), Is.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToClearNoTypeInput()
    {
        await ShouldBeAbleToClearInput(By.Name("no_type"), "input with no type");
    }

    [Test]
    public async Task ShouldBeAbleToClearNumberInput()
    {
        await ShouldBeAbleToClearInput(By.Name("number_input"), "42");
    }

    [Test]
    public async Task ShouldBeAbleToClearEmailInput()
    {
        await ShouldBeAbleToClearInput(By.Name("email_input"), "admin@localhost");
    }

    [Test]
    public async Task ShouldBeAbleToClearPasswordInput()
    {
        await ShouldBeAbleToClearInput(By.Name("password_input"), "qwerty");
    }

    [Test]
    public async Task ShouldBeAbleToClearSearchInput()
    {
        await ShouldBeAbleToClearInput(By.Name("search_input"), "search");
    }

    [Test]
    public async Task ShouldBeAbleToClearTelInput()
    {
        await ShouldBeAbleToClearInput(By.Name("tel_input"), "911");
    }

    [Test]
    public async Task ShouldBeAbleToClearTextInput()
    {
        await ShouldBeAbleToClearInput(By.Name("text_input"), "text input");
    }

    [Test]
    public async Task ShouldBeAbleToClearUrlInput()
    {
        await ShouldBeAbleToClearInput(By.Name("url_input"), "https://selenium.dev/");
    }

    [Test]
    public async Task ShouldBeAbleToClearRangeInput()
    {
        await ShouldBeAbleToClearInput(By.Name("range_input"), "42", "50");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Driver does not support clearing color elements")]
    public async Task ShouldBeAbleToClearColorInput()
    {
        await ShouldBeAbleToClearInput(By.Name("color_input"), "#00ffff", "#000000");
    }

    [Test]
    public async Task ShouldBeAbleToClearDateInput()
    {
        await ShouldBeAbleToClearInput(By.Name("date_input"), "2017-11-22");
    }

    [Test]
    public async Task ShouldBeAbleToClearDatetimeInput()
    {
        await ShouldBeAbleToClearInput(By.Name("datetime_input"), "2017-11-22T11:22");
    }

    [Test]
    public async Task ShouldBeAbleToClearDatetimeLocalInput()
    {
        await ShouldBeAbleToClearInput(By.Name("datetime_local_input"), "2017-11-22T11:22");
    }

    [Test]
    public async Task ShouldBeAbleToClearTimeInput()
    {
        await ShouldBeAbleToClearInput(By.Name("time_input"), "11:22");
    }

    [Test]
    public async Task ShouldBeAbleToClearMonthInput()
    {
        await ShouldBeAbleToClearInput(By.Name("month_input"), "2017-11");
    }

    [Test]
    public async Task ShouldBeAbleToClearWeekInput()
    {
        await ShouldBeAbleToClearInput(By.Name("week_input"), "2017-W47");
    }

    private async Task ShouldBeAbleToClearInput(By locator, string oldValue)
    {
        await ShouldBeAbleToClearInput(locator, oldValue, string.Empty);
    }

    private async Task ShouldBeAbleToClearInput(By locator, string oldValue, string clearedValue)
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("inputs.html"));
        IWebElement element = await Driver.FindElementAsync(locator);
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(oldValue));

        await element.ClearAsync();
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(clearedValue));
    }
}
