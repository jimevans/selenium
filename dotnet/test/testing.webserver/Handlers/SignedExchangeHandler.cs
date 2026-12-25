// <copyright file="SignedExchangeHandler.cs" company="Selenium Committers">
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

using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace OpenQA.Selenium.Testing.WebServer.Handlers;

/// <summary>
/// Serves the start of a signed exchange (format b3): its magic, its fallback URL, and empty
/// signature and header lengths. The test server has no certificate that can sign an exchange,
/// so Chromium reports this one with an error, then loads the fallback URL.
/// </summary>
public static class SignedExchangeHandler
{
    public static IResult Handle(HttpContext context)
    {
        string path = context.Request.Path.Value ?? "/";
        string basePath = path.Contains("/signedExchange")
            ? path[..path.IndexOf("/signedExchange")]
            : "";
        byte[] fallbackUrl = Encoding.ASCII.GetBytes($"https://{context.Request.Host}{basePath}/simpleTest.html");

        var body = new List<byte>(Encoding.ASCII.GetBytes("sxg1-b3\0"));
        body.Add((byte)(fallbackUrl.Length >> 8));
        body.Add((byte)fallbackUrl.Length);
        body.AddRange(fallbackUrl);
        body.AddRange(new byte[] { 0, 0, 0, 0, 0, 0 });

        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return Results.Bytes(body.ToArray(), "application/signed-exchange;v=b3");
    }
}
