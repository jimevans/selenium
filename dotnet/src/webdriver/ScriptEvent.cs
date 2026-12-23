// <copyright file="ScriptEvent.cs" company="Selenium Committers">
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
/// A value that the script of an event handler emitted.
/// </summary>
public sealed class ScriptEvent
{
    internal ScriptEvent(object? value, string? windowHandle)
    {
        this.Value = value;
        this.WindowHandle = windowHandle;
    }

    /// <summary>
    /// Gets the value, converted as the result of <see cref="IScript.ExecuteAsync(string, object?[])"/> is: a DOM
    /// element becomes an <see cref="IWebElement"/>.
    /// </summary>
    public object? Value { get; }

    /// <summary>
    /// Gets the handle of the window the value was emitted in, which for a frame is the window that contains it, or
    /// <see langword="null"/> if it was emitted in no window, as in a worker.
    /// </summary>
    public string? WindowHandle { get; }
}
