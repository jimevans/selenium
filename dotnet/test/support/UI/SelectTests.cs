// <copyright file="SelectTests.cs" company="Selenium Committers">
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
using System.Reflection;
using Moq;
using OpenQA.Selenium.Support.UI;

namespace OpenQA.Selenium.Support.Tests.UI;

[TestFixture]
public class SelectTests
{
    private Mock<IWebElement> webElement;

    [SetUp]
    public void SetUp()
    {
        webElement = new Mock<IWebElement>();

        // Selecting by text refuses a disabled select; a mock's IsEnabledAsync would otherwise answer false.
        webElement.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    [Test]
    public void ThrowUnexpectedTagNameExceptionWhenNotSelectTag()
    {
        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("form");
        Assert.That(
            async () => await SelectElement.CreateAsync(webElement.Object),
            Throws.TypeOf<UnexpectedTagNameException>());
    }

    [Test]
    public async Task CanCreateNewInstanceOfSelectWithNormalSelectElement()
    {
        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync((string)null);

        Assert.That((await SelectElement.CreateAsync(webElement.Object)).IsMultiple, Is.False);
    }

    [Test]
    public async Task CanCreateNewInstanceOfSelectWithMultipleSelectElement()
    {
        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");

        Assert.That((await SelectElement.CreateAsync(webElement.Object)).IsMultiple, Is.True);
    }

    [Test]
    public async Task CanGetListOfOptions()
    {
        IList<IWebElement> options = new List<IWebElement>();
        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options));

        Assert.That(await (await SelectElement.CreateAsync(webElement.Object)).GetOptionsAsync(), Is.EqualTo(options));
    }

    [Test]
    public async Task CanGetSingleSelectedOption()
    {
        Mock<IWebElement> selected = new Mock<IWebElement>();
        Mock<IWebElement> notSelected = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(notSelected.Object);
        options.Add(selected.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        notSelected.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        selected.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        IWebElement option = await (await SelectElement.CreateAsync(webElement.Object)).GetSelectedOptionAsync();
        Assert.That(option, Is.EqualTo(selected.Object));
        notSelected.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        selected.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify();
    }

    [Test]
    public async Task CanGetAllSelectedOptions()
    {
        Mock<IWebElement> selected = new Mock<IWebElement>();
        Mock<IWebElement> notSelected = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(selected.Object);
        options.Add(notSelected.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        notSelected.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        selected.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        IList<IWebElement> returnedOption = await (await SelectElement.CreateAsync(webElement.Object)).GetAllSelectedOptionsAsync();
        Assert.That(returnedOption, Has.Count.EqualTo(1));
        Assert.That(returnedOption[0], Is.EqualTo(selected.Object));
        notSelected.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        selected.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify();
    }

    [Test]
    public async Task CanSetSingleOptionSelectedByText()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByTextAsync("Select Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify();
    }

    [Test]
    public async Task CanSetSingleOptionSelectedByValue()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync((string)null);
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByValueAsync("Select Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify();
    }

    [Test]
    public async Task CanSetSingleOptionSelectedByIndex()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync((string)null);
        option1.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("2");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByIndexAsync(2);
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanSetMultipleOptionSelectedByText()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option2.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByTextAsync("Select Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanSetMultipleOptionSelectedByValue()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option2.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByValueAsync("Select Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanSetMultipleOptionSelectedByIndex()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("1");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option1.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("2");
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        option2.Setup(_ => _.IsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).SelectByIndexAsync(2);
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Never);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Never);
        option1.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanDeselectSingleOptionSelectedByText()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByTextAsync("Deselect Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanDeselectSingleOptionSelectedByValue()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByValueAsync("Deselect Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanDeselectSingleOptionSelectedByIndex()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("2");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByIndexAsync(2);
        option1.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanDeselectMultipleOptionSelectedByText()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByTextAsync("Deselect Me");
    }

    [Test]
    public async Task CanDeselectMultipleOptionSelectedByValue()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByValueAsync("Deselect Me");
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CanDeselectMultipleOptionSelectedByIndex()
    {
        Mock<IWebElement> option1 = new Mock<IWebElement>();
        Mock<IWebElement> option2 = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(option1.Object);
        options.Add(option2.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        option1.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("1");
        option1.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option1.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        option2.Setup(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("2");
        option2.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        option2.Setup(_ => _.ClickAsync(It.IsAny<CancellationToken>()));
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        await (await SelectElement.CreateAsync(webElement.Object)).DeselectByIndexAsync(2);
        option1.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        option1.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Never);
        option1.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Never);
        option2.Verify(_ => _.GetAttributeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        option2.Verify(_ => _.ClickAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SelectedOptionPropertyShouldThrowExceptionWhenNoOptionSelected()
    {
        Mock<IWebElement> selected = new Mock<IWebElement>();
        Mock<IWebElement> notSelected = new Mock<IWebElement>();
        IList<IWebElement> options = new List<IWebElement>();
        options.Add(notSelected.Object);

        webElement.Setup(_ => _.GetTagNameAsync(It.IsAny<CancellationToken>())).ReturnsAsync("select");
        webElement.Setup(_ => _.GetAttributeAsync(It.Is<string>(x => x == "multiple"), It.IsAny<CancellationToken>())).ReturnsAsync("true");
        notSelected.Setup(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        webElement.Setup(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReadOnlyCollection<IWebElement>(options)).Verifiable();

        SelectElement element = await SelectElement.CreateAsync(webElement.Object);
        Assert.That(
            async () => await element.GetSelectedOptionAsync(),
            Throws.TypeOf<NoSuchElementException>());

        notSelected.Verify(_ => _.IsSelectedAsync(It.IsAny<CancellationToken>()), Times.Once);
        webElement.Verify(_ => _.FindElementsAsync(It.IsAny<By>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ShouldConvertAnUnquotedStringIntoOneWithQuotes()
    {
        string result = EscapeQuotes("foo");

        Assert.That(result, Is.EqualTo("\"foo\""));
    }

    [Test]
    public void ShouldConvertAStringWithATickIntoOneWithQuotes()
    {
        string result = EscapeQuotes("f'oo");

        Assert.That(result, Is.EqualTo("\"f'oo\""));
    }

    [Test]
    public void ShouldConvertAStringWithAQuotIntoOneWithTicks()
    {
        string result = EscapeQuotes("f\"oo");

        Assert.That(result, Is.EqualTo("'f\"oo'"));
    }

    [Test]
    public void ShouldProvideConcatenatedStringsWhenStringToEscapeContainsTicksAndQuotes()
    {
        string result = EscapeQuotes("f\"o'o");

        Assert.That(result, Is.EqualTo("concat(\"f\", '\"', \"o'o\")"));
    }

    /**
     * Tests that escapeQuotes returns concatenated strings when the given
     * string contains a tick and and ends with a quote.
     */
    [Test]
    public void ShouldProvideConcatenatedStringsWhenStringEndsWithQuote()
    {
        string result = EscapeQuotes("Bar \"Rock'n'Roll\"");

        Assert.That(result, Is.EqualTo("concat(\"Bar \", '\"', \"Rock'n'Roll\", '\"')"));
    }

    private string EscapeQuotes(string toEscape)
    {
        Type selectElementType = typeof(SelectElement);
        MethodInfo escapeQuotesMethod = selectElementType.GetMethod("EscapeQuotes", BindingFlags.Static | BindingFlags.NonPublic);
        string result = escapeQuotesMethod.Invoke(null, new object[] { toEscape }).ToString();
        return result;
    }
}
