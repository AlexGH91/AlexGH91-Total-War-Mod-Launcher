using System;
using System.IO;

namespace TotalWarModLauncher.Core.Compression
{
    /// <summary>
    /// Files inside newer packs (Warhammer II and III) can be compressed one by one. They all start with the
    /// uncompressed size (4 bytes); what follows tells the format: a Zstandard frame, an LZ4 frame, or LZMA.
    /// Layout from RPFM (https://github.com/Frodo45127/rpfm), rpfm_lib/src/compression.
    /// </summary>
    public static class PackCompression
    {
        public static byte[] Decompress(byte[] data)
        {
            if (data == null || data.Length < 9)
            {
                throw new InvalidDataException("Compressed file is too small.");
            }

            uint size = BitConverter.ToUInt32(data, 0);
            if (size > int.MaxValue)
            {
                throw new InvalidDataException("Compressed file is too big.");
            }

            uint magic = BitConverter.ToUInt32(data, 4);
            if (magic == ZstdDecoder.Magic)
            {
                return ZstdDecoder.Decompress(data, 4, data.Length - 4, (int)size);
            }

            if (magic == Lz4Decoder.Magic)
            {
                return Lz4Decoder.Decompress(data, 4, data.Length - 4, (int)size);
            }

            return LzmaDecoder.Decompress(data, 4, data.Length - 4, (int)size);
        }
    }
}
