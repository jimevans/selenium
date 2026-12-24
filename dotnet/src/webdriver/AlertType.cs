// <copyright file="AlertType.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// The kinds of alert that a page can open.
/// </summary>
public enum AlertType
{
    /// <summary>
    /// A message, opened by <c>window.alert</c>.
    /// </summary>
    Alert,

    /// <summary>
    /// A question to accept or dismiss, opened by <c>window.confirm</c>.
    /// </summary>
    Confirm,

    /// <summary>
    /// A request for text, opened by <c>window.prompt</c>.
    /// </summary>
    Prompt,

    /// <summary>
    /// The question whether to leave a page, which the page can ask in a <c>beforeunload</c> handler. Accepting it
    /// leaves the page; dismissing it stays.
    /// </summary>
    BeforeUnload,
}
