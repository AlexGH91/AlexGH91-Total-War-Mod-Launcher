using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Packs;

namespace TotalWarModLauncher.Core.Conflicts
{
    /// <summary>A DB or loc row to copy into the patch: the key, and which file of the winner has it.</summary>
    public sealed class PatchRow
    {
        public string Key { get; private set; }
        public string SourceFile { get; private set; }

        public PatchRow(string key, string sourceFile)
        {
            Key = key;
            SourceFile = sourceFile;
        }
    }

    /// <summary>What happened when we added stuff to the patch.</summary>
    public sealed class PatchResult
    {
        public string PatchPath { get; internal set; }
        public int RowsCopied { get; internal set; }
        public List<string> FilesWritten { get; private set; }
        public List<string> MissingKeys { get; private set; }

        public PatchResult()
        {
            FilesWritten = new List<string>();
            MissingKeys = new List<string>();
        }
    }

    /// <summary>
    /// The compatibility patch: a small mod pack in /data with copies of whatever the user wants to win.
    ///
    /// The trick: when two DB (or loc) files have the same key, Total War keeps the row from the file whose name
    /// sorts first, no matter the pack order. So we copy the chosen rows byte for byte into files starting with
    /// "!!!!!!!!", and they beat everything.
    ///
    /// One patch file per source file ("db/table/!!!!!!!!r2l_&lt;tag&gt;_&lt;source file name&gt;"). Every fix you make
    /// goes into its own new pack; the tag keeps the files of different patches apart and makes the newest one sort first,
    /// so a later fix beats an earlier one on the same row.
    /// </summary>
    public static class PatchBuilder
    {
        /// <summary>Name a new patch gets. You can rename it afterwards, the settings remember the new name.</summary>
        public const string PatchPackName = "!!!r2l_compatibility_patch.pack";
        public const string FilePrefix = "!!!!!!!!r2l_";

        /// <summary>
        /// A free pack name for the next patch: the default name first, then "..._2", "..._3" and so on. Names in
        /// <paramref name="taken"/> are skipped too (patches that exist only in a preset, for instance).
        /// </summary>
        public static string NewPatchName(string dataPath, IEnumerable<string> taken = null)
        {
            var used = new HashSet<string>(taken ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            string stem = Path.GetFileNameWithoutExtension(PatchPackName);
            for (int number = 1; ; number++)
            {
                string name = number == 1 ? PatchPackName : stem + "_" + number + ".pack";
                if (!used.Contains(name) && !File.Exists(Path.Combine(dataPath, name)))
                {
                    return name;
                }
            }
        }

        /// <summary>
        /// A free pack name for a patch made from the conflicts of one mod, named after that mod so you can tell your
        /// patches apart: "DEI Equilibrium.pack" gives "DEI Equilibrium Patch.pack", then "... Patch 2.pack" and so on
        /// ("my_mod.pack" gives "my_mod_patch.pack").
        /// </summary>
        public static string NewPatchNameFor(string dataPath, string modPackName, IEnumerable<string> taken = null)
        {
            string stem = SafeFileStem(Path.GetFileNameWithoutExtension(modPackName ?? string.Empty));
            if (stem.Length == 0)
            {
                return NewPatchName(dataPath, taken);
            }

            var used = new HashSet<string>(taken ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            bool spaced = stem.Contains(" ") || !stem.Contains("_");
            for (int number = 1; ; number++)
            {
                string name = stem + (spaced ? " Patch" : "_patch") + (number == 1 ? string.Empty : (spaced ? " " : "_") + number) + ".pack";
                if (!used.Contains(name) && !File.Exists(Path.Combine(dataPath, name)))
                {
                    return name;
                }
            }
        }

        /// <summary>
        /// A mod's title turned into something safe to use as a pack file name: letters, digits, spaces and . _ - ( )
        /// stay, everything else (| : / quotes...) becomes a space. Kept reasonably short.
        /// </summary>
        public static string SafeFileStem(string title)
        {
            var clean = new System.Text.StringBuilder();
            foreach (char character in title ?? string.Empty)
            {
                bool keep = char.IsLetterOrDigit(character) || character == ' ' || character == '.' || character == '_' || character == '-' || character == '(' || character == ')';
                char next = keep ? character : ' ';
                if (next == ' ' && (clean.Length == 0 || clean[clean.Length - 1] == ' '))
                {
                    continue;
                }

                clean.Append(next);
            }

            string stem = clean.ToString().Trim(' ', '.');
            return stem.Length > 60 ? stem.Substring(0, 60).Trim(' ', '.') : stem;
        }

        /// <summary>
        /// Tag for the files inside patch number <paramref name="sequence"/>. It counts down, so a newer patch gets a
        /// smaller tag and its files sort before the older ones.
        /// </summary>
        public static string FileTag(int sequence)
        {
            return Math.Max(0, 99999 - sequence).ToString("D5");
        }

        /// <summary>True for the names <see cref="NewPatchName"/> hands out.</summary>
        public static bool IsDefaultPatchName(string name)
        {
            string stem = Path.GetFileNameWithoutExtension(PatchPackName);
            if (string.IsNullOrEmpty(name) || !name.EndsWith(".pack", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string rest = Path.GetFileNameWithoutExtension(name);
            if (string.Equals(rest, stem, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int number;
            return rest.StartsWith(stem + "_", StringComparison.OrdinalIgnoreCase) && int.TryParse(rest.Substring(stem.Length + 1), out number);
        }

        public static string PatchPath(string dataPath, string patchName = PatchPackName)
        {
            return Path.Combine(dataPath, string.IsNullOrEmpty(patchName) ? PatchPackName : patchName);
        }

        /// <summary>Copy these rows of a mod into the patch. Pass table = null for loc entries.</summary>
        public static PatchResult AddRows(string dataPath, string winnerPackPath, string table, IEnumerable<PatchRow> rows, Schema schema, string patchName = PatchPackName, string fileTag = null)
        {
            var result = new PatchResult { PatchPath = PatchPath(dataPath, patchName) };
            if (string.Equals(Path.GetFullPath(winnerPackPath), Path.GetFullPath(result.PatchPath), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The patch itself can't be the source of a patch.");
            }

            Dictionary<string, byte[]> patchFiles = File.Exists(result.PatchPath)
                ? PackWriter.ReadAll(result.PatchPath)
                : new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

            PackFile winner = PackFile.Read(winnerPackPath);
            foreach (IGrouping<string, PatchRow> bySource in rows.GroupBy(row => row.SourceFile, StringComparer.OrdinalIgnoreCase))
            {
                PackEntry entry = winner.Entries.FirstOrDefault(item => string.Equals(item.Path, bySource.Key, StringComparison.OrdinalIgnoreCase));
                if (entry == null)
                {
                    result.MissingKeys.AddRange(bySource.Select(row => row.Key));
                    continue;
                }

                byte[] sourceData = winner.ReadEntryData(entry);
                var wanted = new HashSet<string>(bySource.Select(row => row.Key), StringComparer.Ordinal);
                string patchFilePath = PatchFilePath(entry.Path, fileTag);

                byte[] existing;
                patchFiles.TryGetValue(patchFilePath, out existing);

                byte[] patchData = table != null
                    ? BuildDbFragment(sourceData, table, schema, wanted, existing, result)
                    : BuildLocFragment(sourceData, wanted, existing, result);

                if (patchData != null)
                {
                    patchFiles[patchFilePath] = patchData;
                    result.FilesWritten.Add(patchFilePath);
                }
            }

            if (result.FilesWritten.Count > 0)
            {
                PackWriter.Write(result.PatchPath, PackFileType.Mod, patchFiles, winner.Version, winner.Subheader);
            }

            return result;
        }

        /// <summary>
        /// Copy whole files into the patch, same path. Here the file-name trick doesn't help, the pack higher in the
        /// load order wins, so the patch has to sit above the others (we put it at the very top).
        /// </summary>
        public static PatchResult AddFiles(string dataPath, string winnerPackPath, IEnumerable<string> paths, string patchName = PatchPackName)
        {
            var result = new PatchResult { PatchPath = PatchPath(dataPath, patchName) };
            if (string.Equals(Path.GetFullPath(winnerPackPath), Path.GetFullPath(result.PatchPath), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The patch itself can't be the source of a patch.");
            }

            Dictionary<string, byte[]> patchFiles = File.Exists(result.PatchPath)
                ? PackWriter.ReadAll(result.PatchPath)
                : new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

            PackFile winner = PackFile.Read(winnerPackPath);
            using (var stream = new FileStream(winnerPackPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                foreach (string path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    PackEntry entry = winner.Entries.FirstOrDefault(item => string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase));
                    if (entry == null)
                    {
                        result.MissingKeys.Add(path);
                        continue;
                    }

                    // Packs don't care about case, so drop any old copy with different casing before adding.
                    string previous = patchFiles.Keys.FirstOrDefault(key => string.Equals(key, entry.Path, StringComparison.OrdinalIgnoreCase));
                    if (previous != null)
                    {
                        patchFiles.Remove(previous);
                    }

                    patchFiles[entry.Path] = winner.ReadEntryData(stream, entry);
                    result.FilesWritten.Add(entry.Path);
                    result.RowsCopied++;
                }
            }

            if (result.FilesWritten.Count > 0)
            {
                PackWriter.Write(result.PatchPath, PackFileType.Mod, patchFiles, winner.Version, winner.Subheader);
            }

            return result;
        }

        /// <summary>Undo: take files out of the patch. An empty patch gets deleted.</summary>
        public static int RemoveFiles(string dataPath, IEnumerable<string> paths, string patchName = PatchPackName)
        {
            string patchPath = PatchPath(dataPath, patchName);
            if (!File.Exists(patchPath))
            {
                return 0;
            }

            Dictionary<string, byte[]> patchFiles = PackWriter.ReadAll(patchPath);
            int removed = 0;
            foreach (string path in paths)
            {
                string key = patchFiles.Keys.FirstOrDefault(item => string.Equals(item, path, StringComparison.OrdinalIgnoreCase));
                if (key != null && patchFiles.Remove(key))
                {
                    removed++;
                }
            }

            if (patchFiles.Count == 0)
            {
                File.Delete(patchPath);
            }
            else if (removed > 0)
            {
                PackFile current = PackFile.Read(patchPath);
                PackWriter.Write(patchPath, PackFileType.Mod, patchFiles, current.Version, current.Subheader);
            }

            return removed;
        }

        /// <summary>e.g. "db/units_tables/my_units" -> "db/units_tables/!!!!!!!!r2l_my_units".</summary>
        public static string PatchFilePath(string sourcePath, string fileTag = null)
        {
            int slash = sourcePath.LastIndexOf('/');
            string folder = slash >= 0 ? sourcePath.Substring(0, slash + 1) : string.Empty;
            string name = slash >= 0 ? sourcePath.Substring(slash + 1) : sourcePath;
            return folder + FilePrefix + (string.IsNullOrEmpty(fileTag) ? string.Empty : fileTag + "_") + name;
        }

        private static byte[] BuildDbFragment(byte[] sourceData, string table, Schema schema, HashSet<string> wanted, byte[] existing, PatchResult result)
        {
            DbTable source = DbTable.Decode(sourceData, table, schema);
            List<string> sourceKeys = source.Keys();
            if (sourceKeys == null)
            {
                throw new InvalidOperationException("Table " + table + " has no key columns: its rows can't collide.");
            }

            List<int> rows = IndexesOf(sourceKeys, wanted, result, true);
            if (rows.Count == 0)
            {
                return null;
            }

            // Already copied rows from this file before? Merge, as long as the table version didn't change in between.
            if (existing != null)
            {
                try
                {
                    DbTable previous = DbTable.Decode(existing, table, schema);
                    if (previous.Version == source.Version && previous.Definition == source.Definition)
                    {
                        HashSet<string> newKeys = new HashSet<string>(rows.Select(index => sourceKeys[index]), StringComparer.Ordinal);
                        List<string> previousKeys = previous.Keys();
                        List<int> keep = Enumerable.Range(0, previous.Rows.Count).Where(index => !newKeys.Contains(previousKeys[index])).ToList();
                        return Concat(source.BuildSubset(sourceData, rows), previous.BuildSubset(existing, keep), source.CountOffset, rows.Count + keep.Count);
                    }
                }
                catch (InvalidDataException)
                {
                    // Old patch file is broken somehow, just overwrite it.
                }
            }

            return source.BuildSubset(sourceData, rows);
        }

        private static byte[] BuildLocFragment(byte[] sourceData, HashSet<string> wanted, byte[] existing, PatchResult result)
        {
            LocFile source = LocFile.Decode(sourceData);
            List<string> sourceKeys = source.Entries.Select(entry => entry.Key).ToList();
            List<int> rows = IndexesOf(sourceKeys, wanted, result, false);
            if (rows.Count == 0)
            {
                return null;
            }

            if (existing != null)
            {
                try
                {
                    LocFile previous = LocFile.Decode(existing);
                    HashSet<string> newKeys = new HashSet<string>(rows.Select(index => sourceKeys[index]), StringComparer.Ordinal);
                    List<int> keep = Enumerable.Range(0, previous.Entries.Count).Where(index => !newKeys.Contains(previous.Entries[index].Key)).ToList();
                    return Concat(source.BuildSubset(sourceData, rows), previous.BuildSubset(existing, keep), LocFile.CountOffset, rows.Count + keep.Count);
                }
                catch (InvalidDataException)
                {
                    // Old patch file is broken somehow, just overwrite it.
                }
            }

            return source.BuildSubset(sourceData, rows);
        }

        /// <summary>Row indexes for the keys we want. Duplicated key inside the file? First one wins, like in game.</summary>
        /// <summary>
        /// Rows to copy for the wanted keys. In DB tables every row with the key goes (some tables keep several rows
        /// under one key, and half of them would be a different thing); in loc files the first one is enough.
        /// </summary>
        private static List<int> IndexesOf(List<string> keys, HashSet<string> wanted, PatchResult result, bool everyRow)
        {
            var found = new HashSet<string>(StringComparer.Ordinal);
            var indexes = new List<int>();
            for (int i = 0; i < keys.Count; i++)
            {
                if (wanted.Contains(keys[i]) && (found.Add(keys[i]) || everyRow))
                {
                    indexes.Add(i);
                }
            }

            result.RowsCopied += found.Count;
            result.MissingKeys.AddRange(wanted.Where(key => !found.Contains(key)));
            return indexes;
        }

        /// <summary>Glue two subsets together: header from the first, rows from both.</summary>
        private static byte[] Concat(byte[] first, byte[] second, int countOffset, int totalRows)
        {
            int headerAndCount = countOffset + 4;
            var result = new byte[first.Length + second.Length - headerAndCount];
            Buffer.BlockCopy(first, 0, result, 0, first.Length);
            Buffer.BlockCopy(second, headerAndCount, result, first.Length, second.Length - headerAndCount);
            BitConverter.GetBytes((uint)totalRows).CopyTo(result, countOffset);
            return result;
        }
    }
}
