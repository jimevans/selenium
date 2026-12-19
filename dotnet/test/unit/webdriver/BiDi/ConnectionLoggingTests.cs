// <copyright file="ConnectionLoggingTests.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Internal.Logging;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class ConnectionLoggingTests : BiDiTestFixture
{
    private RecordingHandler handler;
    private ILogContext context;

    [SetUp]
    public void StartRecording()
    {
        handler = new RecordingHandler();
        context = Log.CreateContext(LogEventLevel.Info);
        context.Handlers.Add(handler);
    }

    [TearDown]
    public void StopRecording()
    {
        context.Dispose();
    }

    [Test]
    public async Task ShouldWarnAboutAnEventThatCannotBeReadWithoutShowingItsData()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await RemoteEnd.SendEventAsync("browsingContext.load", new JsonObject { ["context"] = 1, ["url"] = "http://page.test/?token=secret" });

        // Messages are handled in order, so the event has been handled once a later command has been answered.
        await driver.GetWindowHandlesAsync();
        string warning = handler.Events.Single(e => e.Level == LogEventLevel.Warn).Message;
        Assert.That(warning, Does.Contain("Unexpected error parsing event JSON"));
        Assert.That(warning, Does.Not.Contain("secret"));
    }

    [Test]
    public async Task ShouldNotWarnWhenTheSessionEnds()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.ClosesConnectionOnQuit = true;

        await driver.QuitAsync();

        Assert.That(handler.Events.Where(e => e.Level >= LogEventLevel.Warn).Select(e => e.Message), Is.Empty);
    }

    private sealed class RecordingHandler : ILogHandler
    {
        public ConcurrentQueue<LogEvent> Events { get; } = new();

        public void Handle(LogEvent logEvent)
        {
            Events.Enqueue(logEvent);
        }
    }
}
