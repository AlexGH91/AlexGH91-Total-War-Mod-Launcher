using System;
using System.Collections.Generic;
using System.Linq;

namespace TotalWarModLauncher.Core.Mods
{
    /// <summary>What we save per mod: its id and whether it's on. A list of these is a load order.</summary>
    public sealed class ModState
    {
        public string Id { get; set; }
        public bool Enabled { get; set; }

        public ModState()
        {
        }

        public ModState(string id, bool enabled)
        {
            Id = id;
            Enabled = enabled;
        }
    }

    /// <summary>One entry of the load order.</summary>
    public sealed class ModItem
    {
        public ModEntry Entry { get; private set; }
        public bool Enabled { get; set; }

        public string Id { get { return Entry.Id; } }

        public ModItem(ModEntry entry, bool enabled)
        {
            Entry = entry;
            Enabled = enabled || !entry.CanBeToggled;
        }
    }

    /// <summary>
    /// The mods in load order. Top of the list = highest priority: when two packs ship the same file, the game
    /// takes it from the one higher up.
    /// </summary>
    public sealed class ModList
    {
        private readonly List<ModItem> items = new List<ModItem>();

        public IReadOnlyList<ModItem> Items { get { return items; } }

        /// <summary>What the game will actually load, in order.</summary>
        public IEnumerable<ModItem> EnabledItems { get { return items.Where(item => item.Enabled); } }

        /// <summary>Mods we had saved that aren't installed anymore (unsubscribed, deleted...).</summary>
        public List<string> MissingMods { get; private set; }

        public ModList()
        {
            MissingMods = new List<string>();
        }

        /// <summary>
        /// Merges what's installed with what we saved. Known mods keep their spot and on/off state;
        /// new ones go at the end, switched off, A to Z.
        /// </summary>
        public static ModList Build(IEnumerable<ModEntry> installed, IEnumerable<ModState> saved)
        {
            var list = new ModList();
            var byId = installed.ToDictionary(mod => mod.Id, StringComparer.OrdinalIgnoreCase);
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ModState state in saved ?? Enumerable.Empty<ModState>())
            {
                ModEntry entry;
                if (state == null || state.Id == null || added.Contains(state.Id))
                {
                    continue;
                }

                if (byId.TryGetValue(state.Id, out entry))
                {
                    list.items.Add(new ModItem(entry, state.Enabled));
                    added.Add(entry.Id);
                }
                else if (state.Enabled)
                {
                    list.MissingMods.Add(state.Id);
                }
            }

            foreach (ModEntry entry in byId.Values.Where(mod => !added.Contains(mod.Id)).OrderBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase))
            {
                list.items.Add(new ModItem(entry, false));
            }

            list.KeepMoviesFirst();
            return list;
        }

        /// <summary>Snapshot to save, in load order.</summary>
        public List<ModState> ToStates()
        {
            return items.Select(item => new ModState(item.Id, item.Enabled)).ToList();
        }

        public ModItem Find(string id)
        {
            return items.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        public int IndexOf(string id)
        {
            return items.FindIndex(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Nudge mods up (negative) or down (positive), keeping them in the same order between themselves.</summary>
        public void Move(IEnumerable<string> ids, int offset)
        {
            var selected = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            if (offset == 0 || selected.Count == 0)
            {
                return;
            }

            int step = offset < 0 ? -1 : 1;
            for (int moved = 0; moved < Math.Abs(offset); moved++)
            {
                if (step < 0)
                {
                    for (int i = 1; i < items.Count; i++)
                    {
                        if (selected.Contains(items[i].Id) && !selected.Contains(items[i - 1].Id))
                        {
                            Swap(i, i - 1);
                        }
                    }
                }
                else
                {
                    for (int i = items.Count - 2; i >= 0; i--)
                    {
                        if (selected.Contains(items[i].Id) && !selected.Contains(items[i + 1].Id))
                        {
                            Swap(i, i + 1);
                        }
                    }
                }
            }

            KeepMoviesFirst();
        }

        /// <summary>Send mods straight to the top or the bottom.</summary>
        public void MoveToEdge(IEnumerable<string> ids, bool top)
        {
            var selected = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            List<ModItem> moving = items.Where(item => selected.Contains(item.Id)).ToList();
            List<ModItem> rest = items.Where(item => !selected.Contains(item.Id)).ToList();

            items.Clear();
            if (top)
            {
                items.AddRange(moving);
                items.AddRange(rest);
            }
            else
            {
                items.AddRange(rest);
                items.AddRange(moving);
            }

            KeepMoviesFirst();
        }

        /// <summary>
        /// Drag and drop: put the mods right before another one. Null target = after the last active mod.
        /// </summary>
        public void MoveBefore(IEnumerable<string> ids, string beforeId)
        {
            var selected = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            if (selected.Count == 0 || (beforeId != null && selected.Contains(beforeId)))
            {
                return;
            }

            List<ModItem> moving = items.Where(item => selected.Contains(item.Id)).ToList();
            items.RemoveAll(item => selected.Contains(item.Id));

            int index = beforeId != null ? IndexOf(beforeId) : -1;
            if (index < 0)
            {
                index = items.FindLastIndex(item => item.Enabled) + 1;
            }

            items.InsertRange(index, moving);
            KeepMoviesFirst();
        }

        /// <summary>
        /// Alt+Up / Alt+Down: every selected mod moves one step among the active mod packs (movies don't count).
        /// Gaps in the selection stay as they are. Returns false when there was nowhere to go.
        /// </summary>
        public bool MoveStep(IEnumerable<string> ids, bool up)
        {
            var selected = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            List<int> slots = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Enabled && !items[i].Entry.IsMovie)
                {
                    slots.Add(i);
                }
            }

            List<ModItem> order = slots.Select(i => items[i]).ToList();
            bool moved = false;
            if (up)
            {
                for (int i = 1; i < order.Count; i++)
                {
                    if (selected.Contains(order[i].Id) && !selected.Contains(order[i - 1].Id))
                    {
                        ModItem swap = order[i];
                        order[i] = order[i - 1];
                        order[i - 1] = swap;
                        moved = true;
                    }
                }
            }
            else
            {
                for (int i = order.Count - 2; i >= 0; i--)
                {
                    if (selected.Contains(order[i].Id) && !selected.Contains(order[i + 1].Id))
                    {
                        ModItem swap = order[i];
                        order[i] = order[i + 1];
                        order[i + 1] = swap;
                        moved = true;
                    }
                }
            }

            for (int i = 0; i < slots.Count; i++)
            {
                items[slots[i]] = order[i];
            }

            return moved;
        }

        /// <summary>A to Z by pack name, the way the game orders things by default. Active mods stay first.</summary>
        public void SortAlphabetically()
        {
            List<ModItem> sorted = items
                .OrderBy(item => item.Enabled ? 0 : 1)
                .ThenBy(item => item.Id, StringComparer.Ordinal)
                .ToList();

            items.Clear();
            items.AddRange(sorted);
            KeepMoviesFirst();
        }

        /// <summary>
        /// Turns mods on and drops them right after the last active one. A freshly activated mod starts with the
        /// lowest priority instead of jumping in wherever it happened to sit.
        /// </summary>
        public void EnableAtEnd(IEnumerable<string> ids)
        {
            foreach (string id in ids)
            {
                ModItem item = Find(id);
                if (item == null || item.Enabled || !item.Entry.CanBeToggled)
                {
                    continue;
                }

                items.Remove(item);
                item.Enabled = true;
                int lastEnabled = items.FindLastIndex(other => other.Enabled);
                items.Insert(lastEnabled + 1, item);
            }

            KeepMoviesFirst();
        }

        /// <summary>1-based position of every active mod, movies included. #1 is the top priority.</summary>
        public Dictionary<string, int> EnabledPositions()
        {
            var positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (ModItem item in EnabledItems)
            {
                positions[item.Id] = positions.Count + 1;
            }

            return positions;
        }

        public void SetEnabled(string id, bool enabled)
        {
            ModItem item = Find(id);
            if (item != null && item.Entry.CanBeToggled)
            {
                item.Enabled = enabled;
            }
        }

        /// <summary>
        /// The game always gives movie packs priority over mod packs, so we keep them pinned on top.
        /// That way what you see in the list is the real order.
        /// </summary>
        private void KeepMoviesFirst()
        {
            List<ModItem> ordered = items.Where(item => item.Entry.IsMovie).Concat(items.Where(item => !item.Entry.IsMovie)).ToList();
            items.Clear();
            items.AddRange(ordered);
        }

        private void Swap(int a, int b)
        {
            ModItem temp = items[a];
            items[a] = items[b];
            items[b] = temp;
        }
    }
}
