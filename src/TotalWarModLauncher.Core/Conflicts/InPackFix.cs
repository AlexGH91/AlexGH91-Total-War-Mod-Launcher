using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Packs;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher.Core.Conflicts
{
    /// <summary>One table or loc file of the mod that gets a new name so its rows win.</summary>
    public sealed class InPackRename
    {
        public string OldPath { get; internal set; }
        public string NewPath { get; internal set; }

        /// <summary>How many rows / loc keys this file loses today and wins after the rename.</summary>
        public int Fixed { get; internal set; }
    }

    /// <summary>What "make this mod win" would do to a pack, worked out before touching anything.</summary>
    public sealed class InPackFixPlan
    {
        public List<InPackRename> Renames { get; private set; }

        /// <summary>Files we leave alone, with the reason (shown to the user).</summary>
        public List<string> Skipped { get; private set; }

        /// <summary>Whole files this mod loses. Those depend on the load order, no rename inside the pack can fix them.</summary>
        public int LostFiles { get; internal set; }

        public int Fixed { get { return Renames.Sum(rename => rename.Fixed); } }

        public InPackFixPlan()
        {
            Renames = new List<InPackRename>();
            Skipped = new List<string>();
        }
    }

    /// <summary>
    /// Fixes lost DB rows and loc keys inside the losing mod itself. The game gives a row to the table file whose
    /// name sorts first, whatever the load order, so renaming the mod's file to something that sorts before the
    /// others ("!" in front) is all it takes: no patch pack, and it keeps working against mods installed later
    /// unless they use even more "!".
    /// </summary>
    public static class InPackFix
    {
        public static InPackFixPlan Plan(ConflictAnalysis analysis, string modId, IList<string> order)
        {
            var plan = new InPackFixPlan();
            ModRef mod = analysis.Mod(modId);
            if (mod == null)
            {
                return plan;
            }

            // Our file -> the files it loses rows to, and how many.
            var opponents = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var lost = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var tables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var sharedPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (ConflictSummary summary in analysis.Summaries(modId, order))
            {
                bool swapped;
                PairData data = analysis.Pair(modId, summary.OtherId, out swapped);
                if (data == null)
                {
                    continue;
                }

                foreach (string path in data.Files)
                {
                    sharedPaths[path] = summary.OtherId;
                }

                if (data.Files.Count > 0 && analysis.FileWinner(modId, summary.OtherId, order) == Winner.Other)
                {
                    plan.LostFiles += data.Files.Count;
                }

                // What a compatibility patch decides was decided by the user; don't fight it.
                if (analysis.IsPatch(summary.OtherId))
                {
                    continue;
                }

                IEnumerable<KeyValuePair<string, KeyCollision>> collisions = data.Tables
                    .SelectMany(table => table.Value.Collisions.Select(collision => new KeyValuePair<string, KeyCollision>(table.Key, collision)))
                    .Concat(data.Locs.Select(collision => new KeyValuePair<string, KeyCollision>(null, collision)));

                foreach (KeyValuePair<string, KeyCollision> item in collisions)
                {
                    if (analysis.KeyWinner(modId, summary.OtherId, item.Value, swapped, order) == Winner.This)
                    {
                        continue;
                    }

                    string fileThis;
                    string fileOther;
                    ConflictAnalysis.CollisionFiles(item.Value, swapped, out fileThis, out fileOther);

                    HashSet<string> against;
                    if (!opponents.TryGetValue(fileThis, out against))
                    {
                        against = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        opponents[fileThis] = against;
                        lost[fileThis] = 0;
                        tables[fileThis] = item.Key;
                    }

                    against.Add(fileOther);
                    lost[fileThis]++;
                }
            }

            HashSet<string> inPack;
            try
            {
                inPack = new HashSet<string>(PackFile.Read(mod.PackPath).Entries.Select(entry => entry.Path), StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception error)
            {
                plan.Skipped.Add(Lang.T("The pack couldn't be read: {0}", error.Message));
                return plan;
            }

            foreach (string file in opponents.Keys.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                string folder = file.Substring(0, file.LastIndexOf('/') + 1);
                string name = file.Substring(folder.Length);
                string table = tables[file];

                // Same path as a file of another mod, or the game's own name for the table: that file is there to
                // replace a whole table on purpose. With another name it would merge instead, and bring rows back.
                if (sharedPaths.ContainsKey(file))
                {
                    plan.Skipped.Add(file + ": " + Lang.T("{0} has a file with this very name, so one replaces the other whole (load order decides which)", sharedPaths[file]));
                    continue;
                }

                if (table != null && string.Equals(name, table.EndsWith("_tables", StringComparison.Ordinal) ? table.Substring(0, table.Length - 7) : table, StringComparison.OrdinalIgnoreCase))
                {
                    plan.Skipped.Add(file + ": " + Lang.T("has the game's own name for this table (it replaces the whole vanilla table on purpose)"));
                    continue;
                }

                int marks = opponents[file].Max(other => LeadingMarks(other.Substring(other.LastIndexOf('/') + 1))) + 1;
                string newPath = folder + new string('!', marks) + name.TrimStart('!');
                string newLower = newPath.ToLowerInvariant();
                if (opponents[file].Any(other => string.CompareOrdinal(newLower, other.ToLowerInvariant()) >= 0))
                {
                    plan.Skipped.Add(file + ": " + Lang.T("another mod's file sorts before anything we could name it"));
                    continue;
                }

                if (inPack.Contains(newPath))
                {
                    plan.Skipped.Add(file + ": " + Lang.T("the pack already has a file called {0}", newPath));
                    continue;
                }

                plan.Renames.Add(new InPackRename { OldPath = file, NewPath = newPath, Fixed = lost[file] });
            }

            return plan;
        }

        /// <summary>Does the renames in the pack. Make a copy of the pack first, this edits it in place.</summary>
        public static int Apply(string packPath, InPackFixPlan plan)
        {
            return PackRenamer.Rename(packPath, plan.Renames.ToDictionary(rename => rename.OldPath, rename => rename.NewPath, StringComparer.OrdinalIgnoreCase));
        }

        private static int LeadingMarks(string name)
        {
            int count = 0;
            while (count < name.Length && name[count] == '!') count++;
            return count;
        }
    }
}
