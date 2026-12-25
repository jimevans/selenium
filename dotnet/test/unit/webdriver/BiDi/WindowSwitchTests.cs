// <copyright file="WindowSwitchTests.cs" company="Selenium Committers">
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
public class WindowSwitchTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldBringTheWindowToTheFront()
    {
        // Classic WebDriver brings the window it switches to to the front, so its page is visible and not throttled.
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("browsingContext.contextCreated", new JsonObject { ["context"] = "window-2", ["url"] = "about:blank", ["userContext"] = "default", ["clientWindow"] = "client-2", ["originalOpener"] = null, ["children"] = null, ["parent"] = null });

        // Events are handled in the order they arrive, so once a later command has been answered, they have been handled.
        await driver.GetTitleAsync();
        await driver.SwitchTo().WindowAsync("window-2");
        await driver.SwitchTo().WindowAsync(FakeRemoteEnd.Window);

        Assert.That(
            RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.activate").Select(call => (string)call.Parameters["context"]),
            Is.EqualTo(new[] { "window-2", FakeRemoteEnd.Window }));
    }
}
