// <copyright file="DriverServiceTests.cs" company="Selenium Committers">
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

using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.IE;
using OpenQA.Selenium.Safari;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
[NonParallelizable]
public class DriverServiceTests
{
    private static IEnumerable<TestCaseData> DriverServices()
    {
        yield return new TestCaseData((Func<DriverService>)ChromeDriverService.CreateDefaultService, "SE_CHROMEDRIVER").SetName("Chrome");
        yield return new TestCaseData((Func<DriverService>)EdgeDriverService.CreateDefaultService, "SE_EDGEDRIVER").SetName("Edge");
        yield return new TestCaseData((Func<DriverService>)FirefoxDriverService.CreateDefaultService, "SE_GECKODRIVER").SetName("Firefox");
        yield return new TestCaseData((Func<DriverService>)InternetExplorerDriverService.CreateDefaultService, "SE_IEDRIVER").SetName("InternetExplorer");
        yield return new TestCaseData((Func<DriverService>)SafariDriverService.CreateDefaultService, "SE_SAFARIDRIVER").SetName("Safari");
    }

    [TestCaseSource(nameof(DriverServices))]
    public void StartsDriverFromEnvironmentVariable(Func<DriverService> createService, string environmentVariable)
    {
        string original = Environment.GetEnvironmentVariable(environmentVariable);
        string expectedPath = Path.Combine("path", "to", "driver");
        try
        {
            Environment.SetEnvironmentVariable(environmentVariable, expectedPath);

            Assert.That(
                async () => await createService().StartAsync(),
                Throws.InstanceOf<Win32Exception>().With.Message.Contains(expectedPath));
        }
        finally
        {
            Environment.SetEnvironmentVariable(environmentVariable, original);
        }
    }

    [Test]
    public async Task ChoosesAnotherPortWhenItsOwnIsTaken()
    {
        await AssertChoosesAnotherPort(answersStatus: false);
    }

    [Test]
    public async Task ChoosesAnotherPortWhenAnotherDriverHasTakenItsOwn()
    {
        await AssertChoosesAnotherPort(answersStatus: true);
    }

    [Test]
    public async Task StartsAgainOnAnotherPortWhenItsOwnIsTakenDuringTheStart()
    {
        using PortOccupier occupier = PortOccupier.OccupyAnyPort();
        await using DriverService service = CreateServiceForCurrentBrowser();
        List<int> ports = [];
        service.DriverProcessStarting += (sender, args) =>
        {
            ports.Add(service.Port);
            if (ports.Count == 1)
            {
                // Sends the driver to a taken port after the service has checked that its own is free.
                args.DriverServiceProcessStartInfo.Arguments =
                    args.DriverServiceProcessStartInfo.Arguments.Replace($"{service.Port}", $"{occupier.Port}");
            }
        };

        await service.StartAsync();

        Assert.That(ports, Has.Count.GreaterThan(1));
        Assert.That(ports[^1], Is.EqualTo(service.Port));
        Assert.That(service.Port, Is.Not.EqualTo(ports[0]));
        Assert.That(service.IsRunning, Is.True);
    }

    [Test]
    public async Task ReportsWhyTheDriverExitedWhenTheRequestedPortIsTaken()
    {
        using PortOccupier occupier = PortOccupier.OccupyAnyPort();
        await using DriverService service = CreateServiceForCurrentBrowser();
        service.Port = occupier.Port;
        int starts = 0;
        service.DriverProcessStarting += (sender, args) => starts++;

        Assert.That(
            async () => await service.StartAsync(),
            Throws.InstanceOf<WebDriverException>()
                .With.Message.Contains("Exit code: ")
                .And.Message.Match("port not available|(?i:address already in use)|os error"));
        Assert.That(service.Port, Is.EqualTo(occupier.Port));
        Assert.That(starts, Is.EqualTo(1));
        Assert.That(
            async () => await service.StartAsync(),
            Throws.InstanceOf<WebDriverException>(),
            "A service that failed to start must not report success when started again");
    }

    private static async Task AssertChoosesAnotherPort(bool answersStatus)
    {
        DriverService service = CreateServiceForCurrentBrowser();
        PortOccupier occupier;
        while (!PortOccupier.TryOccupy(service.Port, answersStatus, out occupier))
        {
            await service.DisposeAsync();
            service = CreateServiceForCurrentBrowser();
        }

        using (occupier)
        await using (service)
        {
            await service.StartAsync();

            Assert.That(service.Port, Is.Not.EqualTo(occupier.Port));
            Assert.That(service.ServiceUrl.Port, Is.EqualTo(service.Port));
            Assert.That(service.IsRunning, Is.True);
        }
    }

    private static DriverService CreateServiceForCurrentBrowser()
    {
        return EnvironmentManager.Instance.Browser switch
        {
            Browser.Chrome => ChromeDriverService.CreateDefaultService(),
            Browser.Edge => EdgeDriverService.CreateDefaultService(),
            Browser.Firefox => FirefoxDriverService.CreateDefaultService(),
            Browser.IE => InternetExplorerDriverService.CreateDefaultService(),
            Browser.Safari => SafariDriverService.CreateDefaultService(),
            _ => throw new InvalidOperationException($"No driver service for {EnvironmentManager.Instance.Browser}"),
        };
    }

    /// <summary>
    /// Holds a port, as another process would. It either accepts connections and says nothing,
    /// or answers every request with success, as another driver answers a status request.
    /// </summary>
    private sealed class PortOccupier : IDisposable
    {
        private readonly TcpListener listener;
        private readonly Task answering = Task.CompletedTask;

        private PortOccupier(TcpListener listener, bool answersStatus)
        {
            this.listener = listener;
            this.Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            if (answersStatus)
            {
                this.answering = Task.Run(this.AnswerAsync);
            }
        }

        public int Port { get; }

        public static PortOccupier OccupyAnyPort()
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            return new PortOccupier(listener, answersStatus: false);
        }

        public static bool TryOccupy(int port, bool answersStatus, out PortOccupier occupier)
        {
            TcpListener listener = new(IPAddress.Loopback, port);
            try
            {
                listener.Start();
            }
            catch (SocketException)
            {
                occupier = null;
                return false;
            }

            occupier = new PortOccupier(listener, answersStatus);
            return true;
        }

        public void Dispose()
        {
            this.listener.Stop();
            this.answering.Wait(TimeSpan.FromSeconds(30));
        }

        private async Task AnswerAsync()
        {
            byte[] response = Encoding.ASCII.GetBytes(
                "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 37\r\nConnection: close\r\n\r\n"
                + "{\"value\":{\"ready\":true,\"message\":\"\"}}");
            byte[] request = new byte[4096];
            while (true)
            {
                try
                {
                    using TcpClient client = await this.listener.AcceptTcpClientAsync();
                    NetworkStream stream = client.GetStream();
                    await stream.ReadAsync(request);
                    await stream.WriteAsync(response);
                }
                catch (IOException)
                {
                    // The client went away, so wait for the next one.
                }
                catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }
            }
        }
    }
}
