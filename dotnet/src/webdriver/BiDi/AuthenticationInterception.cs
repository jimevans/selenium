// <copyright file="AuthenticationInterception.cs" company="Selenium Committers">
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

using WebDriverBiDi;
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the handlers of authentication challenges.
/// </summary>
internal sealed class AuthenticationInterception
{
    private readonly BiDiSession session;
    private readonly NetworkErrors errors;
    private readonly NetworkAnswer answer;

    public AuthenticationInterception(BiDiSession session, NetworkErrors errors, NetworkAnswer answer)
    {
        this.session = session;
        this.errors = errors;
        this.answer = answer;
        this.Handlers = new NetworkHandlerRegistry<AuthenticationChallenge>(session, InterceptPhase.AuthRequired);
        session.Connection.Network.OnAuthRequired.AddObserver(this.HandleAsync, ObservableEventHandlerOptions.RunHandlerAsynchronously);
    }

    /// <summary>
    /// Gets the handlers.
    /// </summary>
    public NetworkHandlerRegistry<AuthenticationChallenge> Handlers { get; }

    private async Task HandleAsync(AuthRequiredEventArgs networkEvent)
    {
        if (!networkEvent.IsBlocked)
        {
            return;
        }

        IReadOnlyList<NetworkRegistration<AuthenticationChallenge>>? handlers = await this.Handlers.FindAsync(networkEvent).ConfigureAwait(false);
        if (handlers is not null)
        {
            // Handlers must not run on the thread that delivers events, which commands depend on.
            await Task.Run(() => this.RunAsync(networkEvent, handlers)).ConfigureAwait(false);
        }
    }

    private async Task RunAsync(AuthRequiredEventArgs networkEvent, IReadOnlyList<NetworkRegistration<AuthenticationChallenge>> handlers)
    {
        string requestId = networkEvent.Request.RequestId;
        AuthChallenge? details = networkEvent.Response.AuthChallenges?.FirstOrDefault();
        AuthenticationChallenge challenge = new(
            NetworkConverter.ReadRequest(networkEvent, this.session.State),
            NetworkConverter.ReadResponse(networkEvent.Response),
            details?.Scheme,
            details?.Realm);
        try
        {
            foreach (NetworkRegistration<AuthenticationChallenge> handler in handlers)
            {
                await NetworkHandlerScope.RunAsync(handler.Callback, challenge).ConfigureAwait(false);
                if (challenge.Settlement.GetDecision() != NetworkDisposition.None)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            // Browsers do not let a request be failed at this point.
            challenge.Settlement.Close();
            this.errors.Add(ex);
            await this.answer.TryAsync(() => this.AnswerAsync(requestId, ContinueWithAuthActionType.Cancel, null)).ConfigureAwait(false);
            return;
        }

        NetworkDisposition decision = challenge.Settlement.Close();
        ContinueWithAuthActionType action = decision switch
        {
            NetworkDisposition.Authenticate => ContinueWithAuthActionType.ProvideCredentials,
            NetworkDisposition.Cancel => ContinueWithAuthActionType.Cancel,
            _ => ContinueWithAuthActionType.Default,
        };
        AuthCredentials? credentials = challenge.Credentials is { } given ? new AuthCredentials(given.UserName!, given.Password!) : null;
        await this.answer.SendAsync(() => this.AnswerAsync(requestId, action, credentials), () => this.AnswerAsync(requestId, ContinueWithAuthActionType.Cancel, null)).ConfigureAwait(false);
    }

    private Task AnswerAsync(string requestId, ContinueWithAuthActionType action, AuthCredentials? credentials)
    {
        ContinueWithAuthCommandParameters command = new(requestId) { Action = action };
        if (credentials is not null)
        {
            command.Credentials = credentials;
        }

        return this.session.Connection.Network.ContinueWithAuthAsync(command);
    }
}
