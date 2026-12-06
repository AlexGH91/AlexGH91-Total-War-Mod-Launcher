using System;
using System.IO;
using System.Text;

namespace TotalWarModLauncher.Core.Binary
{
    /// <summary>
    /// Little readers for the basic types Total War files use (packs, DB tables, locs). Everything is little endian.
    /// </summary>
    public static class BinaryReaderExtensions
    {
        /// <summary>Bool as one byte. Anything other than 0/1 means we're decoding garbage, so it throws.</summary>
        public static bool ReadStrictBool(this BinaryReader reader)
        {
            byte value = reader.ReadByte();
            if (value == 0) return false;
            if (value == 1) return true;
            throw new InvalidDataException("Invalid boolean value: " + value);
        }

        /// <summary>UTF-8 string with a u16 byte length in front.</summary>
        public static string ReadSizedStringU8(this BinaryReader reader)
        {
            int size = reader.ReadUInt16();
            byte[] bytes = ReadExact(reader, size);
            return Encoding.UTF8.GetString(bytes);
        }

        /// <summary>UTF-16 LE string with a u16 length (in characters, not bytes!) in front.</summary>
        public static string ReadSizedStringU16(this BinaryReader reader)
        {
            int size = reader.ReadUInt16();
            byte[] bytes = ReadExact(reader, size * 2);
            return Encoding.Unicode.GetString(bytes);
        }

        /// <summary>Optional UTF-8 string: a bool, then the string only if the bool is true.</summary>
        public static string ReadOptionalStringU8(this BinaryReader reader)
        {
            return reader.ReadStrictBool() ? reader.ReadSizedStringU8() : string.Empty;
        }

        /// <summary>Same thing for UTF-16.</summary>
        public static string ReadOptionalStringU16(this BinaryReader reader)
        {
            return reader.ReadStrictBool() ? reader.ReadSizedStringU16() : string.Empty;
        }

        /// <summary>Null terminated UTF-8 string (file paths in the pack index).</summary>
        public static string ReadNullTerminatedStringU8(this BinaryReader reader)
        {
            using (var buffer = new MemoryStream())
            {
                while (true)
                {
                    byte value = reader.ReadByte();
                    if (value == 0) break;
                    buffer.WriteByte(value);
                }

                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        /// <summary>ReadBytes quietly returns less at the end of the stream. This one throws instead.</summary>
        public static byte[] ReadExact(this BinaryReader reader, int count)
        {
            byte[] bytes = reader.ReadBytes(count);
            if (bytes.Length != count)
            {
                throw new EndOfStreamException("Expected " + count + " bytes, got " + bytes.Length + ".");
            }

            return bytes;
        }

        /// <summary>Fixed length ASCII, e.g. the "PFH4" magic.</summary>
        public static string ReadFixedAscii(this BinaryReader reader, int count)
        {
            return Encoding.ASCII.GetString(ReadExact(reader, count));
        }
    }
}
