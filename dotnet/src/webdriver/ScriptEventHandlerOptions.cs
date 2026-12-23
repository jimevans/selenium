// <copyright file="ScriptEventHandlerOptions.cs" company="Selenium Committers">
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
/// Chooses where the script of an event handler runs.
/// </summary>
public class ScriptEventHandlerOptions : ScriptHandlerOptions
{
    /// <summary>
    /// Gets or sets the name of the sandbox to run the script in. By default it runs in the page itself.
    /// </summary>
    public string? Sandbox { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the script runs only in the documents already loaded, and not in
    /// those that load later.
    /// </summary>
    public bool LoadedDocumentsOnly { get; set; }
}
