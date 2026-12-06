using System;
using System.IO;

namespace TotalWarModLauncher.Core.Data
{
    /// <summary>
    /// Just enough of a DDS reader to look at a texture: the top mip of the first face, decoded to 32 bit BGRA.
    /// Handles what Rome II packs are full of (DXT1/3/5, ATI1/ATI2, plain RGB/RGBA/luminance) plus the DX10 header
    /// for the same formats. Anything else throws with the format name, so the caller can say what it was.
    /// </summary>
    public sealed class DdsImage
    {
        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>"DXT5", "BC7", "RGBA 32 bit"... for the caption.</summary>
        public string Format { get; private set; }

        /// <summary>Width * Height * 4 bytes: blue, green, red, alpha.</summary>
        public byte[] Bgra { get; private set; }

        public static bool IsDds(byte[] data)
        {
            return data != null && data.Length >= 128 && data[0] == 'D' && data[1] == 'D' && data[2] == 'S' && data[3] == ' ';
        }

        public static DdsImage Decode(byte[] data)
        {
            if (!IsDds(data))
            {
                throw new InvalidDataException("Not a DDS file.");
            }

            int height = BitConverter.ToInt32(data, 12);
            int width = BitConverter.ToInt32(data, 16);
            uint flags = BitConverter.ToUInt32(data, 80);
            string fourCc = ((flags & 0x4) != 0) ? new string(new[] { (char)data[84], (char)data[85], (char)data[86], (char)data[87] }) : null;
            int bitCount = BitConverter.ToInt32(data, 88);
            uint maskR = BitConverter.ToUInt32(data, 92);
            uint maskG = BitConverter.ToUInt32(data, 96);
            uint maskB = BitConverter.ToUInt32(data, 100);
            uint maskA = BitConverter.ToUInt32(data, 104);
            int offset = 128;

            if (width <= 0 || height <= 0 || width > 16384 || height > 16384)
            {
                throw new InvalidDataException("Odd DDS size: " + width + " x " + height + ".");
            }

            if (fourCc == "DX10")
            {
                if (data.Length < 148)
                {
                    throw new InvalidDataException("DDS file cut short.");
                }

                int dxgi = BitConverter.ToInt32(data, 128);
                offset = 148;
                fourCc = null;
                switch (dxgi)
                {
                    case 70: case 71: case 72: fourCc = "DXT1"; break;
                    case 73: case 74: case 75: fourCc = "DXT3"; break;
                    case 76: case 77: case 78: fourCc = "DXT5"; break;
                    case 79: case 80: case 81: fourCc = "ATI1"; break;
                    case 82: case 83: case 84: fourCc = "ATI2"; break;
                    case 27: case 28: case 29: bitCount = 32; maskR = 0xFF; maskG = 0xFF00; maskB = 0xFF0000; maskA = 0xFF000000; break;
                    case 87: case 91: bitCount = 32; maskR = 0xFF0000; maskG = 0xFF00; maskB = 0xFF; maskA = 0xFF000000; break;
                    case 88: case 93: bitCount = 32; maskR = 0xFF0000; maskG = 0xFF00; maskB = 0xFF; maskA = 0; break;
                    case 61: bitCount = 8; maskR = 0xFF; maskG = 0; maskB = 0; maskA = 0; break;
                    case 94: case 95: case 96: throw new NotSupportedException("BC6H textures can't be shown here.");
                    case 97: case 98: case 99: throw new NotSupportedException("BC7 textures can't be shown here.");
                    default: throw new NotSupportedException("DDS format DXGI " + dxgi + " can't be shown here.");
                }
            }

            var image = new DdsImage { Width = width, Height = height, Bgra = new byte[width * height * 4] };
            if (fourCc != null)
            {
                switch (fourCc)
                {
                    case "DXT1": image.Format = "DXT1"; break;
                    case "DXT2": case "DXT3": image.Format = "DXT3"; break;
                    case "DXT4": case "DXT5": image.Format = "DXT5"; break;
                    case "ATI1": case "BC4U": image.Format = "ATI1"; break;
                    case "ATI2": case "BC5U": image.Format = "ATI2"; break;
                    default: throw new NotSupportedException("DDS format \"" + fourCc + "\" can't be shown here.");
                }

                image.DecodeBlocks(data, offset);
            }
            else
            {
                if (bitCount != 32 && bitCount != 24 && bitCount != 16 && bitCount != 8)
                {
                    throw new NotSupportedException("DDS with " + bitCount + " bits per pixel can't be shown here.");
                }

                image.Format = (maskA != 0 ? "RGBA " : maskG == 0 ? "Luminance " : "RGB ") + bitCount + " bit";
                image.DecodePlain(data, offset, bitCount / 8, maskR, maskG, maskB, maskA);
            }

            return image;
        }

        private void DecodeBlocks(byte[] data, int offset)
        {
            int blockSize = Format == "DXT1" || Format == "ATI1" ? 8 : 16;
            int blocksWide = (Width + 3) / 4;
            int blocksHigh = (Height + 3) / 4;
            if (data.Length < offset + (long)blocksWide * blocksHigh * blockSize)
            {
                throw new InvalidDataException("DDS file cut short.");
            }

            var block = new byte[64];
            for (int by = 0; by < blocksHigh; by++)
            {
                for (int bx = 0; bx < blocksWide; bx++)
                {
                    int at = offset + (by * blocksWide + bx) * blockSize;
                    for (int i = 0; i < 64; i += 4)
                    {
                        block[i] = 0; block[i + 1] = 0; block[i + 2] = 0; block[i + 3] = 255;
                    }

                    switch (Format)
                    {
                        case "DXT1":
                            Colours(data, at, block, true);
                            break;
                        case "DXT3":
                            Colours(data, at + 8, block, false);
                            for (int i = 0; i < 16; i++)
                            {
                                int nibble = (data[at + i / 2] >> ((i & 1) * 4)) & 0xF;
                                block[i * 4 + 3] = (byte)(nibble * 17);
                            }

                            break;
                        case "DXT5":
                            Colours(data, at + 8, block, false);
                            Ramp(data, at, block, 3);
                            break;
                        case "ATI1":
                            Ramp(data, at, block, 2);
                            for (int i = 0; i < 64; i += 4)
                            {
                                block[i] = block[i + 2]; block[i + 1] = block[i + 2];
                            }

                            break;
                        default: // ATI2: red and green of a normal map; blue stays full so it looks like one.
                            Ramp(data, at, block, 2);
                            Ramp(data, at + 8, block, 1);
                            for (int i = 0; i < 64; i += 4)
                            {
                                block[i] = 255;
                            }

                            break;
                    }

                    for (int y = 0; y < 4 && by * 4 + y < Height; y++)
                    {
                        for (int x = 0; x < 4 && bx * 4 + x < Width; x++)
                        {
                            Buffer.BlockCopy(block, (y * 4 + x) * 4, Bgra, ((by * 4 + y) * Width + bx * 4 + x) * 4, 4);
                        }
                    }
                }
            }
        }

        /// <summary>The 8 byte colour part every DXT block has: two 565 colours and 2 bits per pixel.</summary>
        private static void Colours(byte[] data, int at, byte[] block, bool oneBitAlpha)
        {
            int c0 = data[at] | (data[at + 1] << 8);
            int c1 = data[at + 2] | (data[at + 3] << 8);
            var palette = new byte[16];
            Expand(c0, palette, 0);
            Expand(c1, palette, 4);
            bool fourColours = c0 > c1 || !oneBitAlpha;
            for (int channel = 0; channel < 3; channel++)
            {
                palette[8 + channel] = (byte)(fourColours ? (2 * palette[channel] + palette[4 + channel]) / 3 : (palette[channel] + palette[4 + channel]) / 2);
                palette[12 + channel] = (byte)(fourColours ? (palette[channel] + 2 * palette[4 + channel]) / 3 : 0);
            }

            palette[11] = 255;
            palette[15] = (byte)(fourColours ? 255 : 0);

            uint bits = BitConverter.ToUInt32(data, at + 4);
            for (int i = 0; i < 16; i++)
            {
                int index = (int)((bits >> (i * 2)) & 3);
                block[i * 4] = palette[index * 4];
                block[i * 4 + 1] = palette[index * 4 + 1];
                block[i * 4 + 2] = palette[index * 4 + 2];
                block[i * 4 + 3] = palette[index * 4 + 3];
            }
        }

        private static void Expand(int colour565, byte[] palette, int at)
        {
            int red = (colour565 >> 11) & 31;
            int green = (colour565 >> 5) & 63;
            int blue = colour565 & 31;
            palette[at] = (byte)((blue << 3) | (blue >> 2));
            palette[at + 1] = (byte)((green << 2) | (green >> 4));
            palette[at + 2] = (byte)((red << 3) | (red >> 2));
            palette[at + 3] = 255;
        }

        /// <summary>The 8 byte "two values and 3 bits per pixel" part (DXT5 alpha, ATI1/ATI2 channels) into one channel.</summary>
        private static void Ramp(byte[] data, int at, byte[] block, int channel)
        {
            int a0 = data[at];
            int a1 = data[at + 1];
            var values = new int[8];
            values[0] = a0;
            values[1] = a1;
            if (a0 > a1)
            {
                for (int i = 1; i < 7; i++) values[i + 1] = ((7 - i) * a0 + i * a1) / 7;
            }
            else
            {
                for (int i = 1; i < 5; i++) values[i + 1] = ((5 - i) * a0 + i * a1) / 5;
                values[6] = 0;
                values[7] = 255;
            }

            ulong bits = 0;
            for (int i = 0; i < 6; i++)
            {
                bits |= (ulong)data[at + 2 + i] << (8 * i);
            }

            for (int i = 0; i < 16; i++)
            {
                block[i * 4 + channel] = (byte)values[(int)((bits >> (i * 3)) & 7)];
            }
        }

        private void DecodePlain(byte[] data, int offset, int bytesPerPixel, uint maskR, uint maskG, uint maskB, uint maskA)
        {
            if (data.Length < offset + (long)Width * Height * bytesPerPixel)
            {
                throw new InvalidDataException("DDS file cut short.");
            }

            bool luminance = maskG == 0 && maskB == 0;
            for (int i = 0; i < Width * Height; i++)
            {
                uint pixel = 0;
                for (int b = 0; b < bytesPerPixel; b++)
                {
                    pixel |= (uint)data[offset + i * bytesPerPixel + b] << (8 * b);
                }

                byte red = Channel(pixel, maskR == 0 && bytesPerPixel == 1 ? 0xFF : maskR, 0);
                Bgra[i * 4 + 2] = red;
                Bgra[i * 4 + 1] = luminance ? red : Channel(pixel, maskG, 0);
                Bgra[i * 4] = luminance ? red : Channel(pixel, maskB, 0);
                Bgra[i * 4 + 3] = Channel(pixel, maskA, 255);
            }
        }

        private static byte Channel(uint pixel, uint mask, byte whenMissing)
        {
            if (mask == 0)
            {
                return whenMissing;
            }

            int shift = 0;
            while (((mask >> shift) & 1) == 0) shift++;
            uint max = mask >> shift;
            return (byte)(((pixel & mask) >> shift) * 255 / max);
        }
    }
}
