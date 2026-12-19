// <copyright file="SynchronousApiTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Support.UI;

namespace OpenQA.Selenium.Tests;

// The rest of the suite uses the asynchronous API. These tests check that the obsolete synchronous members still
// return the same values and throw the same exceptions, not exceptions wrapped in an AggregateException.
#pragma warning disable CS0618 // Type or member is obsolete
[TestFixture]
public class SynchronousApiTests : DriverTestFixture
{
    [Test]
    public void ShouldNavigateAndReadPage()
    {
        Driver.Url = Urls.SimpleTestPage;
        Assert.That(Driver.Title, Is.EqualTo("Hello WebDriver"));
        Assert.That(Driver.Url, Is.EqualTo(Urls.SimpleTestPage));
        Assert.That(Driver.PageSource, Does.Contain("Heading"));

        Driver.Navigate().GoToUrl(Urls.FormsPage);
        Assert.That(Driver.Title, Is.EqualTo("We Leave From Here"));

        Driver.Navigate().Back();
        Assert.That(Driver.Title, Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public void ShouldInteractWithElements()
    {
        Driver.Url = Urls.FormsPage;
        IWebElement input = Driver.FindElement(By.Id("working"));

        input.Clear();
        input.SendKeys("typed");
        Assert.That(input.GetAttribute("value"), Is.EqualTo("typed"));
        Assert.That(input.TagName, Is.EqualTo("input").IgnoreCase);
        Assert.That(input.Displayed, Is.True);
        Assert.That(input.Enabled, Is.True);

        IWebElement checkbox = Driver.FindElement(By.Id("checky"));
        bool wasSelected = checkbox.Selected;
        checkbox.Click();
        Assert.That(checkbox.Selected, Is.Not.EqualTo(wasSelected));
    }

    [Test]
    public void ShouldExecuteScripts()
    {
        Driver.Url = Urls.SimpleTestPage;
        IJavaScriptExecutor executor = (IJavaScriptExecutor)Driver;

        Assert.That(executor.ExecuteScript("return arguments[0] + arguments[1];", 1, 2), Is.EqualTo(3));
        Assert.That(executor.ExecuteAsyncScript("arguments[arguments.length - 1]('done');"), Is.EqualTo("done"));
        Assert.That(() => executor.ExecuteScript("throw new Error('expected');"), Throws.InstanceOf<JavaScriptException>());
    }

    [Test]
    public void ShouldThrowOriginalExceptionTypes()
    {
        Driver.Url = Urls.SimpleTestPage;

        Assert.That(() => Driver.FindElement(By.Id("doesNotExist")), Throws.InstanceOf<NoSuchElementException>());
        Assert.That(() => Driver.SwitchTo().Frame("doesNotExist"), Throws.InstanceOf<NoSuchFrameException>());
        Assert.That(() => Driver.SwitchTo().Alert(), Throws.InstanceOf<NoAlertPresentException>());

        IWebElement heading = Driver.FindElement(By.TagName("h1"));
        Driver.Navigate().Refresh();
        Assert.That(() => heading.Text, Throws.InstanceOf<StaleElementReferenceException>());
    }

    [Test]
    public void ShouldWaitForConditions()
    {
        Driver.Url = Urls.DynamicPage;
        Driver.FindElement(By.Id("adder")).Click();

        WebDriverWait wait = new(Driver, TimeSpan.FromSeconds(30));
        IWebElement added = wait.Until(driver => driver.FindElement(By.Id("box0")));

        Assert.That(added.Displayed, Is.True);
    }

    [Test]
    public void ShouldReadAndWriteSettings()
    {
        Driver.Url = Urls.SimpleTestPage;
        ITimeouts timeouts = Driver.Manage().Timeouts();
        TimeSpan original = timeouts.ImplicitWait;
        try
        {
            timeouts.ImplicitWait = TimeSpan.FromMilliseconds(50);
            Assert.That(timeouts.ImplicitWait, Is.EqualTo(TimeSpan.FromMilliseconds(50)));
        }
        finally
        {
            timeouts.ImplicitWait = original;
        }

        string name = "sync" + Guid.NewGuid().ToString("N");
        Driver.Manage().Cookies.AddCookie(new Cookie(name, "value"));
        Assert.That(Driver.Manage().Cookies.GetCookieNamed(name)?.Value, Is.EqualTo("value"));

        Driver.Manage().Cookies.DeleteCookieNamed(name);
        Assert.That(Driver.Manage().Cookies.GetCookieNamed(name), Is.Null);
    }
}
#pragma warning restore CS0618 // Type or member is obsolete
