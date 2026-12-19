// <copyright file="NetworkObserver.cs" company="Selenium Committers">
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

using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Reports network traffic without pausing it.
/// </summary>
internal sealed class NetworkObserver
{
    private readonly BiDiSession session;
    private readonly NetworkErrors errors;
    private readonly object queueLock = new();
    private Task queue = Task.CompletedTask;
    private bool isActive;

    public NetworkObserver(BiDiSession session, NetworkErrors errors)
    {
        this.session = session;
        this.errors = errors;
        session.Connection.Network.OnBeforeRequestSent.AddObserver(this.ReportRequest);
        session.Connection.Network.OnResponseCompleted.AddObserver(this.ReportResponse);
    }

    /// <summary>
    /// Occurs when the browser sends a request.
    /// </summary>
    public event Action<NetworkRequestSentEventArgs>? RequestSent;

    /// <summary>
    /// Occurs when the browser has received a response.
    /// </summary>
    public event Action<NetworkResponseReceivedEventArgs>? ResponseReceived;

    /// <summary>
    /// Starts raising events. The session must already receive those they are based on.
    /// </summary>
    public void Start()
    {
        lock (this.queueLock)
        {
            this.isActive = true;
        }
    }

    /// <summary>
    /// Stops raising events.
    /// </summary>
    /// <returns>A task that completes when those already received have been raised.</returns>
    public Task StopAsync()
    {
        lock (this.queueLock)
        {
            this.isActive = false;
            return this.queue;
        }
    }

    private static Dictionary<string, string> CreateDictionary(NetworkHeaders headers)
    {
        Dictionary<string, string> result = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, string> header in headers)
        {
            result[header.Key] = headers[header.Key]!;
        }

        return result;
    }

    private void ReportRequest(BeforeRequestSentEventArgs networkEvent)
    {
        this.Enqueue(() =>
        {
            NetworkRequestInfo request = NetworkConverter.ReadRequest(networkEvent, this.session.State);
            this.RequestSent?.Invoke(new NetworkRequestSentEventArgs(new HttpRequestData
            {
                RequestId = request.Id,
                Url = request.Url,
                Method = request.Method,
                Headers = CreateDictionary(request.Headers),
            }));
        });
    }

    private void ReportResponse(ResponseCompletedEventArgs networkEvent)
    {
        this.Enqueue(() =>
        {
            NetworkResponseInfo response = NetworkConverter.ReadResponse(networkEvent.Response);
            HttpResponseData data = new()
            {
                RequestId = networkEvent.Request.RequestId,
                Url = response.Url,
                StatusCode = response.StatusCode,
                ResourceType = networkEvent.Request.Destination,
            };
            foreach (KeyValuePair<string, string> header in CreateDictionary(response.Headers))
            {
                data.Headers[header.Key] = header.Value;
            }

            this.ResponseReceived?.Invoke(new NetworkResponseReceivedEventArgs(data));
        });
    }

    private void Enqueue(Action report)
    {
        lock (this.queueLock)
        {
            if (!this.isActive)
            {
                return;
            }

            // Subscribers must not run on the thread that delivers events, but they do expect them in order.
            this.queue = this.queue.ContinueWith(_ => this.Run(report), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }
    }

    private void Run(Action report)
    {
        try
        {
            report();
        }
        catch (Exception ex)
        {
            this.errors.Add(ex);
        }
    }
}
