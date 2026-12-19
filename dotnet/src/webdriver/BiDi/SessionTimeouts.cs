// <copyright file="SessionTimeouts.cs" company="Selenium Committers">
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

using System.Diagnostics;
using System.Globalization;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The timeouts of a session. Over BiDi the client applies them, so they are only kept here.
/// </summary>
internal sealed class SessionTimeouts
{
    /// <summary>
    /// How long to wait between attempts while an implicit wait lasts.
    /// </summary>
    public static readonly TimeSpan ImplicitWaitInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// Gets how long to go on looking for an element, or <see langword="null"/> for no limit.
    /// </summary>
    public TimeSpan? ImplicitWait { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets how long to wait for a page to load, or <see langword="null"/> for no limit.
    /// </summary>
    public TimeSpan? PageLoad { get; private set; } = TimeSpan.FromSeconds(300);

    /// <summary>
    /// Gets how long to wait for a script, or <see langword="null"/> for no limit.
    /// </summary>
    public TimeSpan? Script { get; private set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Changes the timeouts that are present in a set of values.
    /// </summary>
    /// <param name="parameters">The timeouts in milliseconds, under their classic names.</param>
    /// <exception cref="BiDiCommandException">If a timeout is not valid.</exception>
    public void Update(Dictionary<string, object?> parameters)
    {
        if (parameters.TryGetValue("implicit", out object? implicitValue))
        {
            this.ImplicitWait = ReadTimeout(implicitValue, "implicit");
        }

        if (parameters.TryGetValue("pageLoad", out object? pageLoadValue))
        {
            this.PageLoad = ReadTimeout(pageLoadValue, "page load");
        }

        if (parameters.TryGetValue("script", out object? scriptValue))
        {
            this.Script = ReadTimeout(scriptValue, "script");
        }
    }

    /// <summary>
    /// Tells whether the implicit wait has run out.
    /// </summary>
    /// <param name="elapsed">The time since the wait began.</param>
    /// <returns><see langword="true"/> if there is a limit and the time has reached it.</returns>
    public bool ImplicitWaitHasExpired(Stopwatch elapsed)
    {
        return this.ImplicitWait is { } limit && elapsed.Elapsed >= limit;
    }

    /// <summary>
    /// Returns the timeouts in milliseconds, under their classic names.
    /// </summary>
    /// <returns>The timeouts.</returns>
    public Dictionary<string, object?> ToDictionary()
    {
        return new Dictionary<string, object?>
        {
            ["implicit"] = this.ImplicitWait?.TotalMilliseconds,
            ["pageLoad"] = this.PageLoad?.TotalMilliseconds,
            ["script"] = this.Script?.TotalMilliseconds,
        };
    }

    private static TimeSpan? ReadTimeout(object? value, string name)
    {
        if (value is null)
        {
            return null;
        }

        double milliseconds = Convert.ToDouble(value, CultureInfo.InvariantCulture);
        if (milliseconds < 0 || milliseconds > 9007199254740991)
        {
            throw new BiDiCommandException(WebDriverError.InvalidArgument, $"invalid argument: the {name} timeout must be a number of milliseconds, zero or more");
        }

        // Timers cannot wait longer than this, which is about 24 days.
        return TimeSpan.FromMilliseconds(Math.Min(milliseconds, int.MaxValue - 1));
    }
}
