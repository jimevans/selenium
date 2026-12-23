// <copyright file="SessionHandlingTests.cs" company="Selenium Committers">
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
public class SessionHandlingTests : DriverTestFixture
{
    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CallingQuitMoreThanOnceOnASessionIsANoOp()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await Driver.QuitAsync();
        await Driver.QuitAsync();
        Driver = await CreateDriverInstanceAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await Driver.QuitAsync();
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CallingQuitAfterClosingTheLastWindowIsANoOp()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await testDriver.CloseAsync();
        await testDriver.QuitAsync();
        testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(await testDriver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        await testDriver.QuitAsync();
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CallingAnyOperationAfterClosingTheLastWindowShouldThrowAnException()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        try
        {
            string url = string.Empty;
            await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
            await testDriver.CloseAsync();
            Assert.That(async () => await testDriver.GetUrlAsync() == Urls.FormsPage, Throws.InstanceOf<NoSuchSessionException>());
        }
        finally
        {
            testDriver.Dispose();
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CallingAnyOperationAfterQuitShouldThrowAnException()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        try
        {
            string url = string.Empty;
            await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
            await testDriver.QuitAsync();

            // Quitting disposes the driver's command executor. .NET reports a disposed object this way; Java throws
            // NoSuchSessionException.
            Assert.That(async () => await testDriver.GetUrlAsync() == Urls.FormsPage, Throws.InstanceOf<ObjectDisposedException>());
        }
        finally
        {
            testDriver.Dispose();
        }
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToStartNewDriverAfterCallingCloseOnOnlyOpenWindow()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await testDriver.CloseAsync();
        testDriver.Dispose();
        testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(await testDriver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        await testDriver.CloseAsync();
        testDriver.Dispose();
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToDisposeOfDriver()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        testDriver.Dispose();
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToCallDisposeConsecutively()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        testDriver.Dispose();
        testDriver.Dispose();
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToCallDisposeAfterQuit()
    {
        await CloseDriverAsync();
        IWebDriver testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await testDriver.QuitAsync();
        testDriver.Dispose();
        testDriver = await CreateDriverInstanceAsync();
        await testDriver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(await testDriver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
        await testDriver.QuitAsync();
    }

    [Test]
    public async Task ShouldOpenAndCloseBrowserRepeatedly()
    {
        for (int i = 0; i < 5; i++)
        {
            await CreateFreshDriverAsync();
            await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
            Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
        }
    }

    [Test]
    public async Task ShouldContinueAfterSleep()
    {
        // Java asks for the window handle. Over BiDi that needs no round trip, so ask for the title, which does.
        Assert.That(async () => await Driver.GetTitleAsync(), Throws.Nothing);

        // The pause is what this test is about: the connection to the driver has to survive a short idle spell.
        await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(async () => await Driver.GetTitleAsync(), Throws.Nothing);
    }
}
