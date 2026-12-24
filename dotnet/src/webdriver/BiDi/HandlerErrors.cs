// <copyright file="HandlerErrors.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Internal.Logging;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Keeps the exceptions thrown by the user's handlers until a driver command can throw them.
/// </summary>
internal sealed class HandlerErrors
{
    private static readonly ILogger _logger = Log.GetLogger<HandlerErrors>();

    private readonly object errorLock = new();
    private readonly List<Exception> errors = [];
    private readonly string subject;

    /// <summary>
    /// Initializes a new instance of the <see cref="HandlerErrors"/> class.
    /// </summary>
    /// <param name="subject">What fails, for messages, such as "A network handler".</param>
    public HandlerErrors(string subject)
    {
        this.subject = subject;
    }

    /// <summary>
    /// Gets a value indicating whether an exception is waiting to be thrown.
    /// </summary>
    public bool HasAny
    {
        get
        {
            lock (this.errorLock)
            {
                return this.errors.Count > 0;
            }
        }
    }

    /// <summary>
    /// Keeps an exception.
    /// </summary>
    /// <param name="error">The exception.</param>
    public void Add(Exception error)
    {
        _logger.Warn($"{this.subject} failed: {error.Message}");
        lock (this.errorLock)
        {
            this.errors.Add(error);
        }
    }

    /// <summary>
    /// Throws the exceptions kept so far, if there are any, and forgets them.
    /// </summary>
    /// <exception cref="WebDriverException">If a handler has thrown an exception, which is the inner exception.</exception>
    public void ThrowIfAny()
    {
        if (this.Take() is { } error)
        {
            throw error;
        }
    }

    /// <summary>
    /// Forgets the exceptions kept so far, and gives them to the caller to throw.
    /// </summary>
    /// <returns>An exception that holds them, or <see langword="null"/> if there are none.</returns>
    public WebDriverException? Take()
    {
        Exception error;
        lock (this.errorLock)
        {
            if (this.errors.Count == 0)
            {
                return null;
            }

            error = this.errors.Count == 1 ? this.errors[0] : new AggregateException(this.errors);
            this.errors.Clear();
        }

        return new WebDriverException($"{this.subject} failed: {error.Message}", error);
    }
}
