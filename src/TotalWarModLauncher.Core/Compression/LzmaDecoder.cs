// LZMA decoder, written after the reference decoder in the LZMA specification by Igor Pavlov
// (LzmaSpec.cpp, part of the LZMA SDK, public domain: https://www.7-zip.org/sdk.html).
using System;
using System.IO;

namespace TotalWarModLauncher.Core.Compression
{
    /// <summary>
    /// Plain LZMA1 stream: 5 bytes of properties, then the range coded data. The caller says how big the result is
    /// (packs store that in front of the properties instead of the usual 8 byte size).
    /// </summary>
    public static class LzmaDecoder
    {
        private const int NumStates = 12;
        private const int EndPosModelIndex = 14;
        private const int NumFullDistances = 1 << (EndPosModelIndex >> 1);
        private const ushort ProbInit = 1024;

        public static byte[] Decompress(byte[] source, int offset, int length, int uncompressedSize)
        {
            if (length < 5 + 5 || uncompressedSize < 0)
            {
                throw new InvalidDataException("LZMA data is cut short.");
            }

            int properties = source[offset];
            if (properties >= 9 * 5 * 5)
            {
                throw new InvalidDataException("Bad LZMA properties.");
            }

            int lc = properties % 9;
            properties /= 9;
            int lp = properties % 5;
            int pb = properties / 5;

            var decoder = new Decoder(source, offset + 5, offset + length, lc, lp, pb);
            return decoder.Run(uncompressedSize);
        }

        private sealed class Decoder
        {
            private readonly byte[] input;
            private readonly int end;
            private readonly int lc;
            private readonly int lp;
            private readonly int pb;
            private int position;
            private uint range;
            private uint code;

            private readonly ushort[] literalProbs;
            private readonly ushort[] isMatch = Probs(NumStates << 4);
            private readonly ushort[] isRep = Probs(NumStates);
            private readonly ushort[] isRepG0 = Probs(NumStates);
            private readonly ushort[] isRepG1 = Probs(NumStates);
            private readonly ushort[] isRepG2 = Probs(NumStates);
            private readonly ushort[] isRep0Long = Probs(NumStates << 4);
            private readonly ushort[][] posSlot = { Probs(64), Probs(64), Probs(64), Probs(64) };
            private readonly ushort[] align = Probs(16);
            private readonly ushort[] posDecoders = Probs(1 + NumFullDistances - EndPosModelIndex);
            private readonly LengthDecoder lengths = new LengthDecoder();
            private readonly LengthDecoder repLengths = new LengthDecoder();

            public Decoder(byte[] input, int start, int end, int lc, int lp, int pb)
            {
                this.input = input;
                this.end = end;
                this.lc = lc;
                this.lp = lp;
                this.pb = pb;
                position = start;
                literalProbs = Probs(0x300 << (lc + lp));

                // Range coder start: one zero byte, then 4 bytes of code.
                if (NextByte() != 0)
                {
                    throw new InvalidDataException("Bad LZMA stream start.");
                }

                range = 0xFFFFFFFF;
                for (int i = 0; i < 4; i++)
                {
                    code = (code << 8) | NextByte();
                }
            }

            private static ushort[] Probs(int count)
            {
                var probs = new ushort[count];
                for (int i = 0; i < count; i++)
                {
                    probs[i] = ProbInit;
                }

                return probs;
            }

            private byte NextByte()
            {
                // Reading past the end gives zeros; a well formed stream never needs more than a few of those.
                return position < end ? input[position++] : (byte)0;
            }

            private void Normalize()
            {
                if (range < (1u << 24))
                {
                    range <<= 8;
                    code = (code << 8) | NextByte();
                }
            }

            private int Bit(ushort[] probs, int index)
            {
                uint prob = probs[index];
                uint bound = (range >> 11) * prob;
                int symbol;
                if (code < bound)
                {
                    probs[index] = (ushort)(prob + ((2048 - prob) >> 5));
                    range = bound;
                    symbol = 0;
                }
                else
                {
                    probs[index] = (ushort)(prob - (prob >> 5));
                    code -= bound;
                    range -= bound;
                    symbol = 1;
                }

                Normalize();
                return symbol;
            }

            private uint DirectBits(int count)
            {
                uint result = 0;
                for (; count > 0; count--)
                {
                    range >>= 1;
                    code -= range;
                    uint mask = 0 - (code >> 31);
                    code += range & mask;
                    Normalize();
                    result = (result << 1) + mask + 1;
                }

                return result;
            }

            private int BitTree(ushort[] probs, int offset, int bits)
            {
                int m = 1;
                for (int i = 0; i < bits; i++)
                {
                    m = (m << 1) + Bit(probs, offset + m);
                }

                return m - (1 << bits);
            }

            private int BitTreeReverse(ushort[] probs, int offset, int bits)
            {
                int m = 1;
                int symbol = 0;
                for (int i = 0; i < bits; i++)
                {
                    int bit = Bit(probs, offset + m);
                    m = (m << 1) + bit;
                    symbol |= bit << i;
                }

                return symbol;
            }

            private sealed class LengthDecoder
            {
                public readonly ushort[] Choice = Probs(2);
                public readonly ushort[] Low = Probs(16 << 3);
                public readonly ushort[] Mid = Probs(16 << 3);
                public readonly ushort[] High = Probs(256);
            }

            private int Length(LengthDecoder decoder, int posState)
            {
                if (Bit(decoder.Choice, 0) == 0)
                {
                    return BitTree(decoder.Low, posState << 3, 3);
                }

                if (Bit(decoder.Choice, 1) == 0)
                {
                    return 8 + BitTree(decoder.Mid, posState << 3, 3);
                }

                return 16 + BitTree(decoder.High, 0, 8);
            }

            private uint Distance(int length)
            {
                int lengthState = length > 3 ? 3 : length;
                int slot = BitTree(posSlot[lengthState], 0, 6);
                if (slot < 4)
                {
                    return (uint)slot;
                }

                int directBits = (slot >> 1) - 1;
                uint distance = (uint)((2 | (slot & 1)) << directBits);
                if (slot < EndPosModelIndex)
                {
                    distance += (uint)BitTreeReverse(posDecoders, (int)distance - slot, directBits);
                }
                else
                {
                    distance += DirectBits(directBits - 4) << 4;
                    distance += (uint)BitTreeReverse(align, 0, 4);
                }

                return distance;
            }

            public byte[] Run(int size)
            {
                var output = new byte[size];
                int written = 0;
                uint rep0 = 0, rep1 = 0, rep2 = 0, rep3 = 0;
                int state = 0;
                int posMask = (1 << pb) - 1;
                int literalPosMask = (1 << lp) - 1;

                while (written < size)
                {
                    int posState = written & posMask;
                    if (Bit(isMatch, (state << 4) + posState) == 0)
                    {
                        int previous = written > 0 ? output[written - 1] : 0;
                        int literalState = ((written & literalPosMask) << lc) + (previous >> (8 - lc));
                        int probs = 0x300 * literalState;
                        int symbol = 1;
                        if (state >= 7)
                        {
                            int matchByte = output[written - rep0 - 1];
                            do
                            {
                                int matchBit = (matchByte >> 7) & 1;
                                matchByte <<= 1;
                                int bit = Bit(literalProbs, probs + ((1 + matchBit) << 8) + symbol);
                                symbol = (symbol << 1) | bit;
                                if (matchBit != bit)
                                {
                                    break;
                                }
                            }
                            while (symbol < 0x100);
                        }

                        while (symbol < 0x100)
                        {
                            symbol = (symbol << 1) | Bit(literalProbs, probs + symbol);
                        }

                        output[written++] = (byte)symbol;
                        state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6;
                        continue;
                    }

                    int length;
                    if (Bit(isRep, state) != 0)
                    {
                        if (written == 0)
                        {
                            throw new InvalidDataException("Corrupted LZMA data.");
                        }

                        if (Bit(isRepG0, state) == 0)
                        {
                            if (Bit(isRep0Long, (state << 4) + posState) == 0)
                            {
                                state = state < 7 ? 9 : 11;
                                output[written] = output[written - rep0 - 1];
                                written++;
                                continue;
                            }
                        }
                        else
                        {
                            uint distance;
                            if (Bit(isRepG1, state) == 0)
                            {
                                distance = rep1;
                            }
                            else
                            {
                                if (Bit(isRepG2, state) == 0)
                                {
                                    distance = rep2;
                                }
                                else
                                {
                                    distance = rep3;
                                    rep3 = rep2;
                                }

                                rep2 = rep1;
                            }

                            rep1 = rep0;
                            rep0 = distance;
                        }

                        length = Length(repLengths, posState);
                        state = state < 7 ? 8 : 11;
                    }
                    else
                    {
                        rep3 = rep2;
                        rep2 = rep1;
                        rep1 = rep0;
                        length = Length(lengths, posState);
                        state = state < 7 ? 7 : 10;
                        rep0 = Distance(length);
                        if (rep0 == 0xFFFFFFFF)
                        {
                            break;  // End marker.
                        }
                    }

                    length += 2;
                    if (rep0 >= (uint)written)
                    {
                        throw new InvalidDataException("Corrupted LZMA data.");
                    }

                    int from = written - (int)rep0 - 1;
                    for (int i = 0; i < length && written < size; i++)
                    {
                        output[written++] = output[from + i];
                    }
                }

                if (written != size)
                {
                    throw new InvalidDataException("LZMA data ended early.");
                }

                return output;
            }
        }
    }
}
