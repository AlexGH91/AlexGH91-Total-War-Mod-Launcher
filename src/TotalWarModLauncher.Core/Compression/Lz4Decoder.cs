using System;
using System.IO;

namespace TotalWarModLauncher.Core.Compression
{
    /// <summary>
    /// LZ4 frame format (https://github.com/lz4/lz4/blob/dev/doc/lz4_Frame_format.md): the header, then blocks until
    /// an empty one. Checksums are skipped, not verified.
    /// </summary>
    public static class Lz4Decoder
    {
        public const uint Magic = 0x184D2204;

        public static byte[] Decompress(byte[] source, int offset, int length, int uncompressedSize)
        {
            int position = offset;
            int end = offset + length;
            if (length < 7 || BitConverter.ToUInt32(source, position) != Magic)
            {
                throw new InvalidDataException("Not an LZ4 frame.");
            }

            position += 4;
            byte flags = source[position++];
            position++;                                 // Block size descriptor: we don't need it.
            bool blockChecksum = (flags & 0x10) != 0;
            bool hasContentSize = (flags & 0x08) != 0;
            bool hasDictionaryId = (flags & 0x01) != 0;
            if ((flags >> 6) != 1)
            {
                throw new InvalidDataException("Unknown LZ4 frame version.");
            }

            position += (hasContentSize ? 8 : 0) + (hasDictionaryId ? 4 : 0) + 1;   // + header checksum.

            var output = new byte[uncompressedSize];
            int written = 0;
            while (position + 4 <= end)
            {
                uint blockSize = BitConverter.ToUInt32(source, position);
                position += 4;
                if (blockSize == 0)
                {
                    break;
                }

                bool stored = (blockSize & 0x80000000) != 0;
                int size = (int)(blockSize & 0x7FFFFFFF);
                if (size > end - position)
                {
                    throw new InvalidDataException("LZ4 data is cut short.");
                }

                if (stored)
                {
                    if (size > output.Length - written)
                    {
                        throw new InvalidDataException("LZ4 output is bigger than announced.");
                    }

                    Buffer.BlockCopy(source, position, output, written, size);
                    written += size;
                }
                else
                {
                    written = Block(source, position, position + size, output, written);
                }

                position += size + (blockChecksum ? 4 : 0);
            }

            if (written != uncompressedSize)
            {
                throw new InvalidDataException("LZ4 data ended early.");
            }

            return output;
        }

        /// <summary>One block: literal run, then a copy from what's already out, over and over. Returns the new output position.</summary>
        private static int Block(byte[] source, int position, int end, byte[] output, int written)
        {
            while (position < end)
            {
                int token = source[position++];
                int literals = token >> 4;
                if (literals == 15)
                {
                    int more;
                    do
                    {
                        more = source[position++];
                        literals += more;
                    }
                    while (more == 255);
                }

                if (literals > end - position || literals > output.Length - written)
                {
                    throw new InvalidDataException("Corrupted LZ4 data.");
                }

                Buffer.BlockCopy(source, position, output, written, literals);
                position += literals;
                written += literals;
                if (position >= end)
                {
                    break;      // The last sequence is literals only.
                }

                int distance = source[position] | (source[position + 1] << 8);
                position += 2;
                int match = token & 15;
                if (match == 15)
                {
                    int more;
                    do
                    {
                        more = source[position++];
                        match += more;
                    }
                    while (more == 255);
                }

                match += 4;
                if (distance == 0 || distance > written || match > output.Length - written)
                {
                    throw new InvalidDataException("Corrupted LZ4 data.");
                }

                for (int i = 0; i < match; i++)
                {
                    output[written] = output[written - distance];
                    written++;
                }
            }

            return written;
        }
    }
}
