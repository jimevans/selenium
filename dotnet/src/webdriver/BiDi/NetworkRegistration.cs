// <copyright file="NetworkRegistration.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// A network handler and what the browser needs for it.
/// </summary>
/// <typeparam name="TEvent">The type of event that the handler takes.</typeparam>
/// <param name="Handle">What the user removes the handler with.</param>
/// <param name="Order">The position in which the handler was added.</param>
/// <param name="Callback">The handler.</param>
/// <param name="InterceptId">The ID of the intercept that pauses traffic for the handler.</param>
/// <param name="CollectorId">The ID of the collector that keeps request bodies for the handler, if it reads them.</param>
/// <param name="UserContext">The only user context that the handler is for, if any.</param>
internal sealed record NetworkRegistration<TEvent>(
    NetworkHandler Handle,
    long Order,
    Func<TEvent, Task> Callback,
    string InterceptId,
    string? CollectorId,
    string? UserContext);
