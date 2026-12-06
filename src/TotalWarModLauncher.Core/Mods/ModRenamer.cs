using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TotalWarModLauncher.Core.Mods
{
    /// <summary>
    /// Renames a pack in /data, together with its picture and the backup we may have of it.
    ///
    /// Only for packs in the game's data folder (your own mods, the compatibility patch). Workshop packs belong to
    /// Steam: rename one and Steam just downloads it again on the next update, so we don't even offer it.
    /// </summary>
    public static class ModRenamer
    {
        /// <summary>
        /// Checks a new name and returns the full file name ("My mod" -> "My mod.pack").
        /// Throws ArgumentException with a message you can show as is.
        /// </summary>
        public static string ValidName(string newName, string oldId, string dataPath, ICollection<string> vanillaPacks)
        {
            string name = (newName ?? string.Empty).Trim();
            if (!name.EndsWith(".pack", StringComparison.OrdinalIgnoreCase))
            {
                name += ".pack";
            }

            if (name.Length <= ".pack".Length)
            {
                throw new ArgumentException("The name can't be empty.");
            }

            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException("The name can't contain any of these: \\ / : * ? \" < > |");
            }

            // The game reads mod_list.txt lines like: mod "name.pack"; so a quote or semicolon would break it.
            if (name.IndexOf(';') >= 0)
            {
                throw new ArgumentException("The name can't contain ';' (it would break mod_list.txt).");
            }

            if (vanillaPacks != null && vanillaPacks.Contains(name))
            {
                throw new ArgumentException(name + " is one of the game's own packs, pick another name.");
            }

            bool sameFile = string.Equals(name, oldId, StringComparison.OrdinalIgnoreCase);
            if (!sameFile && File.Exists(Path.Combine(dataPath, name)))
            {
                throw new ArgumentException("There's already a " + name + " in the data folder.");
            }

            return name;
        }

        /// <summary>
        /// Renames the pack on disk, plus "same name" .png/.jpg next to it and its copy in the backups folder (if any).
        /// Returns the new file name.
        /// </summary>
        public static string Rename(ModEntry entry, string newName, string dataPath, ICollection<string> vanillaPacks, string backupFolder)
        {
            if (entry.Source != ModSource.Data)
            {
                throw new InvalidOperationException("Only packs in the data folder can be renamed. Workshop packs are managed by Steam.");
            }

            string name = ValidName(newName, entry.Id, dataPath, vanillaPacks);
            if (string.Equals(name, entry.Id, StringComparison.Ordinal))
            {
                return name;
            }

            string folder = Path.GetDirectoryName(entry.PackPath);
            MoveFile(entry.PackPath, Path.Combine(folder, name));

            // Pictures follow the pack, otherwise the mod loses its icon.
            foreach (string extension in new[] { ".png", ".jpg" })
            {
                string picture = Path.ChangeExtension(entry.PackPath, extension);
                if (File.Exists(picture))
                {
                    string target = Path.ChangeExtension(Path.Combine(folder, name), extension);
                    if (!File.Exists(target) || string.Equals(target, picture, StringComparison.OrdinalIgnoreCase))
                    {
                        MoveFile(picture, target);
                    }
                }
            }

            // Converted movie packs keep their original in the backups folder under the pack name.
            if (backupFolder != null)
            {
                string backup = Path.Combine(backupFolder, entry.Id);
                string newBackup = Path.Combine(backupFolder, name);
                if (File.Exists(backup) && (!File.Exists(newBackup) || string.Equals(backup, newBackup, StringComparison.OrdinalIgnoreCase)))
                {
                    MoveFile(backup, newBackup);
                }
            }

            return name;
        }

        /// <summary>Swaps an id in a saved load order (settings or preset). Returns true if it was there.</summary>
        public static bool RenameIn(List<ModState> mods, string oldId, string newId)
        {
            bool found = false;
            if (mods == null)
            {
                return false;
            }

            foreach (ModState mod in mods.Where(mod => string.Equals(mod.Id, oldId, StringComparison.OrdinalIgnoreCase)))
            {
                mod.Id = newId;
                found = true;
            }

            return found;
        }

        private static void MoveFile(string from, string to)
        {
            // Windows won't rename "a.pack" to "A.pack" directly (same file as far as it cares), so go through a temp name.
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            {
                string temp = from + ".renaming";
                File.Move(from, temp);
                File.Move(temp, to);
                return;
            }

            File.Move(from, to);
        }
    }
}
