// <copyright file="PngImage.cs" company="Selenium Committers">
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

using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace OpenQA.Selenium.Tests;

/// <summary>
/// Reads the pixels of a PNG screenshot. System.Drawing works only on Windows from .NET 6 on, so the
/// screenshot tests read the 8-bit RGB and RGBA images browsers produce with this instead.
/// </summary>
internal sealed class PngImage
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly byte[] pixels;
    private readonly int bytesPerPixel;

    private PngImage(int width, int height, int bytesPerPixel, byte[] pixels)
    {
        this.Width = width;
        this.Height = height;
        this.bytesPerPixel = bytesPerPixel;
        this.pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    public static PngImage FromBytes(byte[] data)
    {
        if (data.Length < Signature.Length || !data.AsSpan(0, Signature.Length).SequenceEqual(Signature))
        {
            throw new InvalidDataException("The data is not a PNG image.");
        }

        int width = 0;
        int height = 0;
        int bytesPerPixel = 0;
        using MemoryStream compressed = new MemoryStream();
        int offset = Signature.Length;
        while (offset + 8 <= data.Length)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset));
            string type = System.Text.Encoding.ASCII.GetString(data, offset + 4, 4);
            ReadOnlySpan<byte> chunk = data.AsSpan(offset + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(chunk);
                height = BinaryPrimitives.ReadInt32BigEndian(chunk.Slice(4));
                byte bitDepth = chunk[8];
                byte colorType = chunk[9];
                byte interlace = chunk[12];
                if (bitDepth != 8 || interlace != 0 || (colorType != 2 && colorType != 6))
                {
                    throw new NotSupportedException($"Only 8-bit, non-interlaced RGB and RGBA images are supported, not bit depth {bitDepth}, color type {colorType}, interlace {interlace}.");
                }

                bytesPerPixel = colorType == 6 ? 4 : 3;
            }
            else if (type == "IDAT")
            {
                compressed.Write(chunk);
            }
            else if (type == "IEND")
            {
                break;
            }

            // Length, type, data and CRC.
            offset += 12 + length;
        }

        if (bytesPerPixel == 0)
        {
            throw new InvalidDataException("The PNG image has no header.");
        }

        compressed.Position = 0;
        using ZLibStream inflater = new ZLibStream(compressed, CompressionMode.Decompress);
        int stride = width * bytesPerPixel;
        byte[] filtered = new byte[(stride + 1) * height];
        inflater.ReadExactly(filtered);
        return new PngImage(width, height, bytesPerPixel, Unfilter(filtered, stride, height, bytesPerPixel));
    }

    /// <summary>
    /// Gets the color of a pixel as 0xRRGGBB.
    /// </summary>
    public int GetRgb(int x, int y)
    {
        if (x < 0 || x >= this.Width || y < 0 || y >= this.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), $"({x}, {y}) is outside the {this.Width}x{this.Height} image.");
        }

        int i = ((y * this.Width) + x) * this.bytesPerPixel;
        return (this.pixels[i] << 16) | (this.pixels[i + 1] << 8) | this.pixels[i + 2];
    }

    private static byte[] Unfilter(byte[] filtered, int stride, int height, int bytesPerPixel)
    {
        byte[] result = new byte[stride * height];
        for (int row = 0; row < height; row++)
        {
            byte filter = filtered[row * (stride + 1)];
            int source = (row * (stride + 1)) + 1;
            int target = row * stride;
            for (int i = 0; i < stride; i++)
            {
                int left = i >= bytesPerPixel ? result[target + i - bytesPerPixel] : 0;
                int up = row > 0 ? result[target - stride + i] : 0;
                int upLeft = row > 0 && i >= bytesPerPixel ? result[target - stride + i - bytesPerPixel] : 0;
                int predictor;
                switch (filter)
                {
                    case 0:
                        predictor = 0;
                        break;
                    case 1:
                        predictor = left;
                        break;
                    case 2:
                        predictor = up;
                        break;
                    case 3:
                        predictor = (left + up) / 2;
                        break;
                    case 4:
                        predictor = Paeth(left, up, upLeft);
                        break;
                    default:
                        throw new InvalidDataException($"Unknown PNG filter type {filter} on row {row}.");
                }

                result[target + i] = (byte)(filtered[source + i] + predictor);
            }
        }

        return result;
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        int estimate = left + up - upLeft;
        int toLeft = Math.Abs(estimate - left);
        int toUp = Math.Abs(estimate - up);
        int toUpLeft = Math.Abs(estimate - upLeft);
        if (toLeft <= toUp && toLeft <= toUpLeft)
        {
            return left;
        }

        return toUp <= toUpLeft ? up : upLeft;
    }
}
