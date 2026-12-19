// <copyright file="TargetLocatorTests.cs" company="Selenium Committers">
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
public class TargetLocatorTests : DriverTestFixture
{

    [Test]
    public async Task ShouldThrowExceptionAfterSwitchingToNonExistingFrameIndex()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesPage);

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync(10),
            Throws.TypeOf<NoSuchFrameException>());
    }

    [Test]
    public async Task ShouldThrowExceptionAfterSwitchingToNonExistingFrameName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesPage);

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync("æ©ñµøöíúüþ®éåä²doesnotexist"),
            Throws.TypeOf<NoSuchFrameException>());
    }

    [Test]
    public async Task ShouldThrowExceptionAfterSwitchingToNullFrameName()
    {
        string frameName = null;
        await Driver.Navigate().GoToUrlAsync(Urls.FramesPage);

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync(frameName),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public async Task ShouldSwitchToIframeByNameAndBackToDefaultContent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync("iframe1");
        IWebElement element = await Driver.FindElementAsync(By.Name("id-name1"));
        Assert.That(element, Is.Not.Null);

        await Driver.SwitchTo().DefaultContentAsync();
        element = await Driver.FindElementAsync(By.Id("iframe_page_heading"));
        Assert.That(element, Is.Not.Null);
    }

    [Test]
    public async Task ShouldSwitchToIframeByIndexAndBackToDefaultContent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(0);
        IWebElement element = await Driver.FindElementAsync(By.Name("id-name1"));
        Assert.That(element, Is.Not.Null);

        await Driver.SwitchTo().DefaultContentAsync();
        element = await Driver.FindElementAsync(By.Id("iframe_page_heading"));
        Assert.That(element, Is.Not.Null);
    }

    [Test]
    public async Task ShouldSwitchToFrameByNameAndBackToDefaultContent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesPage);

        await Driver.SwitchTo().FrameAsync("first");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("1"));

        await Driver.SwitchTo().DefaultContentAsync();

        // DefaultContent should not have the element in it.
        Assert.That(
            async () => await Driver.FindElementAsync(By.Id("pageNumber")),
            Throws.TypeOf<NoSuchElementException>());

        await Driver.SwitchTo().FrameAsync("second");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));

        await Driver.SwitchTo().DefaultContentAsync();

        // DefaultContent should not have the element in it.
        Assert.That(
            async () => await Driver.FindElementAsync(By.Id("pageNumber")),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldSwitchToFrameByIndexAndBackToDefaultContent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesPage);

        await Driver.SwitchTo().FrameAsync(0);
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("1"));

        await Driver.SwitchTo().DefaultContentAsync();

        // DefaultContent should not have the element in it.
        Assert.That(
            async () => await Driver.FindElementAsync(By.Id("pageNumber")),
            Throws.TypeOf<NoSuchElementException>());

        await Driver.SwitchTo().FrameAsync(1);
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));

        await Driver.SwitchTo().DefaultContentAsync();

        // DefaultContent should not have the element in it.
        Assert.That(
            async () => await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(),
            Throws.TypeOf<NoSuchElementException>());
    }

}
