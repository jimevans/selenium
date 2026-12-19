// <copyright file="ActionConverter.cs" company="Selenium Committers">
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

using System.Collections;
using System.Globalization;
using WebDriverBiDi.Input;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Converts the input sources of the Actions API from classic shapes to those of BiDi.
/// </summary>
internal static class ActionConverter
{
    /// <summary>
    /// Converts an input source and everything it does.
    /// </summary>
    /// <param name="source">The input source, in its classic shape.</param>
    /// <returns>The input source, for BiDi.</returns>
    /// <exception cref="BiDiCommandException">If BiDi has no such action.</exception>
    public static SourceActions ConvertSource(Dictionary<string, object> source)
    {
        string id = source["id"].ToString()!;
        List<Dictionary<string, object>> actions = ((IEnumerable)source["actions"]).Cast<Dictionary<string, object>>().ToList();
        switch (source["type"])
        {
            case "key":
                KeySourceActions keys = new(id);
                keys.Actions.AddRange(actions.Select<Dictionary<string, object>, IKeySourceAction>(action => action["type"] switch
                {
                    "keyDown" => new KeyDownAction(action["value"].ToString()!),
                    "keyUp" => new KeyUpAction(action["value"].ToString()!),
                    _ => new PauseAction { Duration = ReadDuration(action) },
                }));
                return keys;

            case "pointer":
                PointerSourceActions pointer = new(id);
                if (source.TryGetValue("parameters", out object? parameters) && parameters is IDictionary map)
                {
                    pointer.Parameters = new PointerParameters
                    {
                        PointerType = map["pointerType"] switch { "pen" => PointerType.Pen, "touch" => PointerType.Touch, _ => PointerType.Mouse },
                    };
                }

                foreach (Dictionary<string, object> action in actions)
                {
                    switch (action["type"])
                    {
                        case "pointerDown":
                            PointerDownAction down = new(Convert.ToUInt64(action["button"], CultureInfo.InvariantCulture));
                            SetPointerProperties(down, action);
                            pointer.Actions.Add(down);
                            break;
                        case "pointerUp":
                            pointer.Actions.Add(new PointerUpAction(Convert.ToUInt64(action["button"], CultureInfo.InvariantCulture)));
                            break;
                        case "pointerMove":
                            PointerMoveAction move = new()
                            {
                                X = Convert.ToDouble(action["x"], CultureInfo.InvariantCulture),
                                Y = Convert.ToDouble(action["y"], CultureInfo.InvariantCulture),
                                Duration = ReadDuration(action),
                                Origin = ReadOrigin(action),
                            };
                            SetPointerProperties(move, action);
                            pointer.Actions.Add(move);
                            break;
                        case "pause":
                            pointer.Actions.Add(new PauseAction { Duration = ReadDuration(action) });
                            break;
                        default:
                            throw new BiDiCommandException(WebDriverError.UnsupportedOperation, $"unsupported operation: BiDi has no '{action["type"]}' action");
                    }
                }

                return pointer;

            case "wheel":
                WheelSourceActions wheel = new(id);
                wheel.Actions.AddRange(actions.Select<Dictionary<string, object>, IWheelSourceAction>(action => action["type"] is "scroll"
                    ? new WheelScrollAction
                    {
                        X = Convert.ToInt64(action["x"], CultureInfo.InvariantCulture),
                        Y = Convert.ToInt64(action["y"], CultureInfo.InvariantCulture),
                        DeltaX = Convert.ToInt64(action["deltaX"], CultureInfo.InvariantCulture),
                        DeltaY = Convert.ToInt64(action["deltaY"], CultureInfo.InvariantCulture),
                        Duration = ReadDuration(action),
                        Origin = ReadOrigin(action),
                    }
                    : new PauseAction { Duration = ReadDuration(action) }));
                return wheel;

            default:
                NoneSourceActions none = new(id);
                none.Actions.AddRange(actions.Select(action => new PauseAction { Duration = ReadDuration(action) }));
                return none;
        }
    }

    private static Origin ReadOrigin(Dictionary<string, object> action)
    {
        if (!action.TryGetValue("origin", out object? origin) || origin is "viewport")
        {
            return Origin.Viewport;
        }

        return origin is IDictionary element
            ? Origin.Element(new SharedReference(element[WebElement.ElementReferencePropertyName]!.ToString()!))
            : Origin.Pointer;
    }

    private static void SetPointerProperties(PointerAction target, Dictionary<string, object> action)
    {
        target.Width = ReadUnsigned(action, "width");
        target.Height = ReadUnsigned(action, "height");
        target.Pressure = ReadDouble(action, "pressure");
        target.TangentialPressure = ReadDouble(action, "tangentialPressure");
        target.Twist = ReadUnsigned(action, "twist");
        target.AltitudeAngle = ReadDouble(action, "altitudeAngle");
        target.AzimuthAngle = ReadDouble(action, "azimuthAngle");

        // BiDi describes the angle of a pen with altitude and azimuth only. These formulas are from the Pointer Events
        // specification.
        if (target.AltitudeAngle is null && (action.ContainsKey("tiltX") || action.ContainsKey("tiltY")))
        {
            double x = (ReadDouble(action, "tiltX") ?? 0) * Math.PI / 180;
            double y = (ReadDouble(action, "tiltY") ?? 0) * Math.PI / 180;
            double azimuth = Math.Atan2(Math.Tan(y), Math.Tan(x));
            target.AzimuthAngle = azimuth < 0 ? azimuth + (2 * Math.PI) : azimuth;
            target.AltitudeAngle = Math.Atan(1 / Math.Sqrt(Math.Pow(Math.Tan(x), 2) + Math.Pow(Math.Tan(y), 2)));
        }
    }

    private static TimeSpan? ReadDuration(Dictionary<string, object> action)
    {
        double? milliseconds = ReadDouble(action, "duration");
        return milliseconds is null ? null : TimeSpan.FromMilliseconds(milliseconds.Value);
    }

    private static double? ReadDouble(Dictionary<string, object> action, string name)
    {
        return action.TryGetValue(name, out object? value) && value is not null ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : null;
    }

    private static ulong? ReadUnsigned(Dictionary<string, object> action, string name)
    {
        return action.TryGetValue(name, out object? value) && value is not null ? Convert.ToUInt64(value, CultureInfo.InvariantCulture) : null;
    }
}
