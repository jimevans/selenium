// <copyright file="ConsoleMessage.cs" company="Selenium Committers">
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
/// A message that a page wrote to its console.
/// </summary>
public sealed class ConsoleMessage
{
    internal ConsoleMessage(ConsoleMessageLevel level, string text, string type, IReadOnlyList<object?> arguments, string? windowHandle, DateTimeOffset timestamp)
    {
        this.Level = level;
        this.Text = text;
        this.Type = type;
        this.Arguments = arguments;
        this.WindowHandle = windowHandle;
        this.Timestamp = timestamp;
    }

    /// <summary>
    /// Gets the level of the message.
    /// </summary>
    public ConsoleMessageLevel Level { get; }

    /// <summary>
    /// Gets the text of the message, as the browser formats its arguments.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the console method that wrote the message, such as "log", "warn" or "table".
    /// </summary>
    public string Type { get; }

    /// <summary>
    /// Gets the arguments of the console method, converted as the result of
    /// <see cref="IScript.ExecuteAsync(string, object?[])"/> is. An argument with no such conversion, such as a text
    /// node, is <see langword="null"/>.
    /// </summary>
    public IReadOnlyList<object?> Arguments { get; }

    /// <summary>
    /// Gets the handle of the window the message came from, which for a frame is the window that contains it, or
    /// <see langword="null"/> if it came from no window, as from a worker.
    /// </summary>
    public string? WindowHandle { get; }

    /// <summary>
    /// Gets when the message was written.
    /// </summary>
    public DateTimeOffset Timestamp { get; }
}
