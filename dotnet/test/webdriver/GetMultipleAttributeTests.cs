// <copyright file="GetMultipleAttributeTests.cs" company="Selenium Committers">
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
public class GetMultipleAttributeTests : DriverTestFixture
{
    [Test]
    public async Task MultipleAttributeShouldBeNullWhenNotSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithoutMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.Null);
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithMultipleEqualsMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMutilpeWithValueAsBlank()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithEmptyStringMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMutilpeWithoutAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithMultipleWithoutValue"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMutilpeWithValueAsSomethingElse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithRandomMultipleValue"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }
}
