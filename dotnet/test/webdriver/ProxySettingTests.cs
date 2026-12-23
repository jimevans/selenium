// <copyright file="ProxySettingTests.cs" company="Selenium Committers">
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
using BenderProxy;
using BenderProxy.Writers;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.IE;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ProxySettingTests : DriverTestFixture
{
    // Browsers send loopback addresses straight to the server whatever the PAC file says, and .invalid
    // names never resolve, so this page loads only if the proxy the PAC file names answers it.
    private const string ProxyOnlyPage = "http://proxied.invalid/common/simpleTest.html";

    private IWebDriver localDriver;
    private ProxyServer proxyServer;

    [SetUp]
    public void RestartOriginalDriver()
    {
        proxyServer = new ProxyServer();
    }

    [TearDown]
    public void QuitAdditionalDriver()
    {
        if (localDriver != null)
        {
            localDriver.Dispose();
            localDriver = null;
        }

        if (proxyServer != null)
        {
            proxyServer.Quit();
            proxyServer = null;
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "SafariDriver does not support setting proxy")]
    public async Task CanConfigureManualHttpProxy()
    {
        proxyServer.EnableLogResourcesOnResponse();
        Proxy proxyToUse = proxyServer.AsProxy();
        await InitLocalDriver(proxyToUse);

        await localDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(proxyServer.HasBeenCalled("simpleTest.html"), Is.True);
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "SafariDriver does not support setting proxy")]
    public async Task CanConfigureNoProxy()
    {
        proxyServer.EnableLogResourcesOnResponse();
        Proxy proxyToUse = proxyServer.AsProxy();
        proxyToUse.AddBypassAddresses(Urls.HostName);

        if (await TestUtilities.IsInternetExplorer(Driver))
        {
            proxyToUse.AddBypassAddress("<-localhost>");
        }

        await InitLocalDriver(proxyToUse);

        await localDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(proxyServer.HasBeenCalled("simpleTest.html"), Is.False);

        // The test server listens only on loopback, so a second loopback name stands in for another host.
        await localDriver.Navigate().GoToUrlAsync(Urls.WhereElseIs("simpleTest.html"));
        Assert.That(proxyServer.HasBeenCalled("simpleTest.html"), Is.True);
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "SafariDriver does not support setting proxy")]
    public async Task CanConfigureProxyThroughAutoConfigFile()
    {
        StringBuilder pacFileContentBuilder = new StringBuilder();
        pacFileContentBuilder.AppendLine("function FindProxyForURL(url, host) {");
        pacFileContentBuilder.AppendFormat("  return 'PROXY {0}';\n", proxyServer.BaseUrl);
        pacFileContentBuilder.AppendLine("}");
        string pacFileContent = pacFileContentBuilder.ToString();

        using (ProxyAutoConfigServer pacServer = new ProxyAutoConfigServer(pacFileContent))
        {
            proxyServer.EnableContentOverwriteOnRequest();
            Proxy proxyToUse = new Proxy();
            proxyToUse.ProxyAutoConfigUrl = string.Format("http://{0}:{1}/proxy.pac", pacServer.HostName, pacServer.Port);
            await InitLocalDriver(proxyToUse);
            await localDriver.Navigate().GoToUrlAsync(ProxyOnlyPage);
            Assert.That(await (await localDriver.FindElementAsync(By.TagName("h3"))).GetTextAsync(), Is.EqualTo("Hello, world!"));
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "SafariDriver does not support setting proxy")]
    public async Task CanUseAutoConfigFileThatOnlyProxiesCertainHosts()
    {
        StringBuilder pacFileContentBuilder = new StringBuilder();
        pacFileContentBuilder.AppendLine("function FindProxyForURL(url, host) {");
        pacFileContentBuilder.AppendFormat("  if (url.indexOf('{0}') != -1) {{\n", new Uri(ProxyOnlyPage).Host);
        pacFileContentBuilder.AppendFormat("    return 'PROXY {0}';\n", proxyServer.BaseUrl);
        pacFileContentBuilder.AppendLine("  }");
        pacFileContentBuilder.AppendLine("  return 'DIRECT';");
        pacFileContentBuilder.AppendLine("}");
        string pacFileContent = pacFileContentBuilder.ToString();

        using (ProxyAutoConfigServer pacServer = new ProxyAutoConfigServer(pacFileContent))
        {
            proxyServer.EnableContentOverwriteOnRequest();
            Proxy proxyToUse = new Proxy();
            proxyToUse.ProxyAutoConfigUrl = string.Format("http://{0}:{1}/proxy.pac", pacServer.HostName, pacServer.Port);
            await InitLocalDriver(proxyToUse);
            await localDriver.Navigate().GoToUrlAsync(ProxyOnlyPage);
            Assert.That(await (await localDriver.FindElementAsync(By.TagName("h3"))).GetTextAsync(), Is.EqualTo("Hello, world!"));
            await localDriver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
            Assert.That(await (await localDriver.FindElementAsync(By.TagName("h1"))).GetTextAsync(), Is.EqualTo("Heading"));
        }
    }

    protected override void ConfigureDriverOptions(DriverOptions options)
    {
        if (options is InternetExplorerOptions ieOptions)
        {
            ieOptions.EnsureCleanSession = true;
        }

        if (options is FirefoxOptions firefoxOptions)
        {
            firefoxOptions.SetPreference("network.proxy.allow_hijacking_localhost", true);
        }
    }

    private async Task InitLocalDriver(Proxy proxy)
    {
        await CloseDriverAsync();
        if (localDriver != null)
        {
            await localDriver.QuitAsync();
        }

        ProxyOptions options = new ProxyOptions();
        options.Proxy = proxy;
        localDriver = await CreateDriverInstanceAsync(options);
    }

    private class ProxyOptions : DriverOptions
    {
        public override void AddAdditionalOption(string capabilityName, object capabilityValue)
        {
        }

        public override ICapabilities ToCapabilities()
        {
            return null;
        }
    }

    private class ProxyAutoConfigServer : IDisposable
    {
        private const int Attempts = 5;

        private readonly string pacFileContent;
        private readonly HttpListener listener;
        private readonly Thread listenerThread;
        private bool disposedValue = false; // To detect redundant calls
        private volatile bool keepRunning = true;

        public ProxyAutoConfigServer(string pacFileContent)
            : this(pacFileContent, "localhost")
        {
        }

        public ProxyAutoConfigServer(string pacFileContent, string hostName)
        {
            this.pacFileContent = pacFileContent;
            HostName = hostName;

            // The browser asks for the file as soon as it starts, so listen before the driver can be created.
            this.listener = StartListening(hostName, out int port);
            Port = port;
            this.listenerThread = new Thread(Listen) { IsBackground = true };
            this.listenerThread.Start();
        }

        public string HostName { get; }

        public int Port { get; }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    // Stopping the listener wakes the thread blocked in GetContext, so it can see keepRunning.
                    this.keepRunning = false;
                    this.listener.Stop();
                    this.listenerThread.Join(TimeSpan.FromSeconds(5));
                }

                disposedValue = true;
            }
        }

        private static HttpListener StartListening(string hostName, out int port)
        {
            // Another process can take a free port between finding it and listening on it, so try again with another.
            for (int attempt = 1; ; attempt++)
            {
                port = DetectEmptyPort();
                HttpListener candidate = new HttpListener();
                candidate.Prefixes.Add("http://" + hostName + ":" + port.ToString() + "/");
                try
                {
                    candidate.Start();
                    return candidate;
                }
                catch (HttpListenerException) when (attempt < Attempts)
                {
                    candidate.Close();
                }
            }
        }

        private static int DetectEmptyPort()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            var port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        private void ProcessContext(HttpListenerContext context)
        {
            // Every response is closed, so the browser never waits on one, whatever it asks for.
            using HttpListenerResponse response = context.Response;
            if (!context.Request.Url.AbsoluteUri.Contains("proxy.pac", StringComparison.InvariantCultureIgnoreCase))
            {
                response.StatusCode = 404;
                return;
            }

            byte[] pacFileBuffer = Encoding.ASCII.GetBytes(this.pacFileContent);
            response.ContentType = "application/x-javascript-config";
            response.ContentLength64 = pacFileBuffer.LongLength;
            response.ContentEncoding = Encoding.ASCII;
            response.StatusCode = 200;
            response.OutputStream.Write(pacFileBuffer, 0, pacFileBuffer.Length);
        }

        private void Listen()
        {
            while (this.keepRunning)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();
                    this.ProcessContext(context);
                }
                catch (HttpListenerException)
                {
                    // Either Dispose stopped the listener, which the loop notices, or the browser dropped a request.
                }
                catch (Exception ex) when (!this.keepRunning && (ex is ObjectDisposedException || ex is InvalidOperationException))
                {
                    // Dispose stopped the listener.
                    break;
                }
            }
        }
    }

    private class ProxyServer
    {
        private readonly List<string> uris = new List<string>();

        public ProxyServer()
            : this("127.0.0.1")
        {

        }

        public ProxyServer(string hostName)
        {
            HostName = hostName;
            Server = new HttpProxyServer(HostName, new HttpProxy());
            Server.Start().WaitOne();
            Port = Server.ProxyEndPoint.Port;
            // this.Server.Log += OnServerLog;
        }

        public string BaseUrl => string.Format("{0}:{1}", HostName, Port);

        public HttpProxyServer Server { get; }

        public string HostName { get; } = string.Empty;

        public int Port { get; }

        public void EnableLogResourcesOnResponse()
        {
            Server.Proxy.OnResponseSent = this.LogRequestedResources;
        }

        public void DisableLogResourcesOnResponse()
        {
            Server.Proxy.OnResponseSent = null;
        }

        public void EnableContentOverwriteOnRequest()
        {
            Server.Proxy.OnRequestReceived = this.OverwriteRequestedContent;
        }

        public void DisableContentOverwriteOnRequest()
        {
            Server.Proxy.OnRequestReceived = null;
        }

        public bool HasBeenCalled(string resourceName)
        {
            return this.uris.Contains(resourceName);
        }

        public void Quit()
        {
            Server.Proxy.OnResponseSent = null;
            Server.Stop();
        }

        public Proxy AsProxy()
        {
            Proxy proxy = new Proxy();
            proxy.HttpProxy = this.BaseUrl;
            proxy.AddBypassAddress("<-loopback>");
            return proxy;
        }

        private void OnServerLog(object sender, BenderProxy.Logging.LogEventArgs e)
        {
            Console.WriteLine(e.LogMessage);
        }

        private void LogRequestedResources(ProcessingContext context)
        {
            string[] parts = context.RequestHeader.RequestURI.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 0)
            {
                string finalPart = parts[parts.Length - 1];
                uris.Add(finalPart);
            }
        }

        private void OverwriteRequestedContent(ProcessingContext context)
        {
            StringBuilder pageContentBuilder = new StringBuilder("<!DOCTYPE html>");
            pageContentBuilder.AppendLine("<html>");
            pageContentBuilder.AppendLine("<head>");
            pageContentBuilder.AppendLine("  <title>Hello</title>");
            pageContentBuilder.AppendLine("</head>");
            pageContentBuilder.AppendLine("<body>");
            pageContentBuilder.AppendLine("  <h3>Hello, world!</h3>");
            pageContentBuilder.AppendLine("</body>");
            pageContentBuilder.AppendLine("</html>");
            string pageContent = pageContentBuilder.ToString();

            context.StopProcessing();
            MemoryStream responseStream = new MemoryStream(Encoding.UTF8.GetBytes(pageContent));
            var responseHeader = new BenderProxy.Headers.HttpResponseHeader(200, "OK", "1.1");
            responseHeader.EntityHeaders.ContentType = "text/html";
            responseHeader.EntityHeaders.ContentEncoding = "utf-8";
            responseHeader.EntityHeaders.ContentLength = responseStream.Length;
            new HttpResponseWriter(context.ClientStream).Write(responseHeader, responseStream, responseStream.Length);
        }
    }
}
