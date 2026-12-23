// <copyright file="ReferrerTests.cs" company="Selenium Committers">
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
using System.Text;

namespace OpenQA.Selenium.Tests;

/// <summary>
/// Checks the Referer header that the browser sends as it follows links and moves through history.
/// </summary>
[TestFixture]
public class ReferrerTests : DriverTestFixture
{
    private const string Page1 = "/page1.html";
    private const string Page2 = "/page2.html";
    private const string Page3 = "/page3.html";

    private IWebDriver localDriver;
    private PageServer server;
    private PageServer pacServer;

    [SetUp]
    public void StartServer()
    {
        server = new PageServer(null);
    }

    [TearDown]
    public void StopServers()
    {
        localDriver?.Dispose();
        localDriver = null;
        server?.Dispose();
        server = null;
        pacServer?.Dispose();
        pacServer = null;
    }

    [Test]
    public async Task BasicHistoryNavigationWithoutAProxy()
    {
        string page1Url = server.WhereIs(Page1 + "?next=" + Uri.EscapeDataString(server.WhereIs(Page2)));
        string page2Url = server.WhereIs(Page2 + "?next=" + Uri.EscapeDataString(server.WhereIs(Page3)));

        await PerformNavigation(Driver, page1Url);

        Assert.That(server.Requests, Is.EqualTo(new[]
        {
            new PageRequest(Page1, null),
            new PageRequest(Page2, page1Url),
            new PageRequest(Page3, page2Url),
        }));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "SafariDriver does not support setting proxy")]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task BasicHistoryNavigationWithADirectProxy()
    {
        pacServer = new PageServer("function FindProxyForURL(url, host) { return 'DIRECT'; }");
        Proxy proxy = new Proxy { ProxyAutoConfigUrl = pacServer.WhereIs("/pac.js") };
        await CloseDriverAsync();
        localDriver = await CreateDriverInstanceAsync(new ProxyOptions { Proxy = proxy });

        string page1Url = server.WhereIs(Page1 + "?next=" + Uri.EscapeDataString(server.WhereIs(Page2)));
        string page2Url = server.WhereIs(Page2 + "?next=" + Uri.EscapeDataString(server.WhereIs(Page3)));

        await PerformNavigation(localDriver, page1Url);

        Assert.That(server.Requests, Is.EqualTo(new[]
        {
            new PageRequest(Page1, null),
            new PageRequest(Page2, page1Url),
            new PageRequest(Page3, page2Url),
        }));
    }

    private async Task PerformNavigation(IWebDriver driver, string firstUrl)
    {
        await driver.Navigate().GoToUrlAsync(firstUrl);
        await WaitForTitleAsync(driver, "Page 1");
        await (await driver.FindElementAsync(By.Id("next"))).ClickAsync();

        await WaitForTitleAsync(driver, "Page 2");
        await (await driver.FindElementAsync(By.Id("next"))).ClickAsync();

        await WaitForTitleAsync(driver, "Page 3");
        await (await driver.FindElementAsync(By.Id("back"))).ClickAsync();

        await WaitForTitleAsync(driver, "Page 2");
        await (await driver.FindElementAsync(By.Id("forward"))).ClickAsync();

        await WaitForTitleAsync(driver, "Page 3");
    }

    private async Task WaitForTitleAsync(IWebDriver driver, string title)
    {
        await WaitForAsync(async () => await driver.GetTitleAsync() == title, $"The title did not become '{title}'");
    }

    /// <summary>
    /// A request the server received for one of the pages, with the Referer header it carried.
    /// </summary>
    private sealed record PageRequest(string Path, string Referer);

    private sealed class ProxyOptions : DriverOptions
    {
        public override void AddAdditionalOption(string capabilityName, object capabilityValue)
        {
        }

        public override ICapabilities ToCapabilities()
        {
            return null;
        }
    }

    /// <summary>
    /// Serves the three pages in common/src/web/proxy, and a PAC file if it has one, recording each request for a page.
    /// The shared test server does not record the requests it receives.
    /// </summary>
    private sealed class PageServer : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly List<PageRequest> requests = [];
        private readonly string pageDirectory = FindPageDirectory();
        private readonly string pacFileContent;
        private readonly Task serving;

        public PageServer(string pacFileContent)
        {
            this.pacFileContent = pacFileContent;
            this.Port = FindFreePort();
            this.listener.Prefixes.Add($"http://localhost:{this.Port}/");
            this.listener.Start();
            this.serving = Task.Run(this.ServeAsync);
        }

        public int Port { get; }

        public List<PageRequest> Requests
        {
            get
            {
                lock (this.requests)
                {
                    return [.. this.requests];
                }
            }
        }

        public string WhereIs(string path)
        {
            return $"http://localhost:{this.Port}{path}";
        }

        public void Dispose()
        {
            // Stopping the listener ends the wait for the next request.
            this.listener.Stop();
            this.listener.Close();
            this.serving.Wait(TimeSpan.FromSeconds(5));
        }

        private static int FindFreePort()
        {
            TcpListener probe = new(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        private static string FindPageDirectory()
        {
            DirectoryInfo directory = new(AppContext.BaseDirectory);
            while (directory is not null)
            {
                string pages = Path.Combine(directory.FullName, "common", "src", "web", "proxy");
                if (Directory.Exists(pages))
                {
                    return pages;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("The pages in common/src/web/proxy were not found");
        }

        private async Task ServeAsync()
        {
            while (this.listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await this.listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException)
                {
                    return;
                }

                this.Respond(context);
            }
        }

        private void Respond(HttpListenerContext context)
        {
            string path = context.Request.Url.AbsolutePath;
            byte[] body;
            if (path == "/pac.js" && this.pacFileContent is not null)
            {
                body = Encoding.UTF8.GetBytes(this.pacFileContent);
                context.Response.ContentType = "application/x-ns-proxy-autoconfig";
            }
            else if (path is Page1 or Page2 or Page3)
            {
                lock (this.requests)
                {
                    this.requests.Add(new PageRequest(path, context.Request.Headers["Referer"]));
                }

                body = File.ReadAllBytes(Path.Combine(this.pageDirectory, path.TrimStart('/')));
                context.Response.ContentType = "text/html; charset=utf-8";
            }
            else
            {
                body = [];
                context.Response.StatusCode = 404;
            }

            context.Response.ContentLength64 = body.Length;
            context.Response.OutputStream.Write(body, 0, body.Length);
            context.Response.Close();
        }
    }
}
