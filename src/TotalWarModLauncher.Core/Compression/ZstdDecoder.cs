// Zstandard decoder, ported to C# from the "educational decoder" that ships with zstd
// (https://github.com/facebook/zstd, doc/educational_decoder/zstd_decompress.c).
//
// Copyright (c) Meta Platforms, Inc. and affiliates. All rights reserved.
// The original is licensed under the BSD-style license found in the zstd repository (and, as an alternative, GPLv2);
// this port is used under the BSD license. See THIRD_PARTY_NOTICES.md.
//
// It is the simple, readable decoder, not the fast one: fine for pulling DB tables and scripts out of a pack.
using System;
using System.IO;

namespace TotalWarModLauncher.Core.Compression
{
    /// <summary>Decompresses one Zstandard frame (no dictionaries, which packs don't use).</summary>
    public static class ZstdDecoder
    {
        public const uint Magic = 0xFD2FB528;

        private const int BlockSizeMax = 128 * 1024;
        private const int HufMaxBits = 16;
        private const int HufMaxSymbols = 256;
        private const int FseMaxAccuracyLog = 15;
        private const int FseMaxSymbols = 256;

        private static readonly short[] LiteralLengthDefault =
        {
            4, 3, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2,
            2, 2, 2, 2, 2, 2, 2, 3, 2, 1, 1, 1, 1, 1, -1, -1, -1, -1,
        };

        private static readonly short[] OffsetDefault =
        {
            1, 1, 1, 1, 1, 1, 2, 2, 2, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1,
        };

        private static readonly short[] MatchLengthDefault =
        {
            1, 4, 3, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1, -1, -1,
        };

        private static readonly uint[] LiteralLengthBaselines =
        {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11,
            12, 13, 14, 15, 16, 18, 20, 22, 24, 28, 32, 40,
            48, 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768, 65536,
        };

        private static readonly byte[] LiteralLengthExtraBits =
        {
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1,
            1, 1, 2, 2, 3, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
        };

        private static readonly uint[] MatchLengthBaselines =
        {
            3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
            17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30,
            31, 32, 33, 34, 35, 37, 39, 41, 43, 47, 51, 59, 67, 83,
            99, 131, 259, 515, 1027, 2051, 4099, 8195, 16387, 32771, 65539,
        };

        private static readonly byte[] MatchLengthExtraBits =
        {
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
            2, 2, 3, 3, 4, 4, 5, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
        };

        private static readonly byte[] MaxCodes = { 35, 31, 52 };

        /// <summary>
        /// Decompress the frame that starts at <paramref name="offset"/>. <paramref name="expectedSize"/> is the size
        /// the caller already knows (packs store it in front of the frame); it only sizes the output buffer.
        /// </summary>
        public static byte[] Decompress(byte[] source, int offset, int length, int expectedSize)
        {
            var input = new InStream(source, offset, length);
            if ((uint)input.ReadBits(32) != Magic)
            {
                throw new InvalidDataException("Not a Zstandard frame.");
            }

            var context = new FrameContext();
            ParseFrameHeader(context, input);
            long size = context.FrameContentSize != 0 ? context.FrameContentSize : expectedSize;
            if (size < 0 || size > int.MaxValue)
            {
                throw new InvalidDataException("Zstandard frame too big.");
            }

            var output = new OutStream(new byte[size]);
            DecompressData(context, output, input);
            if (output.Position != output.Data.Length)
            {
                // No size in the frame and the caller guessed too big: trim to what really came out.
                var trimmed = new byte[output.Position];
                Buffer.BlockCopy(output.Data, 0, trimmed, 0, output.Position);
                return trimmed;
            }

            return output.Data;
        }

        private static Exception Corruption()
        {
            return new InvalidDataException("Corrupted Zstandard data.");
        }

        private sealed class FrameContext
        {
            public long WindowSize;
            public long FrameContentSize;
            public bool ContentChecksum;
            public bool SingleSegment;
            public long TotalOutput;
            public HufTable Literals;
            public FseTable LiteralLengths;
            public FseTable MatchLengths;
            public FseTable Offsets;
            public readonly ulong[] PreviousOffsets = { 1, 4, 8 };
        }

        private sealed class HufTable
        {
            public byte[] Symbols;
            public byte[] NumBits;
            public int MaxBits;
        }

        private sealed class FseTable
        {
            public byte[] Symbols;
            public byte[] NumBits;
            public ushort[] NewStateBase;
            public int AccuracyLog;
        }

        private struct Sequence
        {
            public uint LiteralLength;
            public uint MatchLength;
            public uint Offset;
        }

        /// <summary>Forward reader over a slice of the input: bytes, or bits from the low end of each byte.</summary>
        private sealed class InStream
        {
            public readonly byte[] Data;
            public int Position;
            public int Length;
            public int BitOffset;

            public InStream(byte[] data, int position, int length)
            {
                if (position < 0 || length < 0 || position + length > data.Length)
                {
                    throw new InvalidDataException("Zstandard input is cut short.");
                }

                Data = data;
                Position = position;
                Length = length;
            }

            public ulong ReadBits(int count)
            {
                if (count > 64 || count <= 0)
                {
                    throw Corruption();
                }

                int bytes = (count + BitOffset + 7) / 8;
                int fullBytes = (count + BitOffset) / 8;
                if (bytes > Length)
                {
                    throw new InvalidDataException("Zstandard input is cut short.");
                }

                ulong result = ReadBitsLittleEndian(Data, Position, count, BitOffset);
                BitOffset = (count + BitOffset) % 8;
                Position += fullBytes;
                Length -= fullBytes;
                return result;
            }

            public void RewindBits(int count)
            {
                int newOffset = BitOffset - count;
                int bytes = -(newOffset - 7) / 8;
                Position -= bytes;
                Length += bytes;
                BitOffset = ((newOffset % 8) + 8) % 8;
            }

            public void Align()
            {
                if (BitOffset != 0)
                {
                    if (Length == 0)
                    {
                        throw new InvalidDataException("Zstandard input is cut short.");
                    }

                    Position++;
                    Length--;
                    BitOffset = 0;
                }
            }

            /// <summary>Hand out the next <paramref name="count"/> bytes: returns where they start.</summary>
            public int Take(int count)
            {
                if (count < 0 || count > Length || BitOffset != 0)
                {
                    throw Corruption();
                }

                int start = Position;
                Position += count;
                Length -= count;
                return start;
            }

            public InStream Sub(int count)
            {
                int start = Take(count);
                return new InStream(Data, start, count);
            }
        }

        private sealed class OutStream
        {
            public readonly byte[] Data;
            public int Position;

            public OutStream(byte[] data)
            {
                Data = data;
            }

            public int Remaining { get { return Data.Length - Position; } }

            public void WriteByte(byte value)
            {
                if (Position >= Data.Length)
                {
                    throw new InvalidDataException("Zstandard output is bigger than announced.");
                }

                Data[Position++] = value;
            }

            public int Reserve(int count)
            {
                if (count < 0 || count > Remaining)
                {
                    throw new InvalidDataException("Zstandard output is bigger than announced.");
                }

                int start = Position;
                Position += count;
                return start;
            }
        }

        private static ulong ReadBitsLittleEndian(byte[] source, int start, int count, long offset)
        {
            if (count > 64)
            {
                throw Corruption();
            }

            int position = start + (int)(offset / 8);
            int bitOffset = (int)(offset % 8);
            ulong result = 0;
            int shift = 0;
            int left = count;
            while (left > 0)
            {
                ulong mask = left >= 8 ? 0xFFUL : ((1UL << left) - 1);
                result += (((ulong)source[position++] >> bitOffset) & mask) << shift;
                shift += 8 - bitOffset;
                left -= 8 - bitOffset;
                bitOffset = 0;
            }

            return result;
        }

        /// <summary>Bit streams in zstd are read backwards: the offset counts down from the end.</summary>
        private static ulong StreamReadBits(byte[] source, int start, int bits, ref long offset)
        {
            long available = offset;
            offset -= bits;
            if (available <= 0 || bits == 0)
            {
                return 0;
            }

            if (available < bits)
            {
                return ReadBitsLittleEndian(source, start, (int)available, 0) << (bits - (int)available);
            }

            return ReadBitsLittleEndian(source, start, bits, offset);
        }

        private static long StreamInit(byte[] source, int start, int length)
        {
            if (length == 0 || source[start + length - 1] == 0)
            {
                throw Corruption();
            }

            int padding = 8 - HighestSetBit(source[start + length - 1]);
            return (long)length * 8 - padding;
        }

        private static int HighestSetBit(ulong value)
        {
            for (int i = 63; i >= 0; i--)
            {
                if ((1UL << i) <= value)
                {
                    return i;
                }
            }

            return -1;
        }

        private static void ParseFrameHeader(FrameContext context, InStream input)
        {
            byte descriptor = (byte)input.ReadBits(8);
            int contentSizeFlag = descriptor >> 6;
            bool singleSegment = ((descriptor >> 5) & 1) != 0;
            if (((descriptor >> 3) & 1) != 0)
            {
                throw Corruption();
            }

            context.SingleSegment = singleSegment;
            context.ContentChecksum = ((descriptor >> 2) & 1) != 0;
            int dictionaryIdFlag = descriptor & 3;

            if (!singleSegment)
            {
                byte window = (byte)input.ReadBits(8);
                int exponent = window >> 3;
                int mantissa = window & 7;
                long windowBase = 1L << (10 + exponent);
                context.WindowSize = windowBase + (windowBase / 8) * mantissa;
            }

            if (dictionaryIdFlag != 0)
            {
                int bytes = new[] { 0, 1, 2, 4 }[dictionaryIdFlag];
                if (input.ReadBits(bytes * 8) != 0)
                {
                    throw new NotSupportedException("Zstandard data that needs a dictionary is not supported.");
                }
            }

            if (singleSegment || contentSizeFlag != 0)
            {
                int bytes = new[] { 1, 2, 4, 8 }[contentSizeFlag];
                context.FrameContentSize = (long)input.ReadBits(bytes * 8);
                if (bytes == 2)
                {
                    context.FrameContentSize += 256;
                }
            }

            if (singleSegment)
            {
                context.WindowSize = context.FrameContentSize;
            }
        }

        private static void DecompressData(FrameContext context, OutStream output, InStream input)
        {
            bool lastBlock;
            do
            {
                lastBlock = input.ReadBits(1) != 0;
                int blockType = (int)input.ReadBits(2);
                int blockLength = (int)input.ReadBits(21);
                switch (blockType)
                {
                    case 0:
                    {
                        int from = input.Take(blockLength);
                        int to = output.Reserve(blockLength);
                        Buffer.BlockCopy(input.Data, from, output.Data, to, blockLength);
                        context.TotalOutput += blockLength;
                        break;
                    }

                    case 1:
                    {
                        byte value = input.Data[input.Take(1)];
                        int to = output.Reserve(blockLength);
                        for (int i = 0; i < blockLength; i++)
                        {
                            output.Data[to + i] = value;
                        }

                        context.TotalOutput += blockLength;
                        break;
                    }

                    case 2:
                        DecompressBlock(context, output, input.Sub(blockLength));
                        break;

                    default:
                        throw Corruption();
                }
            }
            while (!lastBlock);
        }

        private static void DecompressBlock(FrameContext context, OutStream output, InStream input)
        {
            byte[] literals = DecodeLiterals(context, input);
            Sequence[] sequences = DecodeSequences(context, input);
            ExecuteSequences(context, output, literals, sequences);
        }

        private static byte[] DecodeLiterals(FrameContext context, InStream input)
        {
            int blockType = (int)input.ReadBits(2);
            int sizeFormat = (int)input.ReadBits(2);
            return blockType <= 1
                ? DecodeLiteralsSimple(input, blockType, sizeFormat)
                : DecodeLiteralsCompressed(context, input, blockType, sizeFormat);
        }

        private static byte[] DecodeLiteralsSimple(InStream input, int blockType, int sizeFormat)
        {
            int size;
            switch (sizeFormat)
            {
                case 0:
                case 2:
                    input.RewindBits(1);
                    size = (int)input.ReadBits(5);
                    break;
                case 1:
                    size = (int)input.ReadBits(12);
                    break;
                default:
                    size = (int)input.ReadBits(20);
                    break;
            }

            if (size > BlockSizeMax)
            {
                throw Corruption();
            }

            var literals = new byte[size];
            if (blockType == 0)
            {
                Buffer.BlockCopy(input.Data, input.Take(size), literals, 0, size);
            }
            else
            {
                byte value = input.Data[input.Take(1)];
                for (int i = 0; i < size; i++)
                {
                    literals[i] = value;
                }
            }

            return literals;
        }

        private static byte[] DecodeLiteralsCompressed(FrameContext context, InStream input, int blockType, int sizeFormat)
        {
            int regeneratedSize;
            int compressedSize;
            int streams = 4;
            switch (sizeFormat)
            {
                case 0:
                    streams = 1;
                    regeneratedSize = (int)input.ReadBits(10);
                    compressedSize = (int)input.ReadBits(10);
                    break;
                case 1:
                    regeneratedSize = (int)input.ReadBits(10);
                    compressedSize = (int)input.ReadBits(10);
                    break;
                case 2:
                    regeneratedSize = (int)input.ReadBits(14);
                    compressedSize = (int)input.ReadBits(14);
                    break;
                default:
                    regeneratedSize = (int)input.ReadBits(18);
                    compressedSize = (int)input.ReadBits(18);
                    break;
            }

            if (regeneratedSize > BlockSizeMax)
            {
                throw Corruption();
            }

            var literals = new OutStream(new byte[regeneratedSize]);
            InStream huffman = input.Sub(compressedSize);
            if (blockType == 2)
            {
                context.Literals = DecodeHufTable(huffman);
            }
            else if (context.Literals == null)
            {
                throw Corruption();
            }

            int decoded = streams == 1
                ? HufDecompress1Stream(context.Literals, literals, huffman)
                : HufDecompress4Streams(context.Literals, literals, huffman);
            if (decoded != regeneratedSize)
            {
                throw Corruption();
            }

            return literals.Data;
        }

        private static HufTable DecodeHufTable(InStream input)
        {
            int header = (int)input.ReadBits(8);
            var weights = new byte[HufMaxSymbols];
            int symbols;
            if (header >= 128)
            {
                symbols = header - 127;
                int bytes = (symbols + 1) / 2;
                int from = input.Take(bytes);
                for (int i = 0; i < symbols; i++)
                {
                    weights[i] = (byte)(i % 2 == 0 ? input.Data[from + i / 2] >> 4 : input.Data[from + i / 2] & 0xF);
                }
            }
            else
            {
                InStream fse = input.Sub(header);
                var weightStream = new OutStream(weights);
                FseTable table = FseDecodeHeader(fse, 7);
                symbols = FseDecompressInterleaved2(table, weightStream, fse);
            }

            return HufInitTableUsingWeights(weights, symbols);
        }

        private static int HufDecompress1Stream(HufTable table, OutStream output, InStream input)
        {
            int length = input.Length;
            int start = input.Take(length);
            long bitOffset = StreamInit(input.Data, start, length);
            ushort state = (ushort)StreamReadBits(input.Data, start, table.MaxBits, ref bitOffset);
            int written = 0;
            ushort mask = (ushort)((1 << table.MaxBits) - 1);
            while (bitOffset > -table.MaxBits)
            {
                byte symbol = table.Symbols[state];
                byte bits = table.NumBits[state];
                ushort rest = (ushort)StreamReadBits(input.Data, start, bits, ref bitOffset);
                state = (ushort)(((state << bits) + rest) & mask);
                output.WriteByte(symbol);
                written++;
            }

            if (bitOffset != -table.MaxBits)
            {
                throw Corruption();
            }

            return written;
        }

        private static int HufDecompress4Streams(HufTable table, OutStream output, InStream input)
        {
            int size1 = (int)input.ReadBits(16);
            int size2 = (int)input.ReadBits(16);
            int size3 = (int)input.ReadBits(16);
            InStream in1 = input.Sub(size1);
            InStream in2 = input.Sub(size2);
            InStream in3 = input.Sub(size3);
            InStream in4 = input.Sub(input.Length);
            int total = 0;
            total += HufDecompress1Stream(table, output, in1);
            total += HufDecompress1Stream(table, output, in2);
            total += HufDecompress1Stream(table, output, in3);
            total += HufDecompress1Stream(table, output, in4);
            return total;
        }

        private static HufTable HufInitTable(byte[] bits, int symbols)
        {
            if (symbols > HufMaxSymbols)
            {
                throw Corruption();
            }

            int maxBits = 0;
            var rankCount = new int[HufMaxBits + 1];
            for (int i = 0; i < symbols; i++)
            {
                if (bits[i] > HufMaxBits)
                {
                    throw Corruption();
                }

                maxBits = Math.Max(maxBits, bits[i]);
                rankCount[bits[i]]++;
            }

            int tableSize = 1 << maxBits;
            var table = new HufTable { MaxBits = maxBits, Symbols = new byte[tableSize], NumBits = new byte[tableSize] };
            var rankIndex = new int[HufMaxBits + 1];
            rankIndex[maxBits] = 0;
            for (int i = maxBits; i >= 1; i--)
            {
                rankIndex[i - 1] = rankIndex[i] + rankCount[i] * (1 << (maxBits - i));
                for (int j = rankIndex[i]; j < rankIndex[i - 1] && j < tableSize; j++)
                {
                    table.NumBits[j] = (byte)i;
                }
            }

            if (rankIndex[0] != tableSize)
            {
                throw Corruption();
            }

            for (int i = 0; i < symbols; i++)
            {
                if (bits[i] != 0)
                {
                    int code = rankIndex[bits[i]];
                    int length = 1 << (maxBits - bits[i]);
                    for (int j = 0; j < length; j++)
                    {
                        table.Symbols[code + j] = (byte)i;
                    }

                    rankIndex[bits[i]] += length;
                }
            }

            return table;
        }

        private static HufTable HufInitTableUsingWeights(byte[] weights, int symbols)
        {
            if (symbols + 1 > HufMaxSymbols)
            {
                throw Corruption();
            }

            var bits = new byte[HufMaxSymbols];
            ulong weightSum = 0;
            for (int i = 0; i < symbols; i++)
            {
                if (weights[i] > HufMaxBits)
                {
                    throw Corruption();
                }

                weightSum += weights[i] > 0 ? 1UL << (weights[i] - 1) : 0;
            }

            int maxBits = HighestSetBit(weightSum) + 1;
            ulong leftOver = (1UL << maxBits) - weightSum;
            if ((leftOver & (leftOver - 1)) != 0)
            {
                throw Corruption();
            }

            int lastWeight = HighestSetBit(leftOver) + 1;
            for (int i = 0; i < symbols; i++)
            {
                bits[i] = (byte)(weights[i] > 0 ? maxBits + 1 - weights[i] : 0);
            }

            bits[symbols] = (byte)(maxBits + 1 - lastWeight);
            return HufInitTable(bits, symbols + 1);
        }

        private static void FseUpdateState(FseTable table, ref ushort state, byte[] source, int start, ref long offset)
        {
            byte bits = table.NumBits[state];
            ushort rest = (ushort)StreamReadBits(source, start, bits, ref offset);
            state = (ushort)(table.NewStateBase[state] + rest);
        }

        private static int FseDecompressInterleaved2(FseTable table, OutStream output, InStream input)
        {
            int length = input.Length;
            int start = input.Take(length);
            long offset = StreamInit(input.Data, start, length);
            ushort state1 = (ushort)StreamReadBits(input.Data, start, table.AccuracyLog, ref offset);
            ushort state2 = (ushort)StreamReadBits(input.Data, start, table.AccuracyLog, ref offset);
            int written = 0;
            while (true)
            {
                output.WriteByte(table.Symbols[state1]);
                FseUpdateState(table, ref state1, input.Data, start, ref offset);
                written++;
                if (offset < 0)
                {
                    output.WriteByte(table.Symbols[state2]);
                    written++;
                    break;
                }

                output.WriteByte(table.Symbols[state2]);
                FseUpdateState(table, ref state2, input.Data, start, ref offset);
                written++;
                if (offset < 0)
                {
                    output.WriteByte(table.Symbols[state1]);
                    written++;
                    break;
                }
            }

            return written;
        }

        private static FseTable FseInitTable(short[] frequencies, int symbols, int accuracyLog)
        {
            if (accuracyLog > FseMaxAccuracyLog || symbols > FseMaxSymbols)
            {
                throw Corruption();
            }

            int size = 1 << accuracyLog;
            var table = new FseTable
            {
                AccuracyLog = accuracyLog,
                Symbols = new byte[size],
                NumBits = new byte[size],
                NewStateBase = new ushort[size],
            };

            var stateDescription = new ushort[FseMaxSymbols];
            int highThreshold = size;
            for (int s = 0; s < symbols; s++)
            {
                if (frequencies[s] == -1)
                {
                    table.Symbols[--highThreshold] = (byte)s;
                    stateDescription[s] = 1;
                }
            }

            int step = (size >> 1) + (size >> 3) + 3;
            int mask = size - 1;
            int position = 0;
            for (int s = 0; s < symbols; s++)
            {
                if (frequencies[s] <= 0)
                {
                    continue;
                }

                stateDescription[s] = (ushort)frequencies[s];
                for (int i = 0; i < frequencies[s]; i++)
                {
                    table.Symbols[position] = (byte)s;
                    do
                    {
                        position = (position + step) & mask;
                    }
                    while (position >= highThreshold);
                }
            }

            if (position != 0)
            {
                throw Corruption();
            }

            for (int i = 0; i < size; i++)
            {
                byte symbol = table.Symbols[i];
                ushort next = stateDescription[symbol]++;
                table.NumBits[i] = (byte)(accuracyLog - HighestSetBit(next));
                table.NewStateBase[i] = (ushort)((next << table.NumBits[i]) - size);
            }

            return table;
        }

        private static FseTable FseDecodeHeader(InStream input, int maxAccuracyLog)
        {
            int accuracyLog = 5 + (int)input.ReadBits(4);
            if (accuracyLog > maxAccuracyLog)
            {
                throw Corruption();
            }

            int remaining = 1 << accuracyLog;
            var frequencies = new short[FseMaxSymbols];
            int symbol = 0;
            while (remaining > 0 && symbol < FseMaxSymbols)
            {
                int bits = HighestSetBit((ulong)(remaining + 1)) + 1;
                int value = (int)input.ReadBits(bits);
                int lowerMask = (1 << (bits - 1)) - 1;
                int threshold = (1 << bits) - 1 - (remaining + 1);
                if ((value & lowerMask) < threshold)
                {
                    input.RewindBits(1);
                    value = value & lowerMask;
                }
                else if (value > lowerMask)
                {
                    value = value - threshold;
                }

                short probability = (short)(value - 1);
                remaining -= probability < 0 ? -probability : probability;
                frequencies[symbol] = probability;
                symbol++;

                if (probability == 0)
                {
                    int repeat = (int)input.ReadBits(2);
                    while (true)
                    {
                        for (int i = 0; i < repeat && symbol < FseMaxSymbols; i++)
                        {
                            frequencies[symbol++] = 0;
                        }

                        if (repeat == 3)
                        {
                            repeat = (int)input.ReadBits(2);
                        }
                        else
                        {
                            break;
                        }
                    }
                }
            }

            input.Align();
            if (remaining != 0 || symbol >= FseMaxSymbols)
            {
                throw Corruption();
            }

            return FseInitTable(frequencies, symbol, accuracyLog);
        }

        private static FseTable FseInitTableRle(byte symbol)
        {
            return new FseTable { Symbols = new[] { symbol }, NumBits = new byte[] { 0 }, NewStateBase = new ushort[] { 0 }, AccuracyLog = 0 };
        }

        private static Sequence[] DecodeSequences(FrameContext context, InStream input)
        {
            int count;
            int header = (int)input.ReadBits(8);
            if (header < 128)
            {
                count = header;
            }
            else if (header < 255)
            {
                count = ((header - 128) << 8) + (int)input.ReadBits(8);
            }
            else
            {
                count = (int)input.ReadBits(16) + 0x7F00;
            }

            if (count == 0)
            {
                return new Sequence[0];
            }

            var sequences = new Sequence[count];
            int modes = (int)input.ReadBits(8);
            if ((modes & 3) != 0)
            {
                throw Corruption();
            }

            context.LiteralLengths = DecodeSequenceTable(context.LiteralLengths, input, 0, (modes >> 6) & 3);
            context.Offsets = DecodeSequenceTable(context.Offsets, input, 1, (modes >> 4) & 3);
            context.MatchLengths = DecodeSequenceTable(context.MatchLengths, input, 2, (modes >> 2) & 3);

            FseTable literalTable = context.LiteralLengths;
            FseTable offsetTable = context.Offsets;
            FseTable matchTable = context.MatchLengths;

            int length = input.Length;
            int start = input.Take(length);
            byte[] source = input.Data;
            long bitOffset = StreamInit(source, start, length);
            ushort literalState = (ushort)StreamReadBits(source, start, literalTable.AccuracyLog, ref bitOffset);
            ushort offsetState = (ushort)StreamReadBits(source, start, offsetTable.AccuracyLog, ref bitOffset);
            ushort matchState = (ushort)StreamReadBits(source, start, matchTable.AccuracyLog, ref bitOffset);

            for (int i = 0; i < count; i++)
            {
                byte offsetCode = offsetTable.Symbols[offsetState];
                byte literalCode = literalTable.Symbols[literalState];
                byte matchCode = matchTable.Symbols[matchState];
                if (literalCode > MaxCodes[0] || offsetCode > MaxCodes[1] || matchCode > MaxCodes[2])
                {
                    throw Corruption();
                }

                sequences[i].Offset = (uint)((1UL << offsetCode) + StreamReadBits(source, start, offsetCode, ref bitOffset));
                sequences[i].MatchLength = MatchLengthBaselines[matchCode] + (uint)StreamReadBits(source, start, MatchLengthExtraBits[matchCode], ref bitOffset);
                sequences[i].LiteralLength = LiteralLengthBaselines[literalCode] + (uint)StreamReadBits(source, start, LiteralLengthExtraBits[literalCode], ref bitOffset);

                if (i != count - 1)
                {
                    FseUpdateState(literalTable, ref literalState, source, start, ref bitOffset);
                    FseUpdateState(matchTable, ref matchState, source, start, ref bitOffset);
                    FseUpdateState(offsetTable, ref offsetState, source, start, ref bitOffset);
                }
            }

            if (bitOffset != 0)
            {
                throw Corruption();
            }

            return sequences;
        }

        private static FseTable DecodeSequenceTable(FseTable current, InStream input, int type, int mode)
        {
            switch (mode)
            {
                case 0:
                    switch (type)
                    {
                        case 0: return FseInitTable(LiteralLengthDefault, 36, 6);
                        case 1: return FseInitTable(OffsetDefault, 29, 5);
                        default: return FseInitTable(MatchLengthDefault, 53, 6);
                    }

                case 1:
                    return FseInitTableRle(input.Data[input.Take(1)]);

                case 2:
                    return FseDecodeHeader(input, new[] { 9, 8, 9 }[type]);

                default:
                    if (current == null)
                    {
                        throw Corruption();
                    }

                    return current;
            }
        }

        private static void ExecuteSequences(FrameContext context, OutStream output, byte[] literals, Sequence[] sequences)
        {
            int literalPosition = 0;
            ulong[] history = context.PreviousOffsets;
            long totalOutput = context.TotalOutput;

            foreach (Sequence sequence in sequences)
            {
                int literalLength = (int)sequence.LiteralLength;
                if (literalLength > literals.Length - literalPosition)
                {
                    throw Corruption();
                }

                Buffer.BlockCopy(literals, literalPosition, output.Data, output.Reserve(literalLength), literalLength);
                literalPosition += literalLength;
                totalOutput += literalLength;

                long offset = ComputeOffset(sequence, history);
                int matchLength = (int)sequence.MatchLength;
                int to = output.Reserve(matchLength);
                if (offset <= 0 || offset > totalOutput || (totalOutput > context.WindowSize && offset > context.WindowSize))
                {
                    throw Corruption();
                }

                // Byte by byte on purpose: source and destination may overlap (that's how runs are encoded).
                for (int j = 0; j < matchLength; j++)
                {
                    output.Data[to + j] = output.Data[to + j - offset];
                }

                totalOutput += matchLength;
            }

            int rest = literals.Length - literalPosition;
            Buffer.BlockCopy(literals, literalPosition, output.Data, output.Reserve(rest), rest);
            totalOutput += rest;
            context.TotalOutput = totalOutput;
        }

        private static long ComputeOffset(Sequence sequence, ulong[] history)
        {
            ulong offset;
            if (sequence.Offset <= 3)
            {
                uint index = sequence.Offset - 1;
                if (sequence.LiteralLength == 0)
                {
                    index++;
                }

                if (index == 0)
                {
                    offset = history[0];
                }
                else
                {
                    if (index == 3 && history[0] == 1)
                    {
                        throw Corruption();
                    }

                    offset = index < 3 ? history[index] : history[0] - 1;
                    if (index > 1)
                    {
                        history[2] = history[1];
                    }

                    history[1] = history[0];
                    history[0] = offset;
                }
            }
            else
            {
                offset = sequence.Offset - 3;
                history[2] = history[1];
                history[1] = history[0];
                history[0] = offset;
            }

            return (long)offset;
        }
    }
}
