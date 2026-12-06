using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TotalWarModLauncher.Core.Game;
using TotalWarModLauncher.Core.Packs;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher.Core.Mods
{
    public enum ModSource
    {
        Data,
        Workshop,

        /// <summary>The "mods" folder of the game: where the versions that aren't from Steam (Epic) keep their mods.</summary>
        Folder,
    }

    /// <summary>A mod pack we found on disk.</summary>
    public sealed class ModEntry
    {
        /// <summary>The pack file name. That's how the game refers to mods too, so it's our id.</summary>
        public string Id { get; set; }
        public string PackPath { get; set; }
        public ModSource Source { get; set; }
        public string WorkshopId { get; set; }
        public PackFileType FileType { get; set; }
        public long Size { get; set; }
        public DateTime LastModified { get; set; }

        /// <summary>The game loads movie packs in /data no matter what, so there's no turning them off.</summary>
        public bool CanBeToggled
        {
            get { return !(FileType == PackFileType.Movie && Source == ModSource.Data); }
        }

        public bool IsMovie { get { return FileType == PackFileType.Movie; } }

        /// <summary>
        /// A readable name made from the file name, for packs that have no Workshop title:
        /// "_divide_et_impera_release_12_Part1.pack" -> "Divide et impera release 12 Part1",
        /// "DEI_AI_Overhaul_0_5_0.pack" -> "DEI AI Overhaul 0.5.0".
        /// </summary>
        public static string NameFromFile(string packName)
        {
            string name = packName ?? string.Empty;
            if (name.EndsWith(".pack", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 5);
            }

            // Modders love prefixes like "!!!", "@@@@" or "000_" to push their pack up the alphabet. Not part of the name.
            name = Regex.Replace(name, @"^([@!_\-~.#\s]+|0+[_\-\s]+)+", string.Empty);

            // Version numbers written with underscores (0_5_0) read better with dots.
            name = Regex.Replace(name, @"(?<=\d)_(?=\d)", ".");
            name = Regex.Replace(name.Replace('_', ' '), @"\s{2,}", " ").Trim();
            if (name.Length == 0)
            {
                return packName;
            }

            return char.IsLower(name[0]) ? char.ToUpperInvariant(name[0]) + name.Substring(1) : name;
        }

        public string SourceDescription
        {
            get { return Source == ModSource.Data ? "Data" : Source == ModSource.Folder ? "Mods folder" : "Workshop (" + WorkshopId + ")"; }
        }

        public override string ToString()
        {
            return Id;
        }
    }

    /// <summary>What a scan found (plus anything weird along the way).</summary>
    public sealed class ScanResult
    {
        public List<ModEntry> Mods { get; private set; }
        public List<string> Warnings { get; private set; }

        public ScanResult()
        {
            Mods = new List<ModEntry>();
            Warnings = new List<string>();
        }
    }

    /// <summary>Finds mod packs in /data, in the Workshop folder (Steam) and in the game's own "mods" folder (other stores).</summary>
    public static class ModScanner
    {
        public static ScanResult Scan(GameInstall install)
        {
            var result = new ScanResult();
            var seen = new Dictionary<string, ModEntry>(StringComparer.OrdinalIgnoreCase);

            if (Directory.Exists(install.DataPath))
            {
                // Skip vanilla packs. Some of them are movie type too (movies.pack, movies_rome2.pack) and used to show up as mods.
                HashSet<string> vanilla = install.VanillaPacks();
                foreach (string path in Directory.GetFiles(install.DataPath, "*.pack", SearchOption.TopDirectoryOnly).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    if (!vanilla.Contains(Path.GetFileName(path)))
                    {
                        AddPack(result, seen, path, ModSource.Data, null);
                    }
                }
            }

            string workshop = install.WorkshopPath;
            if (workshop != null && Directory.Exists(workshop))
            {
                foreach (string folder in Directory.GetDirectories(workshop).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    string workshopId = Path.GetFileName(folder);
                    foreach (string path in Directory.GetFiles(folder, "*.pack", SearchOption.TopDirectoryOnly).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    {
                        AddPack(result, seen, path, ModSource.Workshop, workshopId);
                    }
                }
            }

            // No Workshop outside Steam: there the mods sit in "mods" inside the game folder, in subfolders too
            // ("mods/mymods" for your own, one folder per downloaded mod).
            string mods = install.ModsFolderPath;
            if (Directory.Exists(mods))
            {
                foreach (string path in Directory.GetFiles(mods, "*.pack", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    AddPack(result, seen, path, ModSource.Folder, null);
                }
            }

            return result;
        }

        private static void AddPack(ScanResult result, Dictionary<string, ModEntry> seen, string path, ModSource source, string workshopId)
        {
            PackFile header;
            try
            {
                header = PackFile.ReadHeader(path);
            }
            catch (Exception error)
            {
                result.Warnings.Add(Lang.T("Skipped {0}: {1}", path, error.Message));
                return;
            }

            // Release/patch/boot packs belong to the game, not to mods.
            if (header.FileType != PackFileType.Mod && header.FileType != PackFileType.Movie)
            {
                return;
            }

            string id = Path.GetFileName(path);
            ModEntry existing;
            if (seen.TryGetValue(id, out existing))
            {
                result.Warnings.Add(Lang.T("Duplicate pack name {0}: using {1}, ignoring {2}.", id, existing.PackPath, path));
                return;
            }

            var info = new FileInfo(path);
            var entry = new ModEntry
            {
                Id = id,
                PackPath = path,
                Source = source,
                WorkshopId = workshopId,
                FileType = header.FileType,
                Size = info.Length,
                LastModified = info.LastWriteTime,
            };

            seen[id] = entry;
            result.Mods.Add(entry);
        }
    }
}
