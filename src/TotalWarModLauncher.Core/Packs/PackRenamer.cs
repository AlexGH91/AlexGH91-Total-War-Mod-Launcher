using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TotalWarModLauncher.Core.Binary;

namespace TotalWarModLauncher.Core.Packs
{
    /// <summary>
    /// Renames files inside a pack (PFH2 to PFH6) without unpacking it: only the file index is rewritten, header, dependencies,
    /// flags and every byte of file data are copied as they are. Works on multi-GB packs, nothing is held in memory.
    /// </summary>
    public static class PackRenamer
    {
        private const uint FlagHasExtendedHeader = 0x100;
        private const uint FlagHasEncryptedIndex = 0x80;
        private const uint FlagHasIndexWithTimestamps = 0x40;

        /// <summary>
        /// Renames (old path -> new path, forward slashes) inside the pack. Goes through a temp file next to the pack,
        /// so a crash half way leaves the original alone. Returns how many files were renamed.
        /// </summary>
        public static int Rename(string packPath, IDictionary<string, string> renames)
        {
            var wanted = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> rename in renames)
            {
                wanted[rename.Key.Replace('\\', '/')] = rename.Value.Replace('/', '\\');
            }

            string temp = packPath + ".tmp";
            int renamed = 0;
            using (var source = new FileStream(packPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = new BinaryReader(source))
            {
                long start = reader.ReadFixedAscii(3) == "MFH" ? 8 : 0;
                source.Seek(start, SeekOrigin.Begin);
                string version = reader.ReadFixedAscii(4);
                if (!PackFile.IsSupportedVersion(version))
                {
                    throw new NotSupportedException("Only PFH2 to PFH6 packs can be edited.");
                }

                uint typeAndFlags = reader.ReadUInt32();
                if ((typeAndFlags & FlagHasEncryptedIndex) != 0)
                {
                    throw new NotSupportedException("Packs with an encrypted index can't be edited.");
                }

                reader.ReadUInt32();                                // Dependencies count.
                uint packsIndexSize = reader.ReadUInt32();
                uint filesCount = reader.ReadUInt32();
                long filesIndexSizeAt = source.Position;
                uint filesIndexSize = reader.ReadUInt32();
                bool longTimestamps = PackFile.HasLongTimestamps(version);
                source.Seek(longTimestamps ? 8 : 4, SeekOrigin.Current);  // Timestamp.

                // What sits between the header and the indexes: PFH6 has its 280 bytes, a few PFH4/PFH5 packs 20.
                source.Seek(version == "PFH6" ? PackFile.SubheaderSize : !longTimestamps && (typeAndFlags & FlagHasExtendedHeader) != 0 ? 20 : 0, SeekOrigin.Current);
                long filesIndexAt = source.Position + packsIndexSize;
                long dataAt = filesIndexAt + filesIndexSize;
                if (dataAt > source.Length)
                {
                    throw new InvalidDataException("Incomplete pack index.");
                }

                // New file index: same entries, same order, some with another name.
                source.Seek(filesIndexAt, SeekOrigin.Begin);
                bool hasTimestamps = (typeAndFlags & FlagHasIndexWithTimestamps) != 0;

                // Size, then the optional timestamp, then (PFH5) the compressed flag: all copied as they are.
                int fixedBytes = 4 + (hasTimestamps ? (longTimestamps ? 8 : 4) : 0) + (PackFile.HasCompressionFlag(version, typeAndFlags) ? 1 : 0);
                var index = new MemoryStream();
                var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var entries = new List<KeyValuePair<byte[], string>>();
                for (uint i = 0; i < filesCount; i++)
                {
                    byte[] sizes = reader.ReadExact(fixedBytes);
                    string name = reader.ReadNullTerminatedStringU8();
                    entries.Add(new KeyValuePair<byte[], string>(sizes, name));
                    existing.Add(name.Replace('\\', '/'));
                }

                foreach (KeyValuePair<byte[], string> entry in entries)
                {
                    string name = entry.Value;
                    string newName;
                    if (wanted.TryGetValue(name.Replace('\\', '/'), out newName) && !string.Equals(newName, name, StringComparison.Ordinal))
                    {
                        if (existing.Contains(newName.Replace('\\', '/')))
                        {
                            throw new InvalidOperationException("The pack already has a file called " + newName + ".");
                        }

                        name = newName;
                        renamed++;
                    }

                    index.Write(entry.Key, 0, entry.Key.Length);
                    byte[] nameBytes = Encoding.UTF8.GetBytes(name);
                    index.Write(nameBytes, 0, nameBytes.Length);
                    index.WriteByte(0);
                }

                if (renamed == 0)
                {
                    return 0;
                }

                using (var target = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    // Everything before the file index, with the new index size patched in.
                    source.Seek(0, SeekOrigin.Begin);
                    byte[] head = reader.ReadExact((int)filesIndexAt);
                    BitConverter.GetBytes((uint)index.Length).CopyTo(head, (int)filesIndexSizeAt);
                    target.Write(head, 0, head.Length);
                    index.WriteTo(target);

                    source.Seek(dataAt, SeekOrigin.Begin);
                    source.CopyTo(target, 1024 * 1024);
                }
            }

            File.Delete(packPath);
            File.Move(temp, packPath);
            return renamed;
        }
    }
}
