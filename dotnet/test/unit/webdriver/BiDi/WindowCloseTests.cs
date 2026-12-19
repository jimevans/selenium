// <copyright file="WindowCloseTests.cs" company="Selenium Committers">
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

using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class WindowCloseTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldEndTheSessionWhenTheLastWindowCloses()
    {
        // Classic WebDriver ends the session when its last window closes. The window closes over BiDi, and the session
        // ends over HTTP, so that the browser driver cleans up after itself.
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.HttpValues["/url"] = "about:blank";

        await driver.CloseAsync();

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.close"), Has.One.Items);
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Method == "DELETE" && call.Path.EndsWith("/session/session-1", StringComparison.Ordinal)), Has.One.Items);

        // The session is over, so a later command goes to the browser driver, which reports that.
        await driver.GetUrlAsync();
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Method == "GET" && call.Path.EndsWith("/url", StringComparison.Ordinal)), Has.One.Items);
    }

    [Test]
    public async Task ShouldKeepTheSessionWhenOtherWindowsRemain()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "window-2", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = null, ["children"] = null, ["parent"] = null });

        // Events are handled in the order they arrive, so once a later command has been answered, they have been handled.
        await driver.GetTitleAsync();
        await driver.CloseAsync();

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.close"), Has.One.Items);
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Method == "DELETE"), Is.Empty);
    }
}
