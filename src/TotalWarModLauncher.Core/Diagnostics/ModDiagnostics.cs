using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TotalWarModLauncher.Core.Conflicts;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Game;
using TotalWarModLauncher.Core.Packs;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher.Core.Diagnostics
{
    public enum Severity
    {
        /// <summary>Good to know, not a problem by itself.</summary>
        Info,

        /// <summary>Can break things or crash, depending on what the game does with it.</summary>
        Warning,

        /// <summary>The game is very likely to crash or ignore the mod.</summary>
        Error,
    }

    /// <summary>One problem found in a mod.</summary>
    public sealed class ModIssue
    {
        public string ModId { get; set; }
        public Severity Severity { get; set; }

        /// <summary>Short label for grouping: "Outdated table", "Missing reference"...</summary>
        public string Kind { get; set; }

        /// <summary>One line saying what's wrong.</summary>
        public string Title { get; set; }

        /// <summary>Why it matters and what to do about it.</summary>
        public string Detail { get; set; }

        /// <summary>File inside the pack the issue is about, if any.</summary>
        public string FilePath { get; set; }

        /// <summary>A few concrete cases (row key -> bad value and so on). Capped, the count is in the title.</summary>
        public List<string> Examples { get; set; }

        public ModIssue()
        {
            Examples = new List<string>();
        }
    }

    public sealed class DiagnosticsResult
    {
        public List<ModIssue> Issues { get; private set; }

        /// <summary>Things we couldn't check (unreadable vanilla packs and so on). Not the mods' fault.</summary>
        public List<string> Notes { get; private set; }

        public int VanillaPackCount { get; internal set; }

        public DiagnosticsResult()
        {
            Issues = new List<ModIssue>();
            Notes = new List<string>();
        }

        public IEnumerable<ModIssue> For(string modId)
        {
            return Issues.Where(issue => string.Equals(issue.ModId, modId, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Looks for the stuff that usually makes Rome II crash (most of the time right when the campaign loads):
    ///
    /// - Outdated tables: the mod ships a table in a version the game itself doesn't use anywhere (columns added or
    ///   removed by a patch). The game can't read it and dies. By far the most common one. A version that any game
    ///   pack uses is fine, since the game loads those too.
    /// - Unreadable tables: not even our schema can decode them, so they're broken or for another game.
    /// - Missing references: a row points to something that's in neither the game nor the active mods. Every mod
    ///   builds on the game and on other mods, and this is how a missing piece shows up. To avoid false alarms the
    ///   base game is the judge: a link is only checked if the game's own rows always keep it (the game has rows
    ///   with broken variants links, for one, and runs fine, so it doesn't rely on that link). When possible it
    ///   also says which inactive mod has the missing piece, or which mod dropped it from a game table.
    /// - Whole vanilla tables replaced (note only): the mod ships a file with the same path as the game's own.
    ///   Overhauls do it on purpose; it only matters when another mod expects the dropped rows.
    /// - Missing files: a DB value that looks like a file path (a picture) and isn't in any pack.
    /// - Missing dependencies: packs the mod says it needs, which aren't active.
    ///
    /// It reads the game's own packs to know the real table versions and rows, so it needs the install.
    /// </summary>
    public static class ModDiagnostics
    {
        private const int MaxExamples = 12;
        private static readonly string[] PictureExtensions = { ".png", ".dds", ".tga", ".jpg" };

        /// <summary>Who provides a file in the end: vanilla pack or mod, with the entry to read it.</summary>
        private sealed class Source
        {
            public string Owner;
            public bool IsVanilla;
            public PackFile Pack;
            public PackEntry Entry;
        }

        /// <param name="mods">Active mods in load order (first = highest priority).</param>
        /// <param name="inactiveMods">Installed but switched off. Only used to say "what's missing is in this mod, turn it on".</param>
        public static DiagnosticsResult Run(GameInstall install, IList<ModRef> mods, Schema schema, CancellationToken cancellation, IProgress<string> progress = null, IList<ModRef> inactiveMods = null)
        {
            var result = new DiagnosticsResult();
            Report(progress, Lang.T("Reading the game's own packs…"));

            // ---- 1. Vanilla files. Later pack names win (patch packs override data.pack).
            var vanilla = new Dictionary<string, Source>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> vanillaNames = install.VanillaPacks();
            List<string> vanillaPaths = Directory.Exists(install.DataPath)
                ? Directory.GetFiles(install.DataPath, "*.pack").Where(path => vanillaNames.Contains(Path.GetFileName(path))).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList()
                : new List<string>();

            foreach (string path in vanillaPaths)
            {
                cancellation.ThrowIfCancellationRequested();
                try
                {
                    PackFile pack = PackFile.Read(path);
                    if (pack.HasEncryptedData)
                    {
                        continue;
                    }

                    result.VanillaPackCount++;
                    foreach (PackEntry entry in pack.Entries)
                    {
                        vanilla[entry.Path] = new Source { Owner = Path.GetFileName(path), IsVanilla = true, Pack = pack, Entry = entry };
                    }
                }
                catch (Exception error)
                {
                    result.Notes.Add(Lang.T("Couldn't read {0}: {1}", Path.GetFileName(path), error.Message));
                }
            }

            if (result.VanillaPackCount == 0)
            {
                result.Notes.Add(Lang.T("No game packs found in {0}: version and reference checks need them, so they were skipped.", install.DataPath));
            }

            // ---- 2. Mod packs and the files that actually end up in the game.
            Report(progress, Lang.T("Reading the mods…"));
            var packs = new Dictionary<string, PackFile>(StringComparer.OrdinalIgnoreCase);
            foreach (ModRef mod in mods)
            {
                try
                {
                    packs[mod.Id] = PackFile.Read(mod.PackPath);
                }
                catch (Exception error)
                {
                    result.Issues.Add(new ModIssue
                    {
                        ModId = mod.Id,
                        Severity = Severity.Error,
                        Kind = Lang.T("Broken pack"),
                        Title = Lang.T("The pack can't be read: {0}", error.Message),
                        Detail = Lang.T("If we can't read it, the game probably can't either. Download it again, or remove it."),
                    });
                }
            }

            var effective = new Dictionary<string, Source>(vanilla, StringComparer.OrdinalIgnoreCase);

            // Lowest priority first, so higher ones overwrite. Movie packs beat every mod pack.
            IEnumerable<ModRef> lowToHigh = mods.Where(mod => !mod.IsMovie).Reverse().Concat(mods.Where(mod => mod.IsMovie).Reverse());
            foreach (ModRef mod in lowToHigh)
            {
                PackFile pack;
                if (!packs.TryGetValue(mod.Id, out pack))
                {
                    continue;
                }

                foreach (PackEntry entry in pack.Entries)
                {
                    effective[entry.Path] = new Source { Owner = mod.Id, Pack = pack, Entry = entry };
                }
            }

            // Every DB file the game will see, grouped by table.
            var fragments = effective.Values
                .Where(source => DbTable.TableNameFromPath(source.Entry.Path) != null)
                .GroupBy(source => DbTable.TableNameFromPath(source.Entry.Path), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

            var allFiles = new HashSet<string>(effective.Keys.Select(path => path.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);

            // ---- 3. Table versions the game itself uses (header only, cheap). The same table often shows up in
            // several game packs in different versions (data.pack, patches, DLC) and the game loads them all fine,
            // so every one of those versions counts as "readable by the game". Reads every game pack, not only the
            // file that wins, because an old copy in data.pack still proves the game reads that version.
            var vanillaVersions = new ConcurrentDictionary<string, SortedSet<int>>(StringComparer.Ordinal);
            foreach (string path in vanillaPaths)
            {
                PackFile pack;
                try
                {
                    pack = PackFile.Read(path);
                }
                catch (Exception)
                {
                    continue;
                }

                if (pack.HasEncryptedData)
                {
                    continue;
                }

                foreach (PackEntry entry in pack.Entries)
                {
                    string table = DbTable.TableNameFromPath(entry.Path);
                    int version;
                    int rows;
                    if (table != null && TryHeader(new Source { Pack = pack, Entry = entry }, out version, out rows))
                    {
                        vanillaVersions.GetOrAdd(table, key => new SortedSet<int>()).Add(version);
                    }
                }
            }

            var vanillaFragments = vanilla.Values
                .Where(source => DbTable.TableNameFromPath(source.Entry.Path) != null)
                .GroupBy(source => DbTable.TableNameFromPath(source.Entry.Path), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

            var inactiveFragments = new Dictionary<string, List<Source>>(StringComparer.Ordinal);
            foreach (ModRef mod in inactiveMods ?? new List<ModRef>())
            {
                try
                {
                    PackFile pack = PackFile.Read(mod.PackPath);
                    foreach (PackEntry entry in pack.Entries)
                    {
                        string table = DbTable.TableNameFromPath(entry.Path);
                        if (table != null)
                        {
                            List<Source> list;
                            if (!inactiveFragments.TryGetValue(table, out list))
                            {
                                inactiveFragments[table] = list = new List<Source>();
                            }

                            list.Add(new Source { Owner = mod.Id, Pack = pack, Entry = entry });
                        }
                    }
                }
                catch (Exception)
                {
                    // An inactive mod we can't read just can't be suggested.
                }
            }

            var references = new ReferenceIndex(schema, fragments, vanillaFragments, inactiveFragments, effective);

            // ---- 4. Per mod checks.
            var issues = new ConcurrentBag<ModIssue>();
            int done = 0;
            foreach (ModRef mod in mods)
            {
                PackFile pack;
                if (!packs.TryGetValue(mod.Id, out pack))
                {
                    continue;
                }

                cancellation.ThrowIfCancellationRequested();
                Report(progress, Lang.T("Checking {0} ({1} of {2})…", mod.Id, ++done, mods.Count));

                CheckDependencies(mod, pack, mods, vanillaNames, issues);

                List<PackEntry> tables = pack.Entries.Where(entry => DbTable.TableNameFromPath(entry.Path) != null).ToList();
                Parallel.ForEach(tables, new ParallelOptions { CancellationToken = cancellation }, entry =>
                {
                    CheckTable(mod, pack, entry, schema, vanilla, vanillaVersions, effective, references, allFiles, issues);
                });
            }

            result.Issues.AddRange(issues
                .OrderBy(issue => mods.Select(mod => mod.Id).ToList().FindIndex(id => string.Equals(id, issue.ModId, StringComparison.OrdinalIgnoreCase)))
                .ThenByDescending(issue => issue.Severity)
                .ThenBy(issue => issue.FilePath, StringComparer.OrdinalIgnoreCase));
            return result;
        }

        private static void CheckDependencies(ModRef mod, PackFile pack, IList<ModRef> mods, HashSet<string> vanillaNames, ConcurrentBag<ModIssue> issues)
        {
            List<string> missing = pack.Dependencies
                .Where(dependency => !string.IsNullOrWhiteSpace(dependency))
                .Where(dependency => !vanillaNames.Contains(dependency) && !mods.Any(other => string.Equals(other.Id, dependency, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (missing.Count > 0)
            {
                issues.Add(new ModIssue
                {
                    ModId = mod.Id,
                    Severity = Severity.Warning,
                    Kind = Lang.T("Missing dependency"),
                    Title = Lang.T("Needs {0}, which isn't active", string.Join(", ", missing)),
                    Detail = Lang.T("The author marked these packs as required. Without them, whatever this mod builds on top of them is missing."),
                    Examples = missing,
                });
            }
        }

        private static void CheckTable(ModRef mod, PackFile pack, PackEntry entry, Schema schema, Dictionary<string, Source> vanilla,
            ConcurrentDictionary<string, SortedSet<int>> vanillaVersions, Dictionary<string, Source> effective, ReferenceIndex references,
            HashSet<string> allFiles, ConcurrentBag<ModIssue> issues)
        {
            string table = DbTable.TableNameFromPath(entry.Path);
            IReadOnlyList<TableDefinition> definitions = schema.Definitions(table);
            byte[] data;
            try
            {
                data = pack.ReadEntryData(entry);
            }
            catch (Exception error)
            {
                issues.Add(Issue(mod, Severity.Error, Lang.T("Broken pack"), entry.Path, Lang.T("Can't read {0}: {1}", entry.Path, error.Message),
                        Lang.T("The pack is damaged. Download it again.")));
                return;
            }

            int version;
            int rowCount;
            if (!DbTable.TryReadHeader(data, out version, out rowCount))
            {
                issues.Add(Issue(mod, Severity.Error, Lang.T("Unreadable table"), entry.Path, Lang.T("{0}: not a valid DB file", table),
                        Lang.T("The file is broken. The game will most likely crash while loading it.")));
                return;
            }

            if (definitions.Count == 0)
            {
                if (rowCount > 0)
                {
                    issues.Add(Issue(mod, Severity.Info, Lang.T("Unknown table"), entry.Path, Lang.T("{0} isn't a table of this game that we know", table),
                            Lang.T("Could be from another Total War game, or something very new. The game ignores tables it doesn't know, at best.")));
                }

                return;
            }

            // Outdated table: the classic crash after a game patch.
            SortedSet<int> gameVersions;
            bool outdated = false;
            if (vanillaVersions.TryGetValue(table, out gameVersions) && !gameVersions.Contains(version))
            {
                outdated = true;
                int gameVersion = gameVersions.Max;
                int modColumns = ColumnCount(definitions, version);
                int gameColumns = ColumnCount(definitions, gameVersion);
                string columns = modColumns > 0 && gameColumns > 0 ? " " + Lang.T("({0} columns, the game expects {1})", modColumns, gameColumns) : string.Empty;
                issues.Add(Issue(mod, Severity.Error, Lang.T("Outdated table"), entry.Path,
                        Lang.T("{0} is version {1}, the game uses version {2}", table, version, gameVersion) + columns,
                        (version < gameVersion ? Lang.T("The mod was made for an older version of the game.") : Lang.T("The mod was made for a newer version of the game."))
                        + " " + Lang.T("The game can't read a table with a different layout and usually crashes when it loads it (often right as the campaign starts). The mod needs an update; opening and saving the table in RPFM can upgrade it.")));
            }

            DbTable decoded;
            try
            {
                decoded = DbTable.Decode(data, table, schema);
            }
            catch (Exception error)
            {
                if (!outdated)
                {
                    // The version is one the game uses (or the table is new), so the game can probably read it and
                    // it's our schema that falls short. Don't scare anyone with it.
                    issues.Add(Issue(mod, Severity.Info, Lang.T("Not checked"), entry.Path, Lang.T("{0} couldn't be decoded with our schema: {1}", table, error.Message),
                            Lang.T("References and pictures in this table weren't checked. Not necessarily a problem with the mod: the schema we ship can be behind for some tables.")));
                }

                return;
            }

            // Same path as a game file: the game's whole file is replaced.
            Source original;
            if (vanilla.TryGetValue(entry.Path, out original))
            {
                int vanillaVersionHere;
                int vanillaRows;
                if (TryHeader(original, out vanillaVersionHere, out vanillaRows) && decoded.Rows.Count < vanillaRows)
                {
                    issues.Add(Issue(mod, Severity.Info, Lang.T("Replaces a game table"), entry.Path,
                            Lang.T("Replaces the game's own {0} and drops {1} of its {2} rows", entry.Path, vanillaRows - decoded.Rows.Count, vanillaRows),
                            Lang.T("The file has the same name as the game's, so the game's version is gone entirely. Overhauls do this on purpose (to remove units, for example). It only matters if another mod expects the rows that were dropped.")));
                }
            }

            // Only check references and files for rows the game will actually use: if another pack overwrites this
            // exact file, its rows don't matter.
            Source winner;
            if (effective.TryGetValue(entry.Path, out winner) && !string.Equals(winner.Owner, mod.Id, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            CheckReferences(mod, entry, decoded, references, issues);
            CheckFiles(mod, entry, decoded, allFiles, issues);
        }

        private static void CheckReferences(ModRef mod, PackEntry entry, DbTable decoded, ReferenceIndex references, ConcurrentBag<ModIssue> issues)
        {
            List<FieldDefinition> fields = decoded.Definition.Fields;
            int[] keyColumns = decoded.Definition.KeyColumns();
            for (int column = 0; column < fields.Count; column++)
            {
                FieldDefinition field = fields[column];
                if (field.RefTable == null || field.Sequence != null)
                {
                    continue;
                }

                string targetTable = field.RefTable + "_tables";
                HashSet<string> targets = references.Values(targetTable, field.RefColumn);
                if (targets == null)
                {
                    // Nothing loads that table, or we can't read it: no way to tell, so don't guess.
                    continue;
                }

                // The base game is the judge: if the game's own rows break this same reference and the game runs,
                // it doesn't care about it. Only references the game always keeps are worth reporting.
                bool? enforced = references.IsEnforced(decoded.TableName, field.Name, targetTable, field.RefColumn);
                if (enforced == false)
                {
                    continue;
                }

                var missing = new List<string>();
                var values = new List<string>();
                int count = 0;
                foreach (object[] row in decoded.Rows)
                {
                    string value = DbTable.ValueToString(row[column]);
                    if (value.Length == 0 || targets.Contains(value))
                    {
                        continue;
                    }

                    count++;
                    values.Add(value);
                    if (missing.Count < MaxExamples)
                    {
                        string key = keyColumns.Length > 0 ? string.Join(" | ", keyColumns.Select(index => DbTable.ValueToString(row[index]))) : Lang.T("row {0}", count);
                        missing.Add(key + "  →  " + field.Name + " = \"" + value + "\"" + references.WhereElse(targetTable, field.RefColumn, value));
                    }
                }

                if (count == 0)
                {
                    continue;
                }

                string hint = references.Hint(targetTable, field.RefColumn, values);
                ModIssue issue = Issue(mod, enforced == true ? Severity.Warning : Severity.Info, Lang.T("Missing reference"), entry.Path,
                        Lang.T("{0} row(s) of {1} point to {2} entries that don't exist ({3})", count, decoded.TableName, field.RefTable, field.Name),
                    (enforced == true
                                ? Lang.T("The base game always keeps this link (every \"{0}\" of its own {1} exists in {2}), so the game relies on it: when it looks these up and finds nothing it can crash, often as the campaign loads.", field.Name, decoded.TableName, field.RefTable)
                                : Lang.T("Couldn't compare with the base game for this table, so this is just a hint."))
                        + " " + (hint.Length > 0 ? hint : Lang.T("Probably a mod this one builds on is missing, outdated, or loaded with a different version.")));
                issue.Examples.AddRange(missing);
                issues.Add(issue);
            }
        }

        /// <summary>
        /// Everything the reference check needs, built lazily and cached: the values each referenced column has in
        /// the game as it will be loaded, in the base game alone, and in the mods that are installed but off.
        /// </summary>
        private sealed class ReferenceIndex
        {
            private readonly Schema schema;
            private readonly Dictionary<string, List<Source>> effective;
            private readonly Dictionary<string, List<Source>> vanilla;
            private readonly Dictionary<string, List<Source>> inactive;
            private readonly Dictionary<string, Source> effectiveFiles;
            private readonly ConcurrentDictionary<string, Lazy<HashSet<string>>> effectiveValues = new ConcurrentDictionary<string, Lazy<HashSet<string>>>(StringComparer.Ordinal);
            private readonly ConcurrentDictionary<string, Lazy<HashSet<string>>> vanillaValues = new ConcurrentDictionary<string, Lazy<HashSet<string>>>(StringComparer.Ordinal);
            private readonly ConcurrentDictionary<string, Lazy<Dictionary<string, string>>> inactiveValues = new ConcurrentDictionary<string, Lazy<Dictionary<string, string>>>(StringComparer.Ordinal);
            private readonly ConcurrentDictionary<string, Lazy<bool?>> enforced = new ConcurrentDictionary<string, Lazy<bool?>>(StringComparer.Ordinal);

            public ReferenceIndex(Schema schema, Dictionary<string, List<Source>> effective, Dictionary<string, List<Source>> vanilla,
                Dictionary<string, List<Source>> inactive, Dictionary<string, Source> effectiveFiles)
            {
                this.schema = schema;
                this.effective = effective;
                this.vanilla = vanilla;
                this.inactive = inactive;
                this.effectiveFiles = effectiveFiles;
            }

            /// <summary>Values of a column in everything the game will load (null: can't tell).</summary>
            public HashSet<string> Values(string table, string column)
            {
                return effectiveValues.GetOrAdd(table + "|" + column, key => new Lazy<HashSet<string>>(() => CollectValues(table, column, effective, schema))).Value;
            }

            private HashSet<string> VanillaValues(string table, string column)
            {
                return vanillaValues.GetOrAdd(table + "|" + column, key => new Lazy<HashSet<string>>(() => CollectValues(table, column, vanilla, schema))).Value;
            }

            /// <summary>
            /// True if the base game keeps this link intact in all of its own rows, false if the game itself has rows
            /// pointing nowhere (so the game doesn't need it), null if the base game has no rows to judge from.
            /// </summary>
            public bool? IsEnforced(string table, string column, string targetTable, string targetColumn)
            {
                return enforced.GetOrAdd(table + "|" + column + "|" + targetTable + "|" + targetColumn, key => new Lazy<bool?>(() =>
                {
                    List<Source> sources;
                    HashSet<string> targets = VanillaValues(targetTable, targetColumn);
                    if (targets == null || !vanilla.TryGetValue(table, out sources) || sources.Count == 0)
                    {
                        return null;
                    }

                    bool anyValue = false;
                    foreach (Source source in sources)
                    {
                        try
                        {
                            DbTable decoded = DbTable.Decode(source.Pack.ReadEntryData(source.Entry), table, schema);
                            int index = decoded.Definition.Fields.FindIndex(field => string.Equals(field.Name, column, StringComparison.Ordinal));
                            if (index < 0)
                            {
                                return null;
                            }

                            foreach (object[] row in decoded.Rows)
                            {
                                string value = DbTable.ValueToString(row[index]);
                                if (value.Length == 0)
                                {
                                    continue;
                                }

                                anyValue = true;
                                if (!targets.Contains(value))
                                {
                                    return false;
                                }
                            }
                        }
                        catch (Exception)
                        {
                            return null;
                        }
                    }

                    return anyValue ? true : (bool?)null;
                })).Value;
            }

            /// <summary>" (in X, not active)" when an installed mod that's off has the value.</summary>
            public string WhereElse(string table, string column, string value)
            {
                string owner;
                Dictionary<string, string> values = InactiveValues(table, column);
                return values != null && values.TryGetValue(value, out owner) ? "   " + Lang.T("(it's in {0}, not active)", owner) : string.Empty;
            }

            /// <summary>A sentence about where the missing values went, if we can tell.</summary>
            public string Hint(string table, string column, List<string> missing)
            {
                Dictionary<string, string> inactiveOwners = InactiveValues(table, column);
                List<string> owners = inactiveOwners == null ? new List<string>() : missing
                    .Select(value => { string owner; return inactiveOwners.TryGetValue(value, out owner) ? owner : null; })
                    .Where(owner => owner != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (owners.Count > 0)
                {
                    return Lang.T("What's missing is in {0}, not active: activate it.", string.Join(", ", owners));
                }

                // In the base game but gone: some mod replaced the game's file of that table with a shorter one.
                HashSet<string> vanillaTargets = VanillaValues(table, column);
                if (vanillaTargets != null && missing.Any(vanillaTargets.Contains))
                {
                    List<string> replacers;
                    List<Source> sources;
                    replacers = vanilla.TryGetValue(table, out sources)
                        ? sources.Select(source => { Source winner; return effectiveFiles.TryGetValue(source.Entry.Path, out winner) && !winner.IsVanilla ? winner.Owner : null; })
                            .Where(owner => owner != null).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                        : new List<string>();
                    return replacers.Count > 0 ? Lang.T("The base game has it, but {0} replaced the game's {1} file and dropped it.", string.Join(", ", replacers), table) : Lang.T("The base game has it, but another mod removed it.");
                }

                return string.Empty;
            }

            private Dictionary<string, string> InactiveValues(string table, string column)
            {
                return inactiveValues.GetOrAdd(table + "|" + column, key => new Lazy<Dictionary<string, string>>(() =>
                {
                    List<Source> sources;
                    if (!inactive.TryGetValue(table, out sources))
                    {
                        return null;
                    }

                    var owners = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (Source source in sources)
                    {
                        try
                        {
                            DbTable decoded = DbTable.Decode(source.Pack.ReadEntryData(source.Entry), table, schema);
                            int index = decoded.Definition.Fields.FindIndex(field => string.Equals(field.Name, column, StringComparison.Ordinal));
                            if (index < 0)
                            {
                                continue;
                            }

                            foreach (object[] row in decoded.Rows)
                            {
                                string value = DbTable.ValueToString(row[index]);
                                if (!owners.ContainsKey(value))
                                {
                                    owners[value] = source.Owner;
                                }
                            }
                        }
                        catch (Exception)
                        {
                            // Skip what we can't read.
                        }
                    }

                    return owners;
                })).Value;
            }
        }

        private static void CheckFiles(ModRef mod, PackEntry entry, DbTable decoded, HashSet<string> allFiles, ConcurrentBag<ModIssue> issues)
        {
            List<FieldDefinition> fields = decoded.Definition.Fields;
            var missing = new List<string>();
            int count = 0;
            for (int column = 0; column < fields.Count; column++)
            {
                if (fields[column].Type != FieldType.StringU8 && fields[column].Type != FieldType.StringU16
                    && fields[column].Type != FieldType.OptionalStringU8 && fields[column].Type != FieldType.OptionalStringU16)
                {
                    continue;
                }

                foreach (object[] row in decoded.Rows)
                {
                    string value = DbTable.ValueToString(row[column]).Replace('\\', '/').Trim();
                    if (value.IndexOf('/') < 0 || !PictureExtensions.Any(extension => value.EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    if (allFiles.Contains(value) || allFiles.Contains("ui/" + value))
                    {
                        continue;
                    }

                    count++;
                    if (missing.Count < MaxExamples)
                    {
                        missing.Add(fields[column].Name + " = \"" + value + "\"");
                    }
                }
            }

            if (count > 0)
            {
                ModIssue issue = Issue(mod, Severity.Info, Lang.T("Missing picture"), entry.Path,
                        Lang.T("{0} value(s) in {1} point to pictures that aren't in any active pack", count, decoded.TableName),
                        Lang.T("Usually just a blank or default icon in game, rarely a crash. Could also be a picture in a mod that isn't active."));
                issue.Examples.AddRange(missing);
                issues.Add(issue);
            }
        }

        /// <summary>
        /// Every value of one column across all the fragments the game will load. Null when the table isn't loaded at
        /// all or a fragment can't be decoded: then we can't tell what's missing and skip the check.
        /// </summary>
        private static HashSet<string> CollectValues(string table, string column, Dictionary<string, List<Source>> fragments, Schema schema)
        {
            List<Source> sources;
            if (!fragments.TryGetValue(table, out sources) || sources.Count == 0)
            {
                return null;
            }

            var values = new HashSet<string>(StringComparer.Ordinal);
            foreach (Source source in sources)
            {
                try
                {
                    DbTable decoded = DbTable.Decode(source.Pack.ReadEntryData(source.Entry), table, schema);
                    int index = decoded.Definition.Fields.FindIndex(field => string.Equals(field.Name, column, StringComparison.Ordinal));
                    if (index < 0)
                    {
                        return null;
                    }

                    foreach (object[] row in decoded.Rows)
                    {
                        values.Add(DbTable.ValueToString(row[index]));
                    }
                }
                catch (Exception)
                {
                    return null;
                }
            }

            return values;
        }

        private static bool TryHeader(Source source, out int version, out int rows)
        {
            version = 0;
            rows = 0;
            try
            {
                return DbTable.TryReadHeader(source.Pack.ReadEntryData(source.Entry), out version, out rows);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int ColumnCount(IReadOnlyList<TableDefinition> definitions, int version)
        {
            TableDefinition definition = definitions.FirstOrDefault(item => item.Version == version);
            return definition != null ? definition.Fields.Count : 0;
        }

        private static ModIssue Issue(ModRef mod, Severity severity, string kind, string path, string title, string detail)
        {
            return new ModIssue { ModId = mod.Id, Severity = severity, Kind = kind, FilePath = path, Title = title, Detail = detail };
        }

        private static void Report(IProgress<string> progress, string text)
        {
            if (progress != null)
            {
                progress.Report(text);
            }
        }
    }
}
