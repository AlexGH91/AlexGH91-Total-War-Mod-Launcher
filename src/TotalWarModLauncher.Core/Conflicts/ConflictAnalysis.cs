using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Packs;

namespace TotalWarModLauncher.Core.Conflicts
{
    /// <summary>One mod going into the analysis.</summary>
    public sealed class ModRef
    {
        public string Id { get; private set; }
        public string PackPath { get; private set; }
        public bool IsMovie { get; private set; }

        public ModRef(string id, string packPath, bool isMovie)
        {
            Id = id;
            PackPath = packPath;
            IsMovie = isMovie;
        }
    }

    /// <summary>Same key showing up in table fragments from two different packs.</summary>
    public sealed class KeyCollision
    {
        public string Key { get; internal set; }

        /// <summary>Which file of mod A has it.</summary>
        public string FileA { get; internal set; }

        /// <summary>Which file of mod B has it.</summary>
        public string FileB { get; internal set; }
    }

    /// <summary>What two packs share in one DB table.</summary>
    public sealed class TableOverlap
    {
        public SortedSet<string> FilesA { get; private set; }
        public SortedSet<string> FilesB { get; private set; }
        public List<KeyCollision> Collisions { get; private set; }

        /// <summary>Same key and same values on both sides: whoever wins, the game sees the same row. Not a conflict.</summary>
        public List<KeyCollision> Identical { get; private set; }

        public TableOverlap()
        {
            Identical = new List<KeyCollision>();
            FilesA = new SortedSet<string>(StringComparer.Ordinal);
            FilesB = new SortedSet<string>(StringComparer.Ordinal);
            Collisions = new List<KeyCollision>();
        }
    }

    /// <summary>Everything two packs have in common. "A" is always the one whose id sorts first, so each pair is stored once.</summary>
    public sealed class PairData
    {
        public List<string> Files { get; private set; }
        public SortedDictionary<string, TableOverlap> Tables { get; private set; }
        public List<KeyCollision> Locs { get; private set; }

        /// <summary>Loc keys both mods have with the very same text.</summary>
        public List<KeyCollision> IdenticalLocs { get; private set; }

        public PairData()
        {
            IdenticalLocs = new List<KeyCollision>();
            Files = new List<string>();
            Tables = new SortedDictionary<string, TableOverlap>(StringComparer.Ordinal);
            Locs = new List<KeyCollision>();
        }
    }

    /// <summary>One mod vs another, seen from the first one's side (what it wins, what it loses).</summary>
    public sealed class ConflictSummary
    {
        public string OtherId { get; internal set; }
        public int Files { get; internal set; }
        public int DbRows { get; internal set; }
        public int LocKeys { get; internal set; }
        public int TablesWithCollisions { get; internal set; }
        public int SharedTables { get; internal set; }
        public int Wins { get; internal set; }
        public int Losses { get; internal set; }

        /// <summary>Rows and loc keys both mods have with the same values. Harmless, so not counted as wins or losses.</summary>
        public int Identical { get; internal set; }

        /// <summary>Tables both mods touch but with different rows. Not a problem, they merge fine; just good to know.</summary>
        public int CleanSharedTables { get { return SharedTables - TablesWithCollisions; } }

        /// <summary>True when something actually gets lost: a file overwritten, or a row / loc key replaced.</summary>
        public bool IsConflict { get { return Files + DbRows + LocKeys > DecidedByPatch; } }

        /// <summary>
        /// Files, rows and loc keys this mod "loses" to one of your compatibility patches. That was your own choice when
        /// you made the patch, so they aren't counted as losses.
        /// </summary>
        public int DecidedByPatch { get; internal set; }

        public int Total { get { return Files + DbRows + LocKeys; } }
    }

    public enum Winner
    {
        This,
        Other,
    }

    /// <summary>
    /// Works out which mods step on each other. Three kinds of conflict:
    ///
    /// - Same file path in two packs: the higher priority pack wins (movie packs first, then the load order).
    /// - Same DB row key in two fragments of a table: here the load order doesn't matter, the fragment whose
    ///   path sorts first wins. This is the one that surprises people.
    /// - Same loc key: same rule as DB rows.
    ///
    /// Nothing in here depends on the load order, winners are worked out when asked. That way dragging mods around
    /// is instant. Decoded keys are cached per pack (path + size + date) so rescans are cheap too.
    /// </summary>
    public sealed class ConflictAnalysis
    {
        private static readonly ConcurrentDictionary<string, CachedIndex> cache = new ConcurrentDictionary<string, CachedIndex>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, ModRef> mods = new Dictionary<string, ModRef>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, PairData> pairs = new SortedDictionary<string, PairData>(StringComparer.Ordinal);
        private readonly List<string> errors = new List<string>();

        /// <summary>Stuff we couldn't read or decode. Skipped, but listed so nobody thinks it was checked.</summary>
        public IReadOnlyList<string> Errors { get { return errors; } }

        public IEnumerable<ModRef> Mods { get { return mods.Values; } }

        /// <summary>Pack name of the newest compatibility patch (it can be renamed, so it's not always the default one).</summary>
        public string PatchId { get; private set; }

        /// <summary>Every compatibility patch the launcher made; each fix gets its own pack.</summary>
        public ISet<string> PatchIds { get; private set; }

        public bool IsPatch(string id)
        {
            return id != null && PatchIds.Contains(id);
        }

        public ModRef Mod(string id)
        {
            ModRef mod;
            return mods.TryGetValue(id, out mod) ? mod : null;
        }

        /// <summary>Run the analysis. Packs come from disk, or from the cache when they haven't changed.</summary>
        public static ConflictAnalysis Analyse(IList<ModRef> mods, Schema schema, CancellationToken cancellation, string patchId = PatchBuilder.PatchPackName, IEnumerable<string> otherPatchIds = null)
        {
            var patchIds = new HashSet<string>(otherPatchIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(patchId))
            {
                patchIds.Add(patchId);
            }

            var analysis = new ConflictAnalysis { PatchId = patchId, PatchIds = patchIds };

            // First pass: index every pack.
            var indexes = new PackIndex[mods.Count];
            Parallel.For(0, mods.Count, new ParallelOptions { CancellationToken = cancellation }, i =>
            {
                indexes[i] = GetIndex(mods[i].PackPath, schema);
            });

            var valid = new List<KeyValuePair<ModRef, PackIndex>>();
            for (int i = 0; i < mods.Count; i++)
            {
                if (indexes[i].Error != null)
                {
                    analysis.errors.Add(mods[i].Id + ": " + indexes[i].Error);
                    continue;
                }

                analysis.mods[mods[i].Id] = mods[i];
                valid.Add(new KeyValuePair<ModRef, PackIndex>(mods[i], indexes[i]));
            }

            if (valid.Count < 2)
            {
                return analysis;
            }

            // Bucket files by path, and DB/loc fragments by table.
            var paths = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var tables = new SortedDictionary<string, List<Fragment>>(StringComparer.Ordinal);
            var locs = new List<Fragment>();

            for (int modIndex = 0; modIndex < valid.Count; modIndex++)
            {
                foreach (IndexedFile file in valid[modIndex].Value.Files)
                {
                    List<int> owners;
                    if (!paths.TryGetValue(file.PathLower, out owners))
                    {
                        owners = new List<int>();
                        paths[file.PathLower] = owners;
                    }

                    owners.Add(modIndex);

                    if (file.Table != null)
                    {
                        List<Fragment> fragments;
                        if (!tables.TryGetValue(file.Table, out fragments))
                        {
                            fragments = new List<Fragment>();
                            tables[file.Table] = fragments;
                        }

                        fragments.Add(new Fragment(modIndex, file));
                    }
                    else if (file.IsLoc)
                    {
                        locs.Add(new Fragment(modIndex, file));
                    }
                }
            }

            string[] ids = valid.Select(pair => pair.Key.Id).ToArray();

            // Our own compatibility patch (if it's on). Whatever is in there is the final word, so for those files/keys we
            // only compare the others against the patch, and the copies it made of the source mods don't count.
            // Every fix gets its own patch pack, so there can be several of them.
            var patchIndexes = new HashSet<int>(Enumerable.Range(0, ids.Length).Where(index => patchIds.Contains(ids[index])));

            // Whole files first.
            foreach (KeyValuePair<string, List<int>> path in paths.Where(item => item.Value.Count > 1).OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                List<int> owners = path.Value;
                string original = valid[owners[0]].Value.Files.First(file => file.PathLower == path.Key).Path;

                List<int> patchOwners = owners.Where(patchIndexes.Contains).Distinct().ToList();
                if (patchOwners.Count > 0)
                {
                    // Each patch against everybody else that has the file (other patches too), unless it's the same copy.
                    foreach (int patch in patchOwners)
                    {
                        IndexedFile patchFile = valid[patch].Value.Files.First(file => file.PathLower == path.Key);
                        foreach (int other in owners.Where(owner => owner != patch && (!patchIndexes.Contains(owner) || owner > patch)).Distinct())
                        {
                            IndexedFile otherFile = valid[other].Value.Files.First(file => file.PathLower == path.Key);
                            if (!patchFile.SameContent(otherFile))
                            {
                                analysis.GetPair(ids[patch], ids[other]).Files.Add(original);
                            }
                        }
                    }

                    continue;
                }

                for (int a = 0; a < owners.Count; a++)
                {
                    for (int b = a + 1; b < owners.Count; b++)
                    {
                        if (owners[a] != owners[b])
                        {
                            analysis.GetPair(ids[owners[a]], ids[owners[b]]).Files.Add(original);
                        }
                    }
                }
            }

            // Only tables that at least two mods touch are worth decoding.
            List<KeyValuePair<string, List<Fragment>>> sharedTables = tables
                .Where(table => table.Value.Select(fragment => fragment.ModIndex).Distinct().Count() > 1)
                .ToList();

            // Decode in parallel, it's the slow part. Results stay in the cache.
            Parallel.ForEach(sharedTables.SelectMany(table => table.Value), new ParallelOptions { CancellationToken = cancellation }, fragment => fragment.File.GetKeys());

            foreach (KeyValuePair<string, List<Fragment>> table in sharedTables)
            {
                cancellation.ThrowIfCancellationRequested();

                // Note the overlap for every pair sharing this table.
                var byMod = table.Value.GroupBy(fragment => fragment.ModIndex).ToDictionary(group => group.Key, group => group.Select(fragment => fragment.File.Path).ToList());
                int[] modIndexes = byMod.Keys.OrderBy(index => index).ToArray();
                for (int a = 0; a < modIndexes.Length; a++)
                {
                    for (int b = a + 1; b < modIndexes.Length; b++)
                    {
                        bool swapped;
                        PairData pair = analysis.GetPair(ids[modIndexes[a]], ids[modIndexes[b]], out swapped);
                        TableOverlap overlap = GetOverlap(pair, table.Key);
                        int first = swapped ? modIndexes[b] : modIndexes[a];
                        int second = swapped ? modIndexes[a] : modIndexes[b];
                        overlap.FilesA.UnionWith(byMod[first]);
                        overlap.FilesB.UnionWith(byMod[second]);
                    }
                }

                foreach (RawCollision collision in FindCollisions(table.Value, analysis.errors, patchIndexes))
                {
                    bool swapped;
                    PairData pair = analysis.GetPair(ids[collision.ModA], ids[collision.ModB], out swapped);
                    TableOverlap overlap = GetOverlap(pair, table.Key);
                    (collision.Identical ? overlap.Identical : overlap.Collisions).Add(collision.ToKeyCollision(swapped));
                }
            }

            // And loc files.
            if (locs.Select(fragment => fragment.ModIndex).Distinct().Count() > 1)
            {
                Parallel.ForEach(locs, new ParallelOptions { CancellationToken = cancellation }, fragment => fragment.File.GetKeys());

                foreach (RawCollision collision in FindCollisions(locs, analysis.errors, patchIndexes))
                {
                    bool swapped;
                    PairData pair = analysis.GetPair(ids[collision.ModA], ids[collision.ModB], out swapped);
                    (collision.Identical ? pair.IdenticalLocs : pair.Locs).Add(collision.ToKeyCollision(swapped));
                }
            }

            List<string> distinctErrors = analysis.errors.Distinct().OrderBy(error => error, StringComparer.Ordinal).ToList();
            analysis.errors.Clear();
            analysis.errors.AddRange(distinctErrors);
            return analysis;
        }

        /// <summary>The shared data of two mods. "swapped" tells you "this" ended up as side B.</summary>
        public PairData Pair(string thisId, string otherId, out bool swapped)
        {
            swapped = string.CompareOrdinal(thisId, otherId) > 0;
            PairData pair;
            return pairs.TryGetValue(PairKey(thisId, otherId), out pair) ? pair : null;
        }

        /// <summary>
        /// All conflicts of one mod against the rest, with winners for the given load order (first id = top priority).
        /// </summary>
        public List<ConflictSummary> Summaries(string modId, IList<string> order)
        {
            var summaries = new List<ConflictSummary>();
            foreach (KeyValuePair<string, PairData> item in pairs)
            {
                string[] split = item.Key.Split('\n');
                string other;
                bool swapped;
                if (split[0] == modId)
                {
                    other = split[1];
                    swapped = false;
                }
                else if (split[1] == modId)
                {
                    other = split[0];
                    swapped = true;
                }
                else
                {
                    continue;
                }

                PairData data = item.Value;
                var summary = new ConflictSummary
                {
                    OtherId = other,
                    Files = data.Files.Count,
                    LocKeys = data.Locs.Count,
                    SharedTables = data.Tables.Values.Count(overlap => overlap.Collisions.Count > 0 || overlap.Identical.Count == 0),
                };

                // Losing to a compatibility patch is what the user asked for, not a problem to report.
                bool againstPatch = IsPatch(other) && !IsPatch(modId);

                // Between two packs it's always the same pack winning every file, so one check is enough.
                if (FileWinner(modId, other, order) == Winner.This)
                {
                    summary.Wins += data.Files.Count;
                }
                else if (againstPatch)
                {
                    summary.DecidedByPatch += data.Files.Count;
                }
                else
                {
                    summary.Losses += data.Files.Count;
                }

                summary.Identical = data.IdenticalLocs.Count + data.Tables.Values.Sum(overlap => overlap.Identical.Count);

                foreach (TableOverlap overlap in data.Tables.Values)
                {
                    if (overlap.Collisions.Count > 0)
                    {
                        summary.TablesWithCollisions++;
                        summary.DbRows += overlap.Collisions.Count;
                    }

                    foreach (KeyCollision collision in overlap.Collisions)
                    {
                        if (KeyWinner(modId, other, collision, swapped, order) == Winner.This) summary.Wins++;
                        else if (againstPatch) summary.DecidedByPatch++;
                        else summary.Losses++;
                    }
                }

                foreach (KeyCollision collision in data.Locs)
                {
                    if (KeyWinner(modId, other, collision, swapped, order) == Winner.This) summary.Wins++;
                    else if (againstPatch) summary.DecidedByPatch++;
                    else summary.Losses++;
                }

                summaries.Add(summary);
            }

            // Real conflicts on top, worst ones first.
            return summaries
                .OrderByDescending(summary => summary.IsConflict)
                .ThenByDescending(summary => summary.Losses)
                .ThenByDescending(summary => summary.Total)
                .ThenBy(summary => summary.OtherId, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Who wins when two packs have the same file.</summary>
        public Winner FileWinner(string thisId, string otherId, IList<string> order)
        {
            return ComparePriority(thisId, otherId, order) <= 0 ? Winner.This : Winner.Other;
        }

        /// <summary>
        /// Who wins a key collision: the file whose path sorts first. Same path in both? Then it's really a file
        /// overwrite and pack priority decides. Pass the "swapped" you got from <see cref="Pair"/>.
        /// </summary>
        public Winner KeyWinner(string thisId, string otherId, KeyCollision collision, bool swapped, IList<string> order)
        {
            string fileThis = swapped ? collision.FileB : collision.FileA;
            string fileOther = swapped ? collision.FileA : collision.FileB;

            int comparison = string.CompareOrdinal(fileThis.ToLowerInvariant(), fileOther.ToLowerInvariant());
            if (comparison < 0) return Winner.This;
            if (comparison > 0) return Winner.Other;
            return FileWinner(thisId, otherId, order);
        }

        /// <summary>(our file, their file) for a collision, whichever side we are.</summary>
        public static void CollisionFiles(KeyCollision collision, bool swapped, out string fileThis, out string fileOther)
        {
            fileThis = swapped ? collision.FileB : collision.FileA;
            fileOther = swapped ? collision.FileA : collision.FileB;
        }

        /// <summary>Wipes the cache. You shouldn't need it, changed packs are picked up on their own.</summary>
        public static void ClearCache()
        {
            cache.Clear();
        }

        /// <summary>Negative when "a" beats "b". Movie packs beat mod packs no matter the order.</summary>
        private int ComparePriority(string a, string b, IList<string> order)
        {
            ModRef modA = Mod(a);
            ModRef modB = Mod(b);
            bool movieA = modA != null && modA.IsMovie;
            bool movieB = modB != null && modB.IsMovie;
            if (movieA != movieB)
            {
                return movieA ? -1 : 1;
            }

            int positionA = order.IndexOf(a);
            int positionB = order.IndexOf(b);
            if (positionA < 0) positionA = int.MaxValue;
            if (positionB < 0) positionB = int.MaxValue;
            return positionA.CompareTo(positionB);
        }

        private static string PairKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? a + "\n" + b : b + "\n" + a;
        }

        private PairData GetPair(string a, string b)
        {
            bool swapped;
            return GetPair(a, b, out swapped);
        }

        private PairData GetPair(string a, string b, out bool swapped)
        {
            swapped = string.CompareOrdinal(a, b) > 0;
            string key = PairKey(a, b);
            PairData pair;
            if (!pairs.TryGetValue(key, out pair))
            {
                pair = new PairData();
                pairs[key] = pair;
            }

            return pair;
        }

        private static TableOverlap GetOverlap(PairData pair, string table)
        {
            TableOverlap overlap;
            if (!pair.Tables.TryGetValue(table, out overlap))
            {
                overlap = new TableOverlap();
                pair.Tables[table] = overlap;
            }

            return overlap;
        }

        /// <summary>Looks for keys that appear in fragments from different mods.</summary>
        private static List<RawCollision> FindCollisions(List<Fragment> fragments, List<string> errors, HashSet<int> patchIndexes)
        {
            var keys = new Dictionary<string, List<Fragment>>(StringComparer.Ordinal);
            var hashes = new Dictionary<Fragment, Dictionary<string, ulong>>();
            foreach (Fragment fragment in fragments)
            {
                KeysResult result = fragment.File.GetKeys();
                if (result.Error != null)
                {
                    errors.Add(fragment.File.Path + ": " + result.Error);
                    continue;
                }

                if (result.Keys == null)
                {
                    continue;
                }

                // What each key holds in this file, to tell real changes from plain copies. Some tables have several rows
                // under one key (the schema's key isn't always the whole story), so it's the whole set of rows that
                // counts, in any order.
                var values = new Dictionary<string, ulong>(StringComparer.Ordinal);
                var seen = new HashSet<KeyValuePair<string, ulong>>();
                for (int row = 0; row < result.Keys.Count; row++)
                {
                    if (!seen.Add(new KeyValuePair<string, ulong>(result.Keys[row], result.Hashes[row])))
                    {
                        continue;
                    }

                    ulong sofar;
                    values[result.Keys[row]] = values.TryGetValue(result.Keys[row], out sofar) ? unchecked(sofar + result.Hashes[row] * 31UL) : result.Hashes[row];
                }

                hashes[fragment] = values;

                // A mod repeating a key in its own file is its own business, not a conflict.
                foreach (string key in result.Keys.Distinct(StringComparer.Ordinal))
                {
                    List<Fragment> owners;
                    if (!keys.TryGetValue(key, out owners))
                    {
                        owners = new List<Fragment>();
                        keys[key] = owners;
                    }

                    owners.Add(fragment);
                }
            }

            var collisions = new List<RawCollision>();
            foreach (KeyValuePair<string, List<Fragment>> key in keys)
            {
                // A mod can have the same key in several of its own files. Only the one that sorts first is what that mod
                // really brings to the game, the others are overridden by the mod itself; comparing those with other mods
                // would report losses that aren't there (and a patch would bring the wrong version back).
                List<Fragment> owners = key.Value
                    .GroupBy(owner => owner.ModIndex)
                    .Select(group => group.OrderBy(owner => owner.File.PathLower, StringComparer.Ordinal).First())
                    .ToList();
                if (owners.Count < 2)
                {
                    continue;
                }

                // A patch has this key: the patch file that sorts first is what the game uses, so the mods aren't compared
                // with each other any more, only with that file. Same values as the patch (the mod the row was copied
                // from, typically) means nothing is lost, and that isn't even worth listing.
                Fragment patchFragment = owners.Where(owner => patchIndexes.Contains(owner.ModIndex))
                    .OrderBy(owner => owner.File.PathLower, StringComparer.Ordinal).FirstOrDefault();
                if (patchFragment != null)
                {
                    foreach (Fragment other in owners.Where(owner => owner.ModIndex != patchFragment.ModIndex))
                    {
                        if (hashes[patchFragment][key.Key] != hashes[other][key.Key])
                        {
                            collisions.Add(new RawCollision(patchFragment.ModIndex, patchFragment.File.Path, other.ModIndex, other.File.Path, key.Key, false));
                        }
                    }

                    continue;
                }

                for (int a = 0; a < owners.Count; a++)
                {
                    for (int b = a + 1; b < owners.Count; b++)
                    {
                        // Same mod, or same path (that's a file overwrite, already reported above).
                        if (owners[a].ModIndex == owners[b].ModIndex || owners[a].File.PathLower == owners[b].File.PathLower)
                        {
                            continue;
                        }

                        collisions.Add(new RawCollision(owners[a].ModIndex, owners[a].File.Path, owners[b].ModIndex, owners[b].File.Path, key.Key,
                            hashes[owners[a]][key.Key] == hashes[owners[b]][key.Key]));
                    }
                }
            }

            return collisions
                .OrderBy(collision => collision.Key, StringComparer.Ordinal)
                .ThenBy(collision => collision.FileA, StringComparer.Ordinal)
                .ThenBy(collision => collision.FileB, StringComparer.Ordinal)
                .ToList();
        }

        private static PackIndex GetIndex(string packPath, Schema schema)
        {
            long size = 0;
            long modified = 0;
            try
            {
                var info = new FileInfo(packPath);
                size = info.Length;
                modified = info.LastWriteTimeUtc.Ticks;
            }
            catch (Exception)
            {
                // No need to report it here, reading the pack will fail and that gets reported.
            }

            CachedIndex cached;
            if (cache.TryGetValue(packPath, out cached) && cached.Size == size && cached.Modified == modified && cached.Index.Schema == schema)
            {
                return cached.Index;
            }

            var index = new PackIndex(packPath, schema);
            cache[packPath] = new CachedIndex { Size = size, Modified = modified, Index = index };
            return index;
        }

        // ---- Internal types ----

        private sealed class CachedIndex
        {
            public long Size;
            public long Modified;
            public PackIndex Index;
        }

        private sealed class Fragment
        {
            public readonly int ModIndex;
            public readonly IndexedFile File;

            public Fragment(int modIndex, IndexedFile file)
            {
                ModIndex = modIndex;
                File = file;
            }
        }

        private sealed class RawCollision
        {
            public readonly int ModA;
            public readonly string FileA;
            public readonly int ModB;
            public readonly string FileB;
            public readonly string Key;
            public readonly bool Identical;

            public RawCollision(int modA, string fileA, int modB, string fileB, string key, bool identical)
            {
                Identical = identical;
                ModA = modA;
                FileA = fileA;
                ModB = modB;
                FileB = fileB;
                Key = key;
            }

            /// <summary>Flip it so FileA is from the mod that sorts first.</summary>
            public KeyCollision ToKeyCollision(bool swapped)
            {
                return swapped
                    ? new KeyCollision { Key = Key, FileA = FileB, FileB = FileA }
                    : new KeyCollision { Key = Key, FileA = FileA, FileB = FileB };
            }
        }

        private sealed class KeysResult
        {
            public List<string> Keys;

            /// <summary>One per key: a fingerprint of everything in that row, to spot rows that are the same in two mods.</summary>
            public List<ulong> Hashes;
            public string Error;
        }

        /// <summary>FNV-1a over the row's values. Only ever compared with rows that have the same key.</summary>
        private static ulong Fingerprint(IEnumerable<string> values)
        {
            ulong hash = 14695981039346656037UL;
            unchecked
            {
                foreach (string value in values)
                {
                    foreach (char character in value ?? string.Empty)
                    {
                        hash = (hash ^ character) * 1099511628211UL;
                    }

                    // Value separator, so ("ab", "c") and ("a", "bc") don't look alike.
                    hash = (hash ^ 0xFFFF) * 1099511628211UL;
                }
            }

            return hash;
        }

        /// <summary>File index of one pack. Keys get decoded lazily and then kept.</summary>
        private sealed class PackIndex
        {
            public readonly Schema Schema;
            public readonly List<IndexedFile> Files = new List<IndexedFile>();
            public readonly string Error;

            public PackIndex(string packPath, Schema schema)
            {
                Schema = schema;
                try
                {
                    PackFile pack = PackFile.Read(packPath);
                    foreach (PackEntry entry in pack.Entries)
                    {
                        Files.Add(new IndexedFile(pack, entry, schema));
                    }
                }
                catch (Exception error)
                {
                    Error = error.Message;
                }
            }
        }

        private sealed class IndexedFile
        {
            public readonly string Path;
            public readonly string PathLower;
            public readonly string Table;
            public readonly bool IsLoc;

            private readonly Lazy<KeysResult> keys;
            private readonly PackFile pack;
            private readonly PackEntry entry;

            public IndexedFile(PackFile pack, PackEntry entry, Schema schema)
            {
                this.pack = pack;
                this.entry = entry;
                Path = entry.Path;
                PathLower = entry.Path.ToLowerInvariant();
                Table = DbTable.TableNameFromPath(PathLower);
                IsLoc = Table == null && LocFile.IsLocPath(PathLower);

                string table = Table;
                bool isLoc = IsLoc;
                keys = new Lazy<KeysResult>(() => DecodeKeys(pack, entry, table, isLoc, schema), LazyThreadSafetyMode.ExecutionAndPublication);
            }

            public KeysResult GetKeys()
            {
                return keys.Value;
            }

            /// <summary>Byte-for-byte equal? Only used for the patch, whose files are straight copies.</summary>
            public bool SameContent(IndexedFile other)
            {
                if (entry.Size != other.entry.Size)
                {
                    return false;
                }

                try
                {
                    return pack.ReadEntryData(entry).SequenceEqual(other.pack.ReadEntryData(other.entry));
                }
                catch (Exception)
                {
                    return false;
                }
            }

            private static KeysResult DecodeKeys(PackFile pack, PackEntry entry, string table, bool isLoc, Schema schema)
            {
                try
                {
                    byte[] data = pack.ReadEntryData(entry);
                    if (table != null)
                    {
                        DbTable decoded = DbTable.Decode(data, table, schema);
                        List<string> rowKeys = decoded.Keys();
                        return new KeysResult
                        {
                            Keys = rowKeys,
                            Hashes = rowKeys == null ? null : decoded.Rows.Select(row => Fingerprint(row.Select(DbTable.ValueToString))).ToList(),
                        };
                    }

                    if (isLoc)
                    {
                        List<LocEntry> entries = LocFile.Decode(data).Entries;
                        return new KeysResult
                        {
                            Keys = entries.Select(item => item.Key).ToList(),
                            Hashes = entries.Select(item => Fingerprint(new[] { item.Text, item.Tooltip ? "1" : "0" })).ToList(),
                        };
                    }

                    return new KeysResult();
                }
                catch (Exception error)
                {
                    return new KeysResult { Error = error.Message };
                }
            }
        }
    }
}
