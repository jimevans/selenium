// <copyright file="PageServer.cs" company="Selenium Committers">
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

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace OpenQA.Selenium.Aot;

/// <summary>
/// Serves the test page, because cookies and network events need a real address.
/// </summary>
internal sealed class PageServer : IDisposable
{
    private const string Page = """
        <!DOCTYPE html>
        <title>AOT</title>
        <h1 class="heading">Native</h1>
        <form><input id="name" value="old"><input id="agree" type="checkbox"></form>
        <select id="color"><option value="r">Red</option><option value="g">Green</option></select>
        <button id="alert" onclick="window.answer = prompt('Name?', 'nobody')">Ask</button>
        <p id="hidden" style="display: none">Hidden</p>
        <a href="#end">A link</a>
        <iframe id="frame" srcdoc="<p id='inner'>Inside</p>"></iframe>
        """;

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public PageServer()
    {
        this.listener.Start();
        _ = this.AcceptAsync();
    }

    public string Address => $"http://{this.listener.LocalEndpoint}/";

    public void Dispose()
    {
        this.listener.Dispose();
    }

    private static async Task AnswerAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                using StreamReader reader = new(client.GetStream());
                string? line = await reader.ReadLineAsync();
                while (!string.IsNullOrEmpty(line))
                {
                    line = await reader.ReadLineAsync();
                }

                // Browsers open some connections that they never use.
                if (line is not null)
                {
                    string head = $"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {Encoding.UTF8.GetByteCount(Page)}\r\nConnection: close\r\n\r\n";
                    await client.GetStream().WriteAsync(Encoding.UTF8.GetBytes(head + Page));
                }
            }
            catch (IOException)
            {
                // The browser closed the connection.
            }
        }
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                _ = AnswerAsync(await this.listener.AcceptTcpClientAsync());
            }
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            // The server was stopped.
        }
    }
}
