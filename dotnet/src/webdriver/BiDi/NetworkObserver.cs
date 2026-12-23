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
    private readonly EventQueue events;
    private readonly ObservableEventSource<NetworkRequestSentEventArgs> requestSent = new();
    private readonly ObservableEventSource<NetworkResponseReceivedEventArgs> responseReceived = new();

    public NetworkObserver(BiDiSession session, NetworkErrors errors)
    {
        this.session = session;
        this.events = new EventQueue(errors.Add);
        session.Connection.Network.OnBeforeRequestSent.AddObserver(this.ReportRequest);
        session.Connection.Network.OnResponseCompleted.AddObserver(this.ReportResponse);
    }

    /// <summary>
    /// Gets the event raised when the browser sends a request.
    /// </summary>
    public ObservableEvent<NetworkRequestSentEventArgs> RequestSent => this.requestSent.Event;

    /// <summary>
    /// Gets the event raised when the browser has received a response.
    /// </summary>
    public ObservableEvent<NetworkResponseReceivedEventArgs> ResponseReceived => this.responseReceived.Event;

    /// <summary>
    /// Starts raising events. The session must already receive those they are based on.
    /// </summary>
    public void Start()
    {
        this.events.Start();
    }

    /// <summary>
    /// Stops raising events.
    /// </summary>
    /// <returns>A task that completes when those already received have been raised.</returns>
    public Task StopAsync()
    {
        return this.events.StopAsync();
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
        this.events.Add(() =>
        {
            NetworkRequestInfo request = NetworkConverter.ReadRequest(networkEvent, this.session.State);
            return this.requestSent.NotifyAsync(new NetworkRequestSentEventArgs(new HttpRequestData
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
        this.events.Add(() =>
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

            return this.responseReceived.NotifyAsync(new NetworkResponseReceivedEventArgs(data));
        });
    }
}
