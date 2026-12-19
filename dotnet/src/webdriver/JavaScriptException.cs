// <copyright file="JavaScriptException.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace OpenQA.Selenium;

/// <summary>
/// Represents exceptions that are thrown when an error occurs during execution of JavaScript.
/// </summary>
[Serializable]
public class JavaScriptException : WebDriverException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JavaScriptException"/> class.
    /// </summary>
    public JavaScriptException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="JavaScriptException"/> class with
    /// a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public JavaScriptException(string? message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="JavaScriptException"/> class with
    /// a specified error message and a reference to the inner exception that is the
    /// cause of this exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception,
    /// or <see langword="null"/> if no inner exception is specified.</param>
    public JavaScriptException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="JavaScriptException"/> class with
    /// a specified error message and the stack frames of the script that failed.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="scriptStackTrace">The stack frames of the script, innermost first,
    /// or <see langword="null"/> if they are not known.</param>
    public JavaScriptException(string? message, IEnumerable<StackTraceElement>? scriptStackTrace)
        : base(message)
    {
        if (scriptStackTrace is not null)
        {
            this.ScriptStackTrace = new ReadOnlyCollection<StackTraceElement>(new List<StackTraceElement>(scriptStackTrace));
        }
    }

    /// <summary>
    /// Gets the stack frames of the script that failed, innermost first. The list is empty when
    /// the driver did not report them, as classic WebDriver over HTTP does not.
    /// </summary>
    /// <remarks>
    /// Line and column numbers count from 1. For frames in the script itself, they are where the
    /// browser placed the script when it ran it, which may not match the lines of the script text.
    /// </remarks>
    public ReadOnlyCollection<StackTraceElement> ScriptStackTrace { get; } = new ReadOnlyCollection<StackTraceElement>([]);

    /// <summary>
    /// Gets the stack trace of the exception: the frames of the script that failed, if they are known,
    /// followed by the frames of the .NET code that ran it.
    /// </summary>
    public override string? StackTrace
    {
        get
        {
            if (this.ScriptStackTrace.Count == 0)
            {
                return base.StackTrace;
            }

            StringBuilder builder = new StringBuilder();
            foreach (StackTraceElement frame in this.ScriptStackTrace)
            {
                string name = string.IsNullOrEmpty(frame.MethodName) ? "<anonymous>" : frame.MethodName;
                builder.AppendFormat(CultureInfo.InvariantCulture, "   at {0} ({1}:{2}:{3})", name, frame.FileName, frame.LineNumber, frame.ColumnNumber);
                builder.AppendLine();
            }

            builder.Append(base.StackTrace);
            return builder.ToString();
        }
    }
}
