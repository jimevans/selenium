// <copyright file="JavaScriptError.cs" company="Selenium Committers">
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
/// An exception that a page's script threw and did not catch.
/// </summary>
public sealed class JavaScriptError
{
    internal JavaScriptError(string message, string stackTrace, string? windowHandle, DateTimeOffset timestamp)
    {
        this.Message = message;
        this.StackTrace = stackTrace;
        this.WindowHandle = windowHandle;
        this.Timestamp = timestamp;
    }

    /// <summary>
    /// Gets the message of the exception.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets the stack trace of the exception, one frame on each line, or an empty string if the browser gave none.
    /// </summary>
    public string StackTrace { get; }

    /// <summary>
    /// Gets the handle of the window the exception came from, which for a frame is the window that contains it, or
    /// <see langword="null"/> if it came from no window, as from a worker.
    /// </summary>
    public string? WindowHandle { get; }

    /// <summary>
    /// Gets when the exception was thrown.
    /// </summary>
    public DateTimeOffset Timestamp { get; }
}
