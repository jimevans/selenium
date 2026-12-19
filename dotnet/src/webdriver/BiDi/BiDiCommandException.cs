// <copyright file="BiDiCommandException.cs" company="Selenium Committers">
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
/// Carries a classic WebDriver error from the code that detects it to <see cref="BiDiCommandExecutor"/>,
/// which turns it into a <see cref="Response"/>.
/// </summary>
internal sealed class BiDiCommandException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BiDiCommandException"/> class.
    /// </summary>
    /// <param name="error">The error code, as defined by the classic WebDriver specification.</param>
    /// <param name="message">The error message.</param>
    /// <param name="promptText">The message of the open prompt, if that is what caused the error.</param>
    public BiDiCommandException(string error, string message, string? promptText = null)
        : base(message)
    {
        this.Error = error;
        this.PromptText = promptText;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BiDiCommandException"/> class for a script that failed.
    /// </summary>
    /// <param name="error">The error code, as defined by the classic WebDriver specification.</param>
    /// <param name="message">The error message.</param>
    /// <param name="scriptFrames">The stack frames of the script, innermost first, each with the keys classic error responses use.</param>
    public BiDiCommandException(string error, string message, List<Dictionary<string, object?>> scriptFrames)
        : this(error, message)
    {
        this.ScriptFrames = scriptFrames;
    }

    /// <summary>
    /// Gets the error code, as defined by the classic WebDriver specification.
    /// </summary>
    public string Error { get; }

    /// <summary>
    /// Gets the message of the open prompt, if that is what caused the error.
    /// </summary>
    public string? PromptText { get; }

    /// <summary>
    /// Gets the stack frames of the script that failed, if that is what caused the error.
    /// </summary>
    public List<Dictionary<string, object?>>? ScriptFrames { get; }
}
