// <copyright file="EmptyErrorPage.cs" company="Selenium Committers">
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
/// A server error that came without a page. Chrome shows a page of its own for it, but goes on reporting the address
/// of the page before.
/// </summary>
/// <param name="WindowId">The window that shows the error.</param>
/// <param name="ActivityCount">The activity count of the window when that happened.</param>
/// <param name="Url">The address that was requested.</param>
internal sealed record EmptyErrorPage(string WindowId, long ActivityCount, string Url);
