using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TotalWarModLauncher.Core.Mods
{
    /// <summary>
    /// The bookkeeping side of deleting mods: which files go with a pack, and cleaning the saved load orders.
    /// The actual delete is done by the caller (the launcher sends things to the Recycle Bin).
    /// </summary>
    public static class ModRemover
    {
        /// <summary>The pack plus its same-name pictures, the files to delete together.</summary>
        public static List<string> FilesOf(ModEntry entry)
        {
            var files = new List<string> { entry.PackPath };
            foreach (string extension in new[] { ".png", ".jpg" })
            {
                string picture = Path.ChangeExtension(entry.PackPath, extension);
                if (File.Exists(picture))
                {
                    files.Add(picture);
                }
            }

            return files;
        }

        /// <summary>Only packs in /data can be deleted from here. Workshop ones go away by unsubscribing on Steam.</summary>
        public static bool CanDelete(ModEntry entry)
        {
            return entry != null && entry.Source == ModSource.Data;
        }

        /// <summary>Drops these ids from a saved load order (settings or preset). Returns how many were removed.</summary>
        public static int RemoveIn(List<ModState> mods, ICollection<string> ids)
        {
            if (mods == null || ids.Count == 0)
            {
                return 0;
            }

            var set = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            return mods.RemoveAll(mod => set.Contains(mod.Id));
        }
    }
}
