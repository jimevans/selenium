// <copyright file="EventFiringWebDriverTests.cs" company="Selenium Committers">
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
using System.Text;
using Moq;
using OpenQA.Selenium.Support.Events;

namespace OpenQA.Selenium.Support.Tests.Events;

[TestFixture]
public class EventFiringWebDriverTests
{
    private Mock<IWebDriver> mockDriver;
    private Mock<IWebElement> mockElement;
    private Mock<ISearchContext> mockShadowRoot;
    private Mock<INavigation> mockNavigation;
    private StringBuilder log;

    [SetUp]
    public void Setup()
    {
        mockDriver = new Mock<IWebDriver>();
        mockElement = new Mock<IWebElement>()
        {
            DefaultValue = DefaultValue.Mock
        };
        mockShadowRoot = new Mock<ISearchContext>()
        {
            DefaultValue = DefaultValue.Mock
        };
        mockNavigation = new Mock<INavigation>();
        log = new StringBuilder();
    }

    [Test]
    public async Task ShouldFireNavigationEvents()
    {
        mockNavigation.Setup(_ => _.GoToUrlAsync(It.Is<string>(x => x == "http://www.get.com"), It.IsAny<CancellationToken>()));
        mockDriver.Setup(_ => _.Navigate()).Returns(mockNavigation.Object);
        mockNavigation.Setup(_ => _.GoToUrlAsync(It.Is<string>(x => x == "http://www.navigate-to.com"), It.IsAny<CancellationToken>()));
        mockNavigation.Setup(_ => _.BackAsync(It.IsAny<CancellationToken>()));
        mockNavigation.Setup(_ => _.ForwardAsync(It.IsAny<CancellationToken>()));

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        firingDriver.Navigating += (sender, e) => log.Append("Navigating ").Append(e.Url).AppendLine();
        firingDriver.Navigated += (sender, e) => log.Append("Navigated ").Append(e.Url).AppendLine();
        firingDriver.NavigatingBack += (sender, e) => log.AppendLine("Navigating back");
        firingDriver.NavigatedBack += (sender, e) => log.AppendLine("Navigated back");
        firingDriver.NavigatingForward += (sender, e) => log.AppendLine("Navigating forward");
        firingDriver.NavigatedForward += (sender, e) => log.AppendLine("Navigated forward");

        await firingDriver.Navigate().GoToUrlAsync("http://www.get.com");
        await firingDriver.Navigate().GoToUrlAsync("http://www.navigate-to.com");
        await firingDriver.Navigate().BackAsync();
        await firingDriver.Navigate().ForwardAsync();

        string expectedLog = @"Navigating http://www.get.com
Navigated http://www.get.com
Navigating http://www.navigate-to.com
Navigated http://www.navigate-to.com
Navigating back
Navigated back
Navigating forward
Navigated forward
";
        string normalizedExpectedLog = expectedLog.Replace("\r\n", "\n").Replace("\r", "\n");
        mockNavigation.Verify(x => x.GoToUrlAsync("http://www.get.com", It.IsAny<CancellationToken>()), Times.Once);
        mockDriver.Verify(x => x.Navigate(), Times.Exactly(4));
        mockNavigation.Verify(x => x.GoToUrlAsync("http://www.navigate-to.com"), Times.Once);
        mockNavigation.Verify(x => x.BackAsync(), Times.Once);
        mockNavigation.Verify(x => x.ForwardAsync(), Times.Once);

        string normalizedActualLog = log.ToString().Replace("\r\n", "\n").Replace("\r", "\n");
        Assert.That(normalizedActualLog, Is.EqualTo(normalizedExpectedLog));
    }

    [Test]
    public async Task ShouldFireClickEvent()
    {
        mockDriver.Setup(_ => _.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        mockElement.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        firingDriver.ElementClicking += (sender, e) => log.AppendLine("Clicking");
        firingDriver.ElementClicked += (sender, e) => log.AppendLine("Clicked");

        await (await firingDriver.FindElementAsync(By.Name("foo"))).ClickAsync();

        string expectedLog = @"Clicking
Clicked
";
        Assert.That(log.ToString(), Is.EqualTo(expectedLog));
    }

    [Test]
    public async Task ShouldFireValueChangedEvent()
    {
        mockDriver.Setup(_ => _.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        mockElement.Setup(_ => _.ClearAsync(It.IsAny<CancellationToken>()));
        mockElement.Setup(_ => _.SendKeysAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()));

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        firingDriver.ElementValueChanging += (sender, e) => log.AppendFormat("ValueChanging '{0}'", e.Value).AppendLine();
        firingDriver.ElementValueChanged += (sender, e) => log.AppendFormat("ValueChanged '{0}'", e.Value).AppendLine();

        var element = await firingDriver.FindElementAsync(By.Name("foo"));
        await element.ClearAsync();
        await element.SendKeysAsync("Dummy Text");

        string expectedLog = @"ValueChanging ''
ValueChanged ''
ValueChanging 'Dummy Text'
ValueChanged 'Dummy Text'
";
        Assert.That(log.ToString(), Is.EqualTo(expectedLog));
    }

    [Test]
    public async Task ElementsCanEqual()
    {
        mockDriver.Setup(_ => _.FindElementAsync(It.Is<By>(x => x.Equals(By.Id("foo"))), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        var element1 = await firingDriver.FindElementAsync(By.Id("foo"));
        var element2 = await firingDriver.FindElementAsync(By.Id("foo"));

        Assert.That(element2, Is.EqualTo(element1));
    }

    [Test]
    public async Task ShouldFireFindByEvent()
    {
        IList<IWebElement> driverElements = new List<IWebElement>();
        IList<IWebElement> subElements = new List<IWebElement>();
        Mock<IWebElement> ignored = new Mock<IWebElement>();

        mockDriver.Setup(_ => _.FindElementAsync(It.Is<By>(x => x.Equals(By.Id("foo"))), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        mockElement.Setup(_ => _.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(ignored.Object);
        mockElement.Setup(_ => _.FindElementsAsync(It.Is<By>(x => x.Equals(By.Name("xyz"))), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(driverElements));
        mockDriver.Setup(_ => _.FindElementsAsync(It.Is<By>(x => x.Equals(By.XPath("//link[@type = 'text/css']"))), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(subElements));

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        firingDriver.FindingElement += (sender, e) => log.Append("FindingElement from ").Append(e.Element == null ? "IWebDriver " : "IWebElement ").AppendLine(e.FindMethod.ToString());
        firingDriver.FindElementCompleted += (sender, e) => log.Append("FindElementCompleted from ").Append(e.Element == null ? "IWebDriver " : "IWebElement ").AppendLine(e.FindMethod.ToString());

        IWebElement element = await firingDriver.FindElementAsync(By.Id("foo"));
        await element.FindElementAsync(By.LinkText("bar"));
        await element.FindElementsAsync(By.Name("xyz"));
        await firingDriver.FindElementsAsync(By.XPath("//link[@type = 'text/css']"));

        string expectedLog = @"FindingElement from IWebDriver By.Id: foo
FindElementCompleted from IWebDriver By.Id: foo
FindingElement from IWebElement By.LinkText: bar
FindElementCompleted from IWebElement By.LinkText: bar
FindingElement from IWebElement By.Name: xyz
FindElementCompleted from IWebElement By.Name: xyz
FindingElement from IWebDriver By.XPath: //link[@type = 'text/css']
FindElementCompleted from IWebDriver By.XPath: //link[@type = 'text/css']
";

        Assert.That(log.ToString(), Is.EqualTo(expectedLog));
    }

    [Test]
    public void ShouldCallListenerOnException()
    {
        NoSuchElementException exception = new NoSuchElementException("argh");
        mockDriver.Setup(_ => _.FindElementAsync(It.Is<By>(x => x.Equals(By.Id("foo"))), It.IsAny<CancellationToken>())).Throws(exception);

        EventFiringWebDriver firingDriver = new EventFiringWebDriver(mockDriver.Object);
        firingDriver.ExceptionThrown += (sender, e) => log.AppendLine(e.ThrownException.Message);

        Assert.That(
            async () => await firingDriver.FindElementAsync(By.Id("foo")),
            Throws.InstanceOf<NoSuchElementException>());

        Assert.That(log.ToString(), Does.Contain(exception.Message));
    }

    [Test]
    public async Task ShouldUnwrapElementArgsWhenCallingScripts()
    {
        Mock<IExecutingDriver> executingDriver = new Mock<IExecutingDriver>();
        executingDriver.Setup(_ => _.FindElementAsync(It.Is<By>(x => x.Equals(By.Id("foo"))), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        executingDriver.Setup(_ => _.ExecuteScriptAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>())).ReturnsAsync("foo");

        EventFiringWebDriver testedDriver = new EventFiringWebDriver(executingDriver.Object);

        IWebElement element = await testedDriver.FindElementAsync(By.Id("foo"));
        try
        {
            await testedDriver.ExecuteScriptAsync("foo", element);
        }
        catch (Exception)
        {
            // This is the error we're trying to fix
            throw;
        }
    }

    [Test]
    public void ShouldBeAbleToWrapSubclassesOfSomethingImplementingTheWebDriverInterface()
    {
        // We should get this far
        EventFiringWebDriver testDriver = new EventFiringWebDriver(mockDriver.Object);
    }

    [Test]
    public async Task ShouldBeAbleToAccessWrappedInstanceFromEventCalls()
    {
        mockDriver.Setup(_ => _.Navigate()).Returns(mockNavigation.Object);
        EventFiringWebDriver testDriver = new EventFiringWebDriver(mockDriver.Object);
        IWebDriver wrapped = ((IWrapsDriver)testDriver).WrappedDriver;
        Assert.That(wrapped, Is.SameAs(mockDriver.Object));
        testDriver.Navigating += new EventHandler<WebDriverNavigationEventArgs>((sender, e) =>
        {
            Assert.That(e.Driver, Is.SameAs(mockDriver.Object));
        });

        await testDriver.Navigate().GoToUrlAsync("http://example.org");
    }

    [Test]
    public async Task ShouldFireGetShadowRootEvents()
    {
        mockDriver.Setup(d => d.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        EventFiringWebDriver testDriver = new EventFiringWebDriver(mockDriver.Object);

        GetShadowRootEventArgs gettingShadowRootArgs = null;
        GetShadowRootEventArgs getShadowRootCompletedArgs = null;
        testDriver.GettingShadowRoot += (d, e) => gettingShadowRootArgs = e;
        testDriver.GetShadowRootCompleted += (d, e) => getShadowRootCompletedArgs = e;

        var abcElement = await testDriver.FindElementAsync(By.CssSelector(".abc"));

        // act
        await abcElement.GetShadowRootAsync();

        Assert.That(gettingShadowRootArgs, Is.Not.Null);
        Assert.That(gettingShadowRootArgs.Driver, Is.EqualTo(mockDriver.Object));
        Assert.That(gettingShadowRootArgs.SearchContext, Is.EqualTo(mockElement.Object));

        Assert.That(getShadowRootCompletedArgs, Is.Not.Null);
        Assert.That(getShadowRootCompletedArgs.Driver, Is.EqualTo(mockDriver.Object));
        Assert.That(getShadowRootCompletedArgs.SearchContext, Is.EqualTo(mockElement.Object));
    }

    [Test]
    public async Task ShouldFireFindEventsInShadowRoot()
    {
        mockElement.Setup(e => e.GetShadowRootAsync(It.IsAny<CancellationToken>())).ReturnsAsync(mockShadowRoot.Object);
        mockElement.Setup(e => e.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        mockDriver.Setup(d => d.FindElementAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(mockElement.Object);
        EventFiringWebDriver testDriver = new EventFiringWebDriver(mockDriver.Object);

        FindElementEventArgs findingElementArgs = null;
        FindElementEventArgs findElementCompletedArgs = null;
        testDriver.FindingElement += (d, e) => findingElementArgs = e;
        testDriver.FindElementCompleted += (d, e) => findElementCompletedArgs = e;

        var abcElement = await testDriver.FindElementAsync(By.CssSelector(".abc"));
        var shadowRoot = await abcElement.GetShadowRootAsync();

        // act
        var element = await shadowRoot.FindElementAsync(By.CssSelector(".abc"));

        Assert.That(findingElementArgs, Is.Not.Null);
        Assert.That(findingElementArgs.Driver, Is.EqualTo(mockDriver.Object));
        Assert.That(findingElementArgs.Element, Is.Null);

        Assert.That(findElementCompletedArgs, Is.Not.Null);
        Assert.That(findElementCompletedArgs.Driver, Is.EqualTo(mockDriver.Object));
        Assert.That(findElementCompletedArgs.Element, Is.Null);
    }

    public interface IExecutingDriver : IWebDriver, IJavaScriptExecutor
    {
    }
}
