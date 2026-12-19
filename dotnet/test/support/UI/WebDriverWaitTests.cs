// <copyright file="WebDriverWaitTests.cs" company="Selenium Committers">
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

using Moq;
using OpenQA.Selenium.Support.UI;

namespace OpenQA.Selenium.Support.Tests.UI;

[TestFixture]
public class WebDriverWaitTests
{
    private const string SOME_STRING = "str";

    private static readonly TimeSpan ZERO_SECONDS = TimeSpan.FromSeconds(0);
    private static readonly TimeSpan ONE_SECONDS = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan FIVE_SECONDS = TimeSpan.FromSeconds(5);

    private bool executed;

    [SetUp]
    public void SetUp()
    {
        executed = false;
    }

    [Test]
    public async Task CanGetListOfOptions()
    {
        var mockDriver = new Mock<IWebDriver>();
        var condition = GetCondition(() => null, () => SOME_STRING);

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);
        Assert.That(await wait.UntilAsync(condition), Is.EqualTo(SOME_STRING));
    }

    [Test]
    public async Task WaitsForBaseObjectType()
    {
        var mockDriver = new Mock<IWebDriver>();
        var condition = GetCondition(() => null, () => new object());

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);
        Assert.That(await wait.UntilAsync(condition), Is.Not.Null);
    }

    [Test]
    public async Task WaitsUntilABooleanResultIsTrue()
    {
        var mockDriver = new Mock<IWebDriver>();
        var condition = GetCondition(() => false, () => true);

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);
        Assert.That(await wait.UntilAsync(condition), Is.True);
    }

    [Test]
    public void ThrowsForInvalidTypes()
    {
        var mockDriver = new Mock<IWebDriver>();
        var nullableBooleanCondition = GetCondition<bool?>(() => null, () => true);
        var intCondition = GetCondition(() => 1, () => 2);

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);

        Assert.That(async () => await wait.UntilAsync(nullableBooleanCondition), Throws.ArgumentException);
        Assert.That(async () => await wait.UntilAsync(intCondition), Throws.ArgumentException);
    }

    [Test]
    public void ThrowsAnExceptionIfTheTimerRunsOut()
    {
        var mockDriver = new Mock<IWebDriver>();
        var wait = new WebDriverWait(GetClock(), mockDriver.Object, ONE_SECONDS, ZERO_SECONDS);

        Assert.That(
            async () => await wait.UntilAsync(driver => Task.FromResult(false)),
            Throws.TypeOf<WebDriverTimeoutException>());
    }

    [Test]
    public async Task SilentlyCapturesNoSuchElementExceptions()
    {
        var mockDriver = new Mock<IWebDriver>();
        var element = new Mock<IWebElement>();
        var condition = GetCondition(() => { throw new NoSuchElementException(); }, () => element.Object);

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);

        Assert.That(await wait.UntilAsync(condition), Is.EqualTo(element.Object));
    }

    [Test]
    public async Task PassesWebDriverFromConstructorToExpectation()
    {
        var mockDriver = new Mock<IWebDriver>();
        mockDriver.Setup(_ => _.GetCurrentWindowHandleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(SOME_STRING);

        Func<IWebDriver, Task<string>> condition = async driver => await driver.GetCurrentWindowHandleAsync();

        var wait = new WebDriverWait(new TickingClock(), mockDriver.Object, FIVE_SECONDS, ZERO_SECONDS);

        Assert.That(await wait.UntilAsync(condition), Is.EqualTo(SOME_STRING));

        mockDriver.Verify(_ => _.GetCurrentWindowHandleAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ChainsNoSuchElementExceptionWhenTimingOut()
    {
        var mockDriver = new Mock<IWebDriver>();
        var condition = GetCondition<string>(() => { throw new NoSuchElementException(); }, () => { throw new NoSuchElementException(); });

        var wait = new WebDriverWait(GetClock(), mockDriver.Object, ONE_SECONDS, ZERO_SECONDS);

        Assert.That(
            async () => await wait.UntilAsync(condition),
            Throws.InstanceOf<WebDriverTimeoutException>().With.InnerException.InstanceOf<NoSuchElementException>());
    }

    private Func<IWebDriver, Task<T>> GetCondition<T>(Func<T> first, Func<T> second)
    {
        return async driver =>
        {
            if (executed)
            {
                return second();
            }
            executed = true;
            return first();
        };
    }

    private static IClock GetClock()
    {
        return new TickingClock(TimeSpan.FromMilliseconds(500));
    }
}

class TickingClock : IClock
{
    private readonly TimeSpan increment;

    public TickingClock() : this(TimeSpan.FromSeconds(0))
    {

    }

    public TickingClock(TimeSpan increment)
    {
        this.increment = increment;
        Now = new DateTime(0);
    }

    public DateTime Now { get; private set; }

    public DateTime LaterBy(TimeSpan delay)
    {
        return Now + delay;
    }

    public bool IsNowBefore(DateTime then)
    {
        Now = Now + increment;
        return Now < then;
    }
}
