using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TotalWarModLauncher.Core.Binary;

namespace TotalWarModLauncher.Core.Data
{
    /// <summary>One line of a loc file: key, text, tooltip flag.</summary>
    public sealed class LocEntry
    {
        public string Key { get; set; }
        public string Text { get; set; }
        public bool Tooltip { get; set; }
    }

    /// <summary>
    /// A decoded .loc file (the game's text strings).
    ///
    /// Format taken from RPFM (https://github.com/Frodo45127/rpfm), rpfm_lib/src/files/loc.
    /// </summary>
    public sealed class LocFile
    {
        private const ushort ByteOrderMark = 0xFEFF;
        private const string Signature = "LOC";
        private const int HeaderSize = 14;

        public int Version { get; private set; }
        public List<LocEntry> Entries { get; private set; }

        /// <summary>Byte offset of each entry, so we can copy them out untouched.</summary>
        public List<int> RowStarts { get; private set; }

        /// <summary>Where the entry count sits (always 10 in Rome II locs).</summary>
        public const int CountOffset = 10;

        private LocFile()
        {
        }

        /// <summary>New loc file with just these entries, copied byte for byte (nothing gets re-encoded).</summary>
        public byte[] BuildSubset(byte[] originalData, IEnumerable<int> rowIndexes)
        {
            return DbTable.BuildSubset(originalData, CountOffset, RowStarts, rowIndexes);
        }

        public static bool IsLocPath(string path)
        {
            return path.EndsWith(".loc", StringComparison.OrdinalIgnoreCase);
        }

        public static LocFile Decode(byte[] data)
        {
            if (data.Length < HeaderSize)
            {
                throw new InvalidDataException("Not a loc file.");
            }

            using (var stream = new MemoryStream(data, false))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt16() != ByteOrderMark || reader.ReadFixedAscii(3) != Signature)
                {
                    throw new InvalidDataException("Not a loc file.");
                }

                reader.ReadByte();
                var loc = new LocFile { Version = reader.ReadInt32() };
                uint count = reader.ReadUInt32();

                loc.Entries = new List<LocEntry>((int)Math.Min(count, 4096));
                loc.RowStarts = new List<int>();
                for (uint i = 0; i < count; i++)
                {
                    loc.RowStarts.Add((int)stream.Position);
                    loc.Entries.Add(new LocEntry
                    {
                        Key = reader.ReadSizedStringU16(),
                        Text = reader.ReadSizedStringU16(),
                        Tooltip = reader.ReadStrictBool(),
                    });
                }

                if (stream.Position != stream.Length)
                {
                    throw new InvalidDataException("Loc file decoded only partially.");
                }

                return loc;
            }
        }
    }
}
