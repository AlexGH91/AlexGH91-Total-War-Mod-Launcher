using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TotalWarModLauncher.Core.Packs
{
    /// <summary>
    /// Writes packs (PFH3 to PFH6) the same way RPFM writes a fresh mod pack: no flags, no dependencies, files sorted by path,
    /// backslashes in the paths. Only used for the compatibility patch.
    ///
    /// Format from RPFM (https://github.com/Frodo45127/rpfm), rpfm_lib/src/files/pack/pack_versions/pfh4.rs.
    /// </summary>
    public static class PackWriter
    {
        /// <summary>Write a pack from (path, data) pairs. Goes through a temp file so the old pack survives a crash.</summary>
        /// <param name="subheader">PFH6 only: the 280 header bytes of another pack of the same game, to reuse. Null writes a plain one.</param>
        public static void Write(string path, PackFileType type, IDictionary<string, byte[]> files, string version = "PFH4", byte[] subheader = null)
        {
            if (!PackFile.IsSupportedVersion(version))
            {
                throw new NotSupportedException("Can't write " + version + " packs.");
            }

            bool compressionFlag = PackFile.HasCompressionFlag(version, 0);

            List<KeyValuePair<string, byte[]>> sorted = files
                .Select(file => new KeyValuePair<string, byte[]>(file.Key.Replace('/', '\\'), file.Value))
                .OrderBy(file => file.Key.ToLowerInvariant(), StringComparer.Ordinal)
                .ToList();

            var index = new MemoryStream();
            using (var indexWriter = new BinaryWriter(index, Encoding.UTF8, true))
            {
                foreach (KeyValuePair<string, byte[]> file in sorted)
                {
                    indexWriter.Write((uint)file.Value.Length);
                    if (compressionFlag)
                    {
                        indexWriter.Write((byte)0);                 // Not compressed.
                    }

                    indexWriter.Write(Encoding.UTF8.GetBytes(file.Key));
                    indexWriter.Write((byte)0);
                }
            }

            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes(version));
                writer.Write((uint)type);
                writer.Write(0u);                                   // Dependencies count.
                writer.Write(0u);                                   // Dependencies index size.
                writer.Write((uint)sorted.Count);
                writer.Write((uint)index.Length);
                uint now = (uint)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                if (PackFile.HasLongTimestamps(version))
                {
                    writer.Write(PackFile.ToFileTime(now));
                }
                else
                {
                    writer.Write(now);
                }

                if (version == "PFH6")
                {
                    writer.Write(subheader != null && subheader.Length == PackFile.SubheaderSize ? subheader : DefaultSubheader());
                }

                index.WriteTo(stream);

                foreach (KeyValuePair<string, byte[]> file in sorted)
                {
                    writer.Write(file.Value);
                }
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temp, path);
        }

        /// <summary>PFH6 block after the header: marker, version 1, game version and build 0, tool name, 256 spare bytes.</summary>
        private static byte[] DefaultSubheader()
        {
            var block = new byte[PackFile.SubheaderSize];
            BitConverter.GetBytes(0x12345678u).CopyTo(block, 0);
            BitConverter.GetBytes(1u).CopyTo(block, 4);
            Encoding.ASCII.GetBytes("RPFM").CopyTo(block, 16);
            return block;
        }

        /// <summary>Whole pack into memory. Fine for our patch, don't do this with a 2 GB overhaul.</summary>
        public static Dictionary<string, byte[]> ReadAll(string path)
        {
            PackFile pack = PackFile.Read(path);
            var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                foreach (PackEntry entry in pack.Entries)
                {
                    files[entry.Path] = pack.ReadEntryData(stream, entry);
                }
            }

            return files;
        }
    }
}
