using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Packs;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher.Core.Conflicts
{
    /// <summary>One value of a colliding row (or loc entry, or file), as the winner has it and as the loser has it.</summary>
    public sealed class ValueDifference
    {
        /// <summary>Row key, loc key or file path.</summary>
        public string Key { get; set; }

        /// <summary>Column name; "text" / "tooltip" for loc entries, "size" / "content" for files.</summary>
        public string Column { get; set; }

        public string WinnerValue { get; set; }
        public string LoserValue { get; set; }

        public bool Differs { get { return !string.Equals(WinnerValue, LoserValue, StringComparison.Ordinal); } }
    }

    /// <summary>
    /// Opens the two sides of a conflict and puts their values next to each other, so you can see what a mod really
    /// changes instead of just which key collides. Decoded files are kept while the conflicts window is open.
    /// </summary>
    public sealed class ConflictDetails
    {
        // What the values panel shows when a side has nothing to show, in the language in use.
        public static string Missing { get { return Lang.T("(column not in this version of the table)"); } }
        public static string NoRow { get { return Lang.T("(no such row)"); } }

        private readonly Schema schema;
        private readonly Dictionary<string, PackFile> packs = new Dictionary<string, PackFile>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Decoded> files = new Dictionary<string, Decoded>(StringComparer.OrdinalIgnoreCase);

        public ConflictDetails(Schema schema)
        {
            this.schema = schema;
        }

        /// <summary>
        /// Values of one colliding DB row (table != null) or loc entry (table == null), column by column.
        /// Columns are matched by name, so two different versions of a table still line up.
        /// </summary>
        public List<ValueDifference> CompareRow(string winnerPack, string winnerFile, string loserPack, string loserFile, string table, string key)
        {
            Decoded winner = Open(winnerPack, winnerFile, table);
            Decoded loser = Open(loserPack, loserFile, table);
            var result = new List<ValueDifference>();

            // Usually one row each. Tables that keep several rows under one key get them paired up in order, and a
            // side that has fewer simply shows "no such row" for the rest.
            List<Dictionary<string, string>> winnerRows = winner.Values(key);
            List<Dictionary<string, string>> loserRows = loser.Values(key);
            int count = Math.Max(1, Math.Max(winnerRows.Count, loserRows.Count));
            for (int row = 0; row < count; row++)
            {
                Dictionary<string, string> winnerValues = row < winnerRows.Count ? winnerRows[row] : null;
                Dictionary<string, string> loserValues = row < loserRows.Count ? loserRows[row] : null;
                foreach (string column in winner.Columns.Concat(loser.Columns.Where(name => !winner.Columns.Contains(name))))
                {
                    string winnerValue;
                    string loserValue;
                    result.Add(new ValueDifference
                    {
                        Key = count > 1 ? key + "   " + Lang.T("(row {0} of {1})", row + 1, count) : key,
                        Column = column,
                        WinnerValue = winnerValues == null ? NoRow : winnerValues.TryGetValue(column, out winnerValue) ? winnerValue : Missing,
                        LoserValue = loserValues == null ? NoRow : loserValues.TryGetValue(column, out loserValue) ? loserValue : Missing,
                    });
                }
            }

            return result;
        }

        /// <summary>Size of a file both mods ship, and whether the bytes are the same.</summary>
        public List<ValueDifference> CompareFile(string winnerPack, string loserPack, string path)
        {
            PackEntry winner = Entry(winnerPack, path);
            PackEntry loser = Entry(loserPack, path);
            var result = new List<ValueDifference>
            {
                new ValueDifference
                {
                    Key = path,
                    Column = Lang.T("size"),
                    WinnerValue = winner == null ? Lang.T("(not found)") : Lang.T("{0} bytes", winner.Size.ToString("N0")),
                    LoserValue = loser == null ? Lang.T("(not found)") : Lang.T("{0} bytes", loser.Size.ToString("N0")),
                },
            };

            if (winner != null && loser != null)
            {
                // Same size is the only case worth reading both for; and not for huge files.
                string verdict = winner.Size != loser.Size ? "different"
                    : winner.Size > 64 * 1024 * 1024 ? Lang.T("same size (too big to compare)")
                    : Pack(winnerPack).ReadEntryData(winner).SequenceEqual(Pack(loserPack).ReadEntryData(loser)) ? "identical" : "different";
                result.Add(new ValueDifference
                {
                    Key = path,
                    Column = Lang.T("content"),
                    WinnerValue = verdict == "identical" ? Lang.T("identical in both mods") : verdict == "different" ? Lang.T("this version is used") : verdict,
                    LoserValue = verdict == "identical" ? Lang.T("identical in both mods") : verdict == "different" ? Lang.T("ignored by the game") : verdict,
                });
            }

            return result;
        }

        /// <summary>Raw bytes of one file of a pack, or null when the pack doesn't have it (any more).</summary>
        public byte[] ReadFile(string packPath, string path)
        {
            PackEntry entry = Entry(packPath, path);
            return entry == null ? null : Pack(packPath).ReadEntryData(entry);
        }

        /// <summary>
        /// Text of a file if it looks like text (scripts, xml, csv...), null for binary stuff. Rome II mixes UTF-8 and
        /// UTF-16, so the byte order mark decides, and UTF-16 without one is recognised by its zero bytes.
        /// </summary>
        public static string AsText(byte[] data)
        {
            if (data == null)
            {
                return null;
            }

            if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
            {
                return System.Text.Encoding.Unicode.GetString(data, 2, data.Length - 2);
            }

            if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF)
            {
                return System.Text.Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2);
            }

            int sample = Math.Min(data.Length, 4096);
            int zeroes = 0;
            int zeroesAtOdd = 0;
            for (int i = 0; i < sample; i++)
            {
                if (data[i] == 0)
                {
                    zeroes++;
                    if ((i & 1) == 1) zeroesAtOdd++;
                }
                else if (data[i] < 9 || (data[i] > 13 && data[i] < 32 && data[i] != 27))
                {
                    return null;
                }
            }

            if (zeroes == 0)
            {
                int start = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF ? 3 : 0;
                return System.Text.Encoding.UTF8.GetString(data, start, data.Length - start);
            }

            // Every other byte zero: plain ASCII saved as UTF-16.
            return zeroes == zeroesAtOdd && zeroes >= sample / 2 - 1 ? System.Text.Encoding.Unicode.GetString(data) : null;
        }

        private PackFile Pack(string packPath)
        {
            PackFile pack;
            if (!packs.TryGetValue(packPath, out pack))
            {
                pack = PackFile.Read(packPath);
                packs[packPath] = pack;
            }

            return pack;
        }

        private PackEntry Entry(string packPath, string path)
        {
            return Pack(packPath).Entries.FirstOrDefault(entry => string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase));
        }

        private Decoded Open(string packPath, string file, string table)
        {
            string cacheKey = packPath + "|" + file;
            Decoded decoded;
            if (files.TryGetValue(cacheKey, out decoded))
            {
                return decoded;
            }

            PackEntry entry = Entry(packPath, file);
            if (entry == null)
            {
                throw new FileNotFoundException(file + " isn't in " + Path.GetFileName(packPath) + " any more. Refresh the mod list.");
            }

            byte[] data = Pack(packPath).ReadEntryData(entry);
            decoded = table != null ? Decoded.FromTable(DbTable.Decode(data, table, schema)) : Decoded.FromLoc(LocFile.Decode(data));
            files[cacheKey] = decoded;
            return decoded;
        }

        /// <summary>A decoded table fragment or loc file, reduced to "key gives column values".</summary>
        private sealed class Decoded
        {
            public List<string> Columns = new List<string>();
            private readonly Dictionary<string, List<Dictionary<string, string>>> rows = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.Ordinal);

            /// <summary>Every row filed under this key (empty list when there's none).</summary>
            public List<Dictionary<string, string>> Values(string key)
            {
                List<Dictionary<string, string>> values;
                return rows.TryGetValue(key, out values) ? values : new List<Dictionary<string, string>>();
            }

            private void Add(string key, Dictionary<string, string> values)
            {
                List<Dictionary<string, string>> list;
                if (!rows.TryGetValue(key, out list))
                {
                    list = new List<Dictionary<string, string>>();
                    rows[key] = list;
                }

                // The very same row twice is just a duplicate, no need to show it twice.
                if (!list.Any(other => other.Count == values.Count && other.All(pair => values.ContainsKey(pair.Key) && values[pair.Key] == pair.Value)))
                {
                    list.Add(values);
                }
            }

            public static Decoded FromTable(DbTable table)
            {
                var decoded = new Decoded { Columns = table.Definition.Fields.Select(field => field.Name).ToList() };
                List<string> keys = table.Keys();
                for (int row = 0; row < table.Rows.Count; row++)
                {
                    var values = new Dictionary<string, string>(StringComparer.Ordinal);
                    for (int column = 0; column < decoded.Columns.Count && column < table.Rows[row].Length; column++)
                    {
                        values[decoded.Columns[column]] = DbTable.ValueToString(table.Rows[row][column]);
                    }

                    decoded.Add(keys[row], values);
                }

                return decoded;
            }

            public static Decoded FromLoc(LocFile loc)
            {
                var decoded = new Decoded { Columns = new List<string> { "text", "tooltip" } };
                foreach (LocEntry entry in loc.Entries)
                {
                    if (!decoded.rows.ContainsKey(entry.Key))
                    {
                        decoded.Add(entry.Key, new Dictionary<string, string>(StringComparer.Ordinal)
                        {
                            { "text", entry.Text ?? string.Empty },
                            { "tooltip", entry.Tooltip ? "true" : "false" },
                        });
                    }
                }

                return decoded;
            }
        }
    }
}
