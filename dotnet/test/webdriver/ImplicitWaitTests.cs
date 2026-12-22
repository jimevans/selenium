// <copyright file="ImplicitWaitTests.cs" company="Selenium Committers">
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
using System.Diagnostics;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ImplicitWaitTests : DriverTestFixture
{
    [TearDown]
    public async Task ResetImplicitWaitTimeout()
    {
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(0));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task ShouldSetAndGetImplicitWaitTimeout()
    {
        Assert.That(await Driver.Manage().Timeouts().GetImplicitWaitAsync(), Is.EqualTo(TimeSpan.Zero));

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(3000));

        Assert.That(await Driver.Manage().Timeouts().GetImplicitWaitAsync(), Is.EqualTo(TimeSpan.FromMilliseconds(3000)));
    }

    [Test]
    public async Task ShouldImplicitlyWaitForASingleElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);
        IWebElement add = await Driver.FindElementAsync(By.Id("adder"));

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(3000));

        await add.ClickAsync();
        await Driver.FindElementAsync(By.Id("box0"));  // All is well if this doesn't throw.
    }

    [Test]
    public async Task ShouldStillFailToFindAnElementWhenImplicitWaitsAreEnabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(500));
        Assert.That(async () => await Driver.FindElementAsync(By.Id("box0")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    [NeedsFreshDriver]
    public async Task ShouldReturnAfterFirstAttemptToFindOneAfterDisablingImplicitWaits()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(3000));
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(0));
        Assert.That(async () => await Driver.FindElementAsync(By.Id("box0")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    [NeedsFreshDriver]
    public async Task ShouldImplicitlyWaitUntilAtLeastOneElementIsFoundWhenSearchingForMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);
        IWebElement add = await Driver.FindElementAsync(By.Id("adder"));

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(2000));
        await add.ClickAsync();
        await add.ClickAsync();

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("redbox"));
        Assert.That(elements, Has.Count.GreaterThanOrEqualTo(1));
    }

    [Test]
    [NeedsFreshDriver]
    public async Task ShouldStillFailToFindElementsWhenImplicitWaitsAreEnabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(500));
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("redbox"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task ShouldStillFailToFindElementsByIdWhenImplicitWaitsAreEnabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);

        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(500));
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("redbox"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    [NeedsFreshDriver]
    public async Task ShouldReturnAfterFirstAttemptToFindManyAfterDisablingImplicitWaits()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);
        IWebElement add = await Driver.FindElementAsync(By.Id("adder"));
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(1100));
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(0));
        await add.ClickAsync();
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("redbox"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Driver does not implement waiting for element visible for interaction")]
    [IgnoreBrowser(Browser.Firefox, "Driver does not implement waiting for element visible for interaction", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Safari, "Driver does not implement waiting for element visible for interaction")]
    public async Task ShouldImplicitlyWaitForAnElementToBeVisibleBeforeInteracting()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DynamicPage);

        IWebElement reveal = await Driver.FindElementAsync(By.Id("reveal"));
        IWebElement revealed = await Driver.FindElementAsync(By.Id("revealed"));
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromMilliseconds(5000));

        Assert.That(await revealed.IsDisplayedAsync(), Is.False, "revealed should not be visible");
        await reveal.ClickAsync();

        try
        {
            await revealed.SendKeysAsync("hello world");
            // This is what we want
        }
        catch (ElementNotInteractableException)
        {
            Assert.Fail("Element should have been visible");
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task ShouldRetainImplicitlyWaitFromTheReturnedWebDriverOfWindowSwitchTo()
    {
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromSeconds(1));
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.Name("windowOne"))).ClickAsync();

        string originalHandle = await Driver.GetCurrentWindowHandleAsync();
        await WaitForAsync(async () => (await Driver.GetWindowHandlesAsync()).Count == 2, "Window handle count was not 2");
        List<string> handles = new List<string>(await Driver.GetWindowHandlesAsync());
        handles.Remove(originalHandle);

        IWebDriver newWindow = await Driver.SwitchTo().WindowAsync(handles[0]);

        Stopwatch timer = Stopwatch.StartNew();
        await newWindow.FindElementsAsync(By.Id("this-crazy-thing-does-not-exist"));
        TimeSpan time = timer.Elapsed;

        await Driver.CloseAsync();
        await Driver.SwitchTo().WindowAsync(originalHandle);
        Assert.That(time.TotalMilliseconds, Is.GreaterThanOrEqualTo(1000));
    }
}
