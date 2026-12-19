// <copyright file="KeySequence.cs" company="Selenium Committers">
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

using System.Globalization;
using WebDriverBiDi.Input;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Turns text into key presses.
/// </summary>
internal static class KeySequence
{
    private const string ShiftedCharacters = "~!@#$%^&*()_+{}|:\"<>?";

    private const string RightShift = "\uE050";

    /// <summary>
    /// The modifier keys on both sides of the keyboard, as the classic specification encodes them.
    /// </summary>
    private static readonly HashSet<string> modifierKeys =
        [Keys.Shift, Keys.Control, Keys.Alt, Keys.Meta, RightShift, "\uE051", "\uE052", "\uE053"];

    /// <summary>
    /// Turns text into key presses, following Element Send Keys: modifier keys stay down until they are repeated, the
    /// null key is sent, or the text ends.
    /// </summary>
    /// <param name="text">The text, in which some characters stand for other keys. See <see cref="Keys"/>.</param>
    /// <returns>The key presses.</returns>
    public static KeySourceActions Create(string text)
    {
        KeySourceActions keys = new();
        List<string> held = [];

        void Press(string key)
        {
            keys.Actions.Add(new KeyDownAction(key));
            keys.Actions.Add(new KeyUpAction(key));
        }

        void ReleaseAll()
        {
            for (int i = held.Count - 1; i >= 0; i--)
            {
                keys.Actions.Add(new KeyUpAction(held[i]));
            }

            held.Clear();
        }

        TextElementEnumerator characters = StringInfo.GetTextElementEnumerator(text.Replace("\r\n", "\n"));
        while (characters.MoveNext())
        {
            string key = characters.GetTextElement() switch
            {
                "\n" or "\r" => Keys.Enter,
                "\t" => Keys.Tab,
                "\b" => Keys.Backspace,
                string other => other,
            };

            if (key == Keys.Null)
            {
                ReleaseAll();
            }
            else if (modifierKeys.Contains(key))
            {
                if (held.Remove(key))
                {
                    keys.Actions.Add(new KeyUpAction(key));
                }
                else
                {
                    held.Add(key);
                    keys.Actions.Add(new KeyDownAction(key));
                }
            }
            else if (key.Length == 1 && (key[0] is >= 'A' and <= 'Z' || ShiftedCharacters.Contains(key[0])) && !held.Contains(Keys.Shift) && !held.Contains(RightShift))
            {
                // Pages can see whether Shift is down, so press it for characters that need it.
                keys.Actions.Add(new KeyDownAction(Keys.Shift));
                Press(key);
                keys.Actions.Add(new KeyUpAction(Keys.Shift));
            }
            else
            {
                Press(key);
            }
        }

        ReleaseAll();
        return keys;
    }
}
