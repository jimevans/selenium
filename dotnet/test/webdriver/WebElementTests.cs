// <copyright file="WebElementTests.cs" company="Selenium Committers">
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
public class WebElementTests : DriverTestFixture
{
    [Test]
    public async Task ElementShouldImplementWrapsDriver()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("containsSomeDiv"));
        Assert.That(parent, Is.InstanceOf<IWrapsDriver>());
    }

    [Test]
    public async Task ElementShouldReturnOriginDriver()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("containsSomeDiv"));
        Assert.That(((IWrapsDriver)parent).WrappedDriver, Is.EqualTo(Driver));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldToggleElementAndCheckIfElementIsSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement checkbox = await Driver.FindElementAsync(By.Id("checkbox1"));
        Assert.That(await checkbox.IsSelectedAsync(), Is.False);
        await checkbox.ClickAsync();
        Assert.That(await checkbox.IsSelectedAsync(), Is.True);
        await checkbox.ClickAsync();
        Assert.That(await checkbox.IsSelectedAsync(), Is.False);
    }

    [Test]
    public async Task ShouldThrowExceptionOnNonExistingElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Id("doesnotexist")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldGetElementName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement oneliner = await Driver.FindElementAsync(By.Id("oneline"));
        Assert.That(await oneliner.GetTagNameAsync(), Is.EqualTo("p").IgnoreCase);

    }

    [Test]
    public async Task ShouldGetElementText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement oneliner = await Driver.FindElementAsync(By.Id("oneline"));
        Assert.That(await oneliner.GetTextAsync(), Is.EqualTo("A single line of text"));

        IWebElement twoblocks = await Driver.FindElementAsync(By.Id("twoblocks"));
        Assert.That(await twoblocks.GetTextAsync(), Is.EqualTo("Some text" +
            Environment.NewLine +
            "Some more text"));

    }

    [Test]
    public async Task ShouldReturnWhetherElementIsDisplayed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement hidden = await Driver.FindElementAsync(By.Id("hidden"));
        Assert.That(await hidden.IsDisplayedAsync(), Is.False, "Element with ID 'hidden' should not be displayed");

        IWebElement none = await Driver.FindElementAsync(By.Id("none"));
        Assert.That(await none.IsDisplayedAsync(), Is.False, "Element with ID 'none' should not be displayed");

        IWebElement displayed = await Driver.FindElementAsync(By.Id("displayed"));
        Assert.That(await displayed.IsDisplayedAsync(), Is.True, "Element with ID 'displayed' should not be displayed");
    }

    [Test]
    public async Task ShouldClearElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement textbox = await Driver.FindElementAsync(By.Id("keyUp"));
        await textbox.SendKeysAsync("a@#$ç.ó");
        await textbox.ClearAsync();
        Assert.That(await textbox.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ShouldClearRenderedElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement textbox = await Driver.FindElementAsync(By.Id("keyUp"));
        await textbox.SendKeysAsync("a@#$ç.ó");
        await textbox.ClearAsync();
        Assert.That(await textbox.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ShouldSendKeysToElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement textbox = await Driver.FindElementAsync(By.Id("keyUp"));
        await textbox.SendKeysAsync("a@#$ç.ó");
        Assert.That(await textbox.GetAttributeAsync("value"), Is.EqualTo("a@#$ç.ó"));
    }

    [Test]
    public async Task ShouldSubmitElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement submit = await Driver.FindElementAsync(By.Id("submittingButton"));
        await submit.SubmitAsync();

        Assert.That(
            async () =>
                await WaitForAsync(
                    async () => (await Driver.GetUrlAsync()).StartsWith(Urls.ResultPage),
                    "We are not redirected to the resultPage after submitting web element"),
            Throws.Nothing);
    }

    [Test]
    public async Task ShouldClickLinkElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement changedDiv = await Driver.FindElementAsync(By.Id("dynamo"));
        IWebElement link = await Driver.FindElementAsync(By.LinkText("Update a div"));
        await link.ClickAsync();
        Assert.That(await changedDiv.GetTextAsync(), Is.EqualTo("Fish and chips!"));
    }

    [Test]
    public async Task ShouldGetAttributesFromElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement dynamo = await Driver.FindElementAsync(By.Id("dynamo"));
        IWebElement mousedown = await Driver.FindElementAsync(By.Id("mousedown"));
        Assert.That(await mousedown.GetAttributeAsync("id"), Is.EqualTo("mousedown"));
        Assert.That(await dynamo.GetAttributeAsync("id"), Is.EqualTo("dynamo"));

    }
}
