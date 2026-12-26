// <copyright file="ProcessOutputRecorder.cs" company="Selenium Committers">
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
using System.Text;

namespace OpenQA.Selenium.Internal;

/// <summary>
/// Keeps the last lines that a process writes, to explain why it exited.
/// </summary>
internal sealed class ProcessOutputRecorder
{
    private const int MaximumLines = 20;

    private readonly Process process;
    private readonly Queue<string> outputLines = new();
    private readonly Queue<string> errorLines = new();
    private readonly TaskCompletionSource<bool> outputEnded = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> errorEnded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessOutputRecorder"/> class, and starts recording.
    /// </summary>
    /// <param name="process">The process, whose output streams must be redirected.</param>
    public ProcessOutputRecorder(Process process)
    {
        this.process = process;
        this.process.OutputDataReceived += this.OnOutputDataReceived;
        this.process.ErrorDataReceived += this.OnErrorDataReceived;
    }

    /// <summary>
    /// Stops recording.
    /// </summary>
    public void Stop()
    {
        this.process.OutputDataReceived -= this.OnOutputDataReceived;
        this.process.ErrorDataReceived -= this.OnErrorDataReceived;
    }

    /// <summary>
    /// Waits for the output of a process that has exited to be read to its end.
    /// </summary>
    /// <param name="timeout">The time to wait. A child of the process can hold the streams open after it exits.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task WaitForEndAsync(TimeSpan timeout)
    {
        Task ended = Task.WhenAll(this.outputEnded.Task, this.errorEnded.Task);
        await Task.WhenAny(ended, Task.Delay(timeout)).ConfigureAwait(false);
    }

    /// <summary>
    /// Describes the recorded output, starting with the error stream because it usually holds the reason.
    /// </summary>
    /// <returns>The recorded lines, or an empty string if there are none.</returns>
    public string Describe()
    {
        StringBuilder description = new();
        AppendLines(description, "Standard error", this.errorLines);
        AppendLines(description, "Standard output", this.outputLines);
        return description.ToString();
    }

    private static void AppendLines(StringBuilder description, string streamName, Queue<string> lines)
    {
        lock (lines)
        {
            if (lines.Count == 0)
            {
                return;
            }

            description.AppendLine().Append(streamName).Append(':');
            foreach (string line in lines)
            {
                description.AppendLine().Append("  ").Append(line);
            }
        }
    }

    private static void Record(string? line, Queue<string> lines, TaskCompletionSource<bool> ended)
    {
        if (line is null)
        {
            ended.TrySetResult(true);
            return;
        }

        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        lock (lines)
        {
            lines.Enqueue(line);
            if (lines.Count > MaximumLines)
            {
                lines.Dequeue();
            }
        }
    }

    private void OnOutputDataReceived(object sender, DataReceivedEventArgs args)
    {
        Record(args.Data, this.outputLines, this.outputEnded);
    }

    private void OnErrorDataReceived(object sender, DataReceivedEventArgs args)
    {
        Record(args.Data, this.errorLines, this.errorEnded);
    }
}
