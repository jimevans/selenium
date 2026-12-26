// <copyright file="FirefoxDriverServiceTests.cs" company="Selenium Committers">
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

using System.IO;
using System.Net;
using System.Net.Sockets;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Internal.Logging;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests.Firefox;

[TestFixture]
[NonParallelizable]
[IgnoreBrowser(Browser.Chrome)]
[IgnoreBrowser(Browser.Edge)]
[IgnoreBrowser(Browser.Safari)]
public class FirefoxDriverServiceTests
{
    private TestLogHandler testLogHandler;

    private void ResetGlobalLog()
    {
        Log.SetLevel(LogEventLevel.Info);
        Log.Handlers.Clear().Handlers.Add(new TextWriterHandler(Console.Error));
    }

    [SetUp]
    public void SetUp()
    {
        ResetGlobalLog();

        testLogHandler = new TestLogHandler();
    }

    [TearDown]
    public void TearDown()
    {
        ResetGlobalLog();
    }

    [Test]
    public async Task ShouldRedirectGeckoDriverLogsToFile()
    {
        FirefoxOptions options = new FirefoxOptions();
        options.BinaryLocation = EnvironmentManager.Instance.BrowserLocation;
        string logPath = Path.GetTempFileName();
        options.LogLevel = FirefoxDriverLogLevel.Info;

        FirefoxDriverService service = FirefoxDriverService.CreateDefaultService();
        service.LogPath = logPath;

        IWebDriver firefoxDriver = await FirefoxDriver.CreateAsync(options, service);
        await firefoxDriver.QuitAsync();

        try
        {
            Assert.That(File.Exists(logPath), Is.True);
            string logContent = File.ReadAllText(logPath);
            Assert.That(logContent, Does.Contain("geckodriver"));
        }
        finally
        {
            File.Delete(logPath);
        }
    }

    [Test]
    public async Task ShouldLogToFileWhenGeckoDriverStartsAgainOnAnotherPort()
    {
        string logPath = Path.GetTempFileName();
        using TcpListener occupier = new(IPAddress.Loopback, 0);
        occupier.Start();
        int takenPort = ((IPEndPoint)occupier.LocalEndpoint).Port;

        FirefoxDriverService service = FirefoxDriverService.CreateDefaultService();
        service.LogPath = logPath;
        service.LogLevel = FirefoxDriverLogLevel.Info;
        int starts = 0;
        service.DriverProcessStarting += (sender, args) =>
        {
            starts++;
            if (starts == 1)
            {
                args.DriverServiceProcessStartInfo.Arguments =
                    args.DriverServiceProcessStartInfo.Arguments.Replace($"{service.Port}", $"{takenPort}");
            }
        };

        try
        {
            await service.StartAsync();

            // Closes the log file, which DisposeAsync does not.
            service.Dispose();

            Assert.That(starts, Is.GreaterThan(1));
            string logContent = File.ReadAllText(logPath);
            Assert.That(logContent, Does.Contain("error: "), "The output of the first start, which failed, was not logged");
        }
        finally
        {
            service.Dispose();
            File.Delete(logPath);
        }
    }

    [Test]
    public async Task ShouldRedirectGeckoDriverLogsToConsole()
    {
        Log.SetLevel(LogEventLevel.Trace).Handlers.Add(testLogHandler);
        FirefoxOptions options = new FirefoxOptions();
        options.BinaryLocation = EnvironmentManager.Instance.BrowserLocation;
        options.LogLevel = FirefoxDriverLogLevel.Info;

        FirefoxDriverService service = FirefoxDriverService.CreateDefaultService();

        IWebDriver firefoxDriver = await FirefoxDriver.CreateAsync(options, service);

        try
        {
            Assert.That(testLogHandler.Events, Has.Count.AtLeast(1));
            Assert.That(testLogHandler.Events.Any(e => e.Message.Contains("geckodriver")), Is.True);
        }
        finally
        {
            await firefoxDriver.QuitAsync();
        }
    }
}

class TestLogHandler : ILogHandler
{
    public ILogHandler Clone()
    {
        return this;
    }

    public void Handle(LogEvent logEvent)
    {
        Events.Add(logEvent);
    }

    public IList<LogEvent> Events { get; internal set; } = new List<LogEvent>();
}
