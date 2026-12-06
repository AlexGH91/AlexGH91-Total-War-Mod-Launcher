using System;
using System.Collections.Generic;
using System.IO;
using TotalWarModLauncher.Core.Binary;
using TotalWarModLauncher.Core.Compression;

namespace TotalWarModLauncher.Core.Packs
{
    /// <summary>Pack type, as written in the header.</summary>
    public enum PackFileType
    {
        Boot = 0,
        Release = 1,
        Patch = 2,
        Mod = 3,
        Movie = 4,
    }

    /// <summary>One file inside a pack.</summary>
    public sealed class PackEntry
    {
        public string Path { get; internal set; }
        public long Offset { get; internal set; }
        public uint Size { get; internal set; }
        public uint Timestamp { get; internal set; }

        /// <summary>Stored compressed (PFH5 packs only). <see cref="PackFile.ReadEntryData(PackEntry)"/> unpacks it for you.</summary>
        public bool IsCompressed { get; internal set; }

        public override string ToString()
        {
            return Path;
        }
    }

    /// <summary>
    /// Reads packs. The format grew a little with every game:
    /// - PFH2 / PFH3 (Shogun 2): 8 byte Windows timestamps.
    /// - PFH4 (Rome II, Attila, Thrones of Britannia, Warhammer): 4 byte timestamps.
    /// - PFH5 (Warhammer II and III, Three Kingdoms, Pharaoh): a "compressed" flag on every file.
    /// - PFH6 (Troy): PFH5 with 280 extra header bytes (game version, tool name).
    ///
    /// Opening a pack only reads the header and the file index, the data itself is read when you ask for it.
    /// Some DEI packs are huge, so this matters.
    ///
    /// Format worked out from RPFM (https://github.com/Frodo45127/rpfm), rpfm_lib/src/files/pack.
    /// </summary>
    public sealed class PackFile
    {
        private const string MfhPreamble = "MFH";

        private const uint FlagHasExtendedHeader = 0x100;
        private const uint FlagHasEncryptedIndex = 0x80;
        private const uint FlagHasIndexWithTimestamps = 0x40;
        private const uint FlagHasEncryptedData = 0x10;
        private const uint FlagHasCompressedData = 0x20;

        /// <summary>RPFM sneaks these into packs it saves. The game ignores them, RPFM hides them, so do we.</summary>
        private static readonly HashSet<string> RpfmReservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "dependencies_manager.rpfm_reserved",
            "dependencies_manager_v2.rpfm_reserved",
            "extra_packfile.rpfm_reserved",
            "settings.rpfm_reserved",
            "notes.rpfm_reserved",
        };

        private readonly List<PackEntry> entries = new List<PackEntry>();
        private readonly List<string> dependencies = new List<string>();

        public string DiskPath { get; private set; }
        public string Version { get; private set; }
        public PackFileType FileType { get; private set; }
        public uint Flags { get; private set; }
        public uint Timestamp { get; private set; }

        /// <summary>PFH6 only: the 280 bytes after the header, kept so a pack we write for the same game can carry them too.</summary>
        public byte[] Subheader { get; private set; }

        /// <summary>Size of the PFH6 block after the header.</summary>
        public const int SubheaderSize = 280;

        // 100 ns ticks per second and seconds between 1601 and 1970: PFH2/PFH3 store Windows file times.
        private const ulong WindowsTick = 10000000;
        private const ulong SecondsToUnixEpoch = 11644473600;

        /// <summary>Packs this one says it depends on.</summary>
        public IReadOnlyList<string> Dependencies { get { return dependencies; } }

        /// <summary>Files in the pack, in the order they're stored.</summary>
        public IReadOnlyList<PackEntry> Entries { get { return entries; } }

        public bool HasEncryptedData { get { return (Flags & FlagHasEncryptedData) != 0; } }

        private PackFile()
        {
        }

        /// <summary>Header only (version + type). Cheap, good for sorting out which packs are mods.</summary>
        public static PackFile ReadHeader(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new BinaryReader(stream))
            {
                var pack = new PackFile { DiskPath = path };
                pack.ReadPreambleAndType(reader);
                return pack;
            }
        }

        /// <summary>Header + file index.</summary>
        public static PackFile Read(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new BinaryReader(stream))
            {
                var pack = new PackFile { DiskPath = path };
                pack.ReadPreambleAndType(reader);

                if (!IsSupportedVersion(pack.Version))
                {
                    throw new NotSupportedException("Unsupported pack version " + pack.Version + " in " + System.IO.Path.GetFileName(path) + " (PFH2 to PFH6 are supported).");
                }

                pack.ReadIndex(reader);
                return pack;
            }
        }

        /// <summary>
        /// Change the pack type on disk (e.g. Movie -> Mod) and keep the flags. We only rewrite those 4 header bytes,
        /// nothing else in the file is touched.
        /// </summary>
        public static void SetFileType(string path, PackFileType newType)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            using (var reader = new BinaryReader(stream))
            using (var writer = new BinaryWriter(stream))
            {
                var pack = new PackFile { DiskPath = path };
                long start = pack.ReadPreambleAndType(reader);
                if (!IsSupportedVersion(pack.Version))
                {
                    throw new NotSupportedException("Unsupported pack version " + pack.Version + ".");
                }

                stream.Seek(start + 4, SeekOrigin.Begin);
                writer.Write(pack.Flags | (uint)newType);
                writer.Flush();
            }
        }

        public static bool IsSupportedVersion(string version)
        {
            return version == "PFH2" || version == "PFH3" || version == "PFH4" || version == "PFH5" || version == "PFH6";
        }

        /// <summary>PFH2 and PFH3 write every timestamp as 8 bytes, the later ones as 4.</summary>
        public static bool HasLongTimestamps(string version)
        {
            return version == "PFH2" || version == "PFH3";
        }

        /// <summary>Is there a "compressed" byte in front of every file name?</summary>
        public static bool HasCompressionFlag(string version, uint flags)
        {
            return version == "PFH6" || (version == "PFH5" && (flags & FlagHasExtendedHeader) == 0);
        }

        internal static uint FromFileTime(ulong fileTime)
        {
            ulong seconds = fileTime / WindowsTick;
            return seconds > SecondsToUnixEpoch ? (uint)Math.Min(uint.MaxValue, seconds - SecondsToUnixEpoch) : 0;
        }

        internal static ulong ToFileTime(uint unixSeconds)
        {
            return (unixSeconds + SecondsToUnixEpoch) * WindowsTick;
        }

        /// <summary>The bytes of one file in the pack (unpacked, if it's stored compressed).</summary>
        public byte[] ReadEntryData(PackEntry entry)
        {
            if (HasEncryptedData)
            {
                throw new NotSupportedException("Encrypted packs are not supported.");
            }

            using (var stream = new FileStream(DiskPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                return ReadEntryData(stream, entry);
            }
        }

        /// <summary>Same, but reusing a stream you already have open (much faster in a loop).</summary>
        public byte[] ReadEntryData(Stream stream, PackEntry entry)
        {
            byte[] data = ReadStoredData(stream, entry);
            return entry.IsCompressed ? PackCompression.Decompress(data) : data;
        }

        /// <summary>The bytes exactly as they sit in the pack, compressed or not. For copying files between packs untouched.</summary>
        public byte[] ReadStoredData(Stream stream, PackEntry entry)
        {
            stream.Seek(entry.Offset, SeekOrigin.Begin);
            var reader = new BinaryReader(stream);
            return reader.ReadExact((int)entry.Size);
        }

        /// <summary>Reads version and type, and gives back the offset where the real header starts.</summary>
        private long ReadPreambleAndType(BinaryReader reader)
        {
            if (reader.BaseStream.Length < 24)
            {
                throw new InvalidDataException("File too small to be a pack: " + DiskPath);
            }

            // Some Workshop packs come with an 8 byte "MFH" preamble before the actual header. Skip it.
            long start = reader.ReadFixedAscii(3) == MfhPreamble ? 8 : 0;
            reader.BaseStream.Seek(start, SeekOrigin.Begin);

            Version = reader.ReadFixedAscii(4);
            if (!Version.StartsWith("PFH", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Not a pack: " + DiskPath);
            }

            uint typeAndFlags = reader.ReadUInt32();
            uint type = typeAndFlags & 15;
            if (type > 4)
            {
                throw new InvalidDataException("Unknown pack type " + type + ": " + DiskPath);
            }

            FileType = (PackFileType)type;
            Flags = typeAndFlags & ~15u;
            return start;
        }

        private void ReadIndex(BinaryReader reader)
        {
            uint packsCount = reader.ReadUInt32();
            uint packsIndexSize = reader.ReadUInt32();
            uint filesCount = reader.ReadUInt32();
            uint filesIndexSize = reader.ReadUInt32();
            bool longTimestamps = HasLongTimestamps(Version);
            Timestamp = longTimestamps ? FromFileTime(reader.ReadUInt64()) : reader.ReadUInt32();

            if ((Flags & FlagHasEncryptedIndex) != 0)
            {
                throw new NotSupportedException("Packs with encrypted index are not supported: " + DiskPath);
            }

            if (longTimestamps && (Flags & FlagHasCompressedData) != 0)
            {
                throw new NotSupportedException("PFH3 packs with compressed data are not supported: " + DiskPath);
            }

            if (Version == "PFH6")
            {
                Subheader = reader.ReadExact(SubheaderSize);
            }
            else if (!longTimestamps)
            {
                int extendedHeaderSize = (Flags & FlagHasExtendedHeader) != 0 ? 20 : 0;
                reader.ReadExact(extendedHeaderSize);
            }

            long indexStart = reader.BaseStream.Position;
            long dataPosition = indexStart + packsIndexSize + filesIndexSize;
            if (dataPosition > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Incomplete pack index: " + DiskPath);
            }

            for (uint i = 0; i < packsCount; i++)
            {
                dependencies.Add(reader.ReadNullTerminatedStringU8());
            }

            reader.BaseStream.Seek(indexStart + packsIndexSize, SeekOrigin.Begin);

            bool hasTimestamps = (Flags & FlagHasIndexWithTimestamps) != 0;

            // PFH5 adds one byte per file: compressed or not. (Not in the "extended header" packs of Arena.)
            bool hasCompressionFlag = HasCompressionFlag(Version, Flags);
            for (uint i = 0; i < filesCount; i++)
            {
                uint size = reader.ReadUInt32();
                uint timestamp = !hasTimestamps ? 0 : longTimestamps ? FromFileTime(reader.ReadUInt64()) : reader.ReadUInt32();
                bool compressed = hasCompressionFlag && reader.ReadByte() != 0;
                string path = reader.ReadNullTerminatedStringU8().Replace('\\', '/');

                if (RpfmReservedNames.Contains(path))
                {
                    dataPosition += size;
                    continue;
                }

                entries.Add(new PackEntry
                {
                    Path = path,
                    Offset = dataPosition,
                    Size = size,
                    Timestamp = timestamp,
                    IsCompressed = compressed,
                });

                dataPosition += size;
            }

            if (dataPosition > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Pack data is truncated: " + DiskPath);
            }
        }
    }
}
