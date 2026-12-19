// <copyright file="BiDiConnectionTests.cs" company="Selenium Committers">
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

using System.Threading.Tasks;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class BiDiConnectionTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldGiveAccessToTheConnectionOfTheSession()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        var tree = await BiDiConnection.For(driver).BrowsingContext.GetTreeAsync();

        Assert.That(tree.ContextTree[0].BrowsingContextId, Is.EqualTo(FakeRemoteEnd.Window));
    }

    [Test]
    public async Task ShouldFailWhenTheSessionDoesNotUseBiDi()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(() => BiDiConnection.For(driver), Throws.InstanceOf<WebDriverException>());
    }
}
