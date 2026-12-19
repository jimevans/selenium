// <copyright file="CommandHandler.cs" company="Selenium Committers">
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
/// Runs one classic command and returns its result in the shape classic WebDriver uses.
/// </summary>
/// <param name="parameters">The parameters of the command.</param>
/// <param name="cancellationToken">A token that cancels the wait.</param>
/// <returns>A task whose result is the value of the response.</returns>
internal delegate Task<object?> CommandHandler(Dictionary<string, object?> parameters, CancellationToken cancellationToken);
