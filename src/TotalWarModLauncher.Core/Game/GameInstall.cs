using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using TotalWarModLauncher.Core.Packs;

namespace TotalWarModLauncher.Core.Game
{
    /// <summary>
    /// Where everything lives in the install of one game (Rome II, Attila, the Warhammers).
    ///
    /// Paths and launch details copied from how Runcher handles these games (https://github.com/Frodo45127/runcher).
    /// </summary>
    public sealed class GameInstall
    {
        public const string ModListFileName = "mod_list.txt";

        /// <summary>Which game this is.</summary>
        public GameInfo Game { get; private set; }

        public string GamePath { get; private set; }

        public string DataPath { get { return Path.Combine(GamePath, "data"); } }
        public string ExecutablePath { get { return Path.Combine(GamePath, Game.ExecutableName); } }
        public string ModListPath { get { return Path.Combine(GamePath, ModListFileName); } }

        /// <summary>Workshop downloads: "steamapps/workshop/content/[app id]", sitting next to "steamapps/common".</summary>
        public string WorkshopPath
        {
            get
            {
                DirectoryInfo common = Directory.GetParent(GamePath.TrimEnd('\\', '/'));
                DirectoryInfo steamapps = common != null ? common.Parent : null;
                return steamapps != null ? Path.Combine(steamapps.FullName, "workshop", "content", Game.SteamAppId) : null;
            }
        }

        /// <summary>The "mods" folder inside the game folder. Only the versions that aren't from Steam use it.</summary>
        public string ModsFolderPath { get { return Path.Combine(GamePath, "mods"); } }

        /// <summary>Is this a Steam install? Steam keeps its games in "steamapps\common".</summary>
        public bool IsSteam
        {
            get
            {
                DirectoryInfo common = Directory.GetParent(GamePath.TrimEnd('\\', '/'));
                return common != null && common.Parent != null
                    && string.Equals(common.Name, "common", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(common.Parent.Name, "steamapps", StringComparison.OrdinalIgnoreCase);
            }
        }

        public GameInstall(string gamePath, GameInfo game = null)
        {
            GamePath = Path.GetFullPath(gamePath);
            Game = game ?? GameInfo.Rome2;
        }

        /// <summary>
        /// Vanilla packs in /data: the list above plus whatever "data/manifest.txt" says (tab separated, name first).
        /// Can't trust the manifest alone, some installs are missing packs in it (movies.pack for one), so packs whose
        /// header says "release", "patch" or "boot" count too.
        /// </summary>
        public HashSet<string> VanillaPacks()
        {
            var packs = new HashSet<string>(Game.KnownVanillaPacks, StringComparer.OrdinalIgnoreCase);
            string manifest = Path.Combine(DataPath, "manifest.txt");
            if (File.Exists(manifest))
            {
                try
                {
                    foreach (string line in File.ReadAllLines(manifest))
                    {
                        string name = line.Split('\t')[0].Trim();
                        if (name.EndsWith(".pack", StringComparison.OrdinalIgnoreCase) && name.IndexOfAny(new[] { '/', '\\' }) < 0)
                        {
                            packs.Add(name);
                        }
                    }
                }
                catch (IOException)
                {
                    // Can't read the manifest? The hardcoded list covers it.
                }
            }

            // DLC and patch packs aren't always in the manifest, but their header says what they are: anything that
            // isn't a mod or movie pack belongs to the game.
            if (Directory.Exists(DataPath))
            {
                foreach (string path in Directory.GetFiles(DataPath, "*.pack", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        PackFileType type = PackFile.ReadHeader(path).FileType;
                        if (type != PackFileType.Mod && type != PackFileType.Movie)
                        {
                            packs.Add(Path.GetFileName(path));
                        }
                    }
                    catch (Exception)
                    {
                        // Not a pack we can read; the scanner will say so if it matters.
                    }
                }
            }

            return packs;
        }

        /// <summary>Good enough check: the game's exe and a data folder.</summary>
        public static bool IsValid(string gamePath, GameInfo game = null)
        {
            return !string.IsNullOrWhiteSpace(gamePath)
                && File.Exists(Path.Combine(gamePath, (game ?? GameInfo.Rome2).ExecutableName))
                && Directory.Exists(Path.Combine(gamePath, "data"));
        }

        /// <summary>Where the Epic Games Launcher keeps one small file for every game it installed.</summary>
        public static string EpicManifestsPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests"); }
        }

        /// <summary>
        /// The game among the ones the Epic Games Launcher installed, null if it's not there. Each *.item file is a
        /// JSON with an "InstallLocation": the one that has our exe and a data folder is the game.
        /// </summary>
        public static string DetectEpic(GameInfo game, string manifestsPath = null)
        {
            manifestsPath = manifestsPath ?? EpicManifestsPath;
            try
            {
                if (!Directory.Exists(manifestsPath))
                {
                    return null;
                }

                foreach (string manifest in Directory.GetFiles(manifestsPath, "*.item"))
                {
                    Match match = Regex.Match(File.ReadAllText(manifest), "\"InstallLocation\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    if (!match.Success)
                    {
                        continue;
                    }

                    string location = match.Groups[1].Value.Replace("\\\\", "\\").Replace("\\/", "/");
                    if (IsValid(location, game))
                    {
                        return Path.GetFullPath(location);
                    }
                }
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is ArgumentException || error is NotSupportedException))
                {
                    throw;
                }
            }

            return null;
        }

        /// <summary>Looks for the game in the Steam libraries, then among the Epic games. Null if it's in neither.</summary>
        public static string Detect(GameInfo game = null)
        {
            game = game ?? GameInfo.Rome2;
            foreach (string library in SteamLibraries())
            {
                // Steam writes down the folder it installed each app in; that beats guessing the folder name.
                string steamapps = Path.Combine(library, "steamapps");
                string folder = InstallDir(Path.Combine(steamapps, "appmanifest_" + game.SteamAppId + ".acf")) ?? game.SteamFolderName;
                foreach (string name in new[] { folder, game.SteamFolderName }.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    string candidate = Path.Combine(steamapps, "common", name);
                    if (IsValid(candidate, game))
                    {
                        return candidate;
                    }
                }
            }

            // Steam also leaves an uninstall entry with the install path, handy as a fallback.
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (RegistryKey key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App " + game.SteamAppId))
                    {
                        string location = key != null ? key.GetValue("InstallLocation") as string : null;
                        if (IsValid(location, game))
                        {
                            return location;
                        }
                    }
                }
                catch (Exception)
                {
                    // No registry (or no access to it), move on.
                }
            }

            // Not from Steam: maybe from Epic.
            return DetectEpic(game);
        }

        /// <summary>The "installdir" of an appmanifest_*.acf file, null if the file isn't there or doesn't say.</summary>
        public static string InstallDir(string manifestPath)
        {
            try
            {
                if (!File.Exists(manifestPath))
                {
                    return null;
                }

                Match match = Regex.Match(File.ReadAllText(manifestPath), "\"installdir\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"");
                return match.Success && match.Groups[1].Value.Length > 0 ? match.Groups[1].Value.Replace("\\\\", "\\") : null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        /// <summary>Root folders of every Steam library we can find.</summary>
        public static List<string> SteamLibraries()
        {
            var libraries = new List<string>();
            string steamPath = SteamPath();
            if (steamPath == null)
            {
                return libraries;
            }

            libraries.Add(steamPath);

            string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                try
                {
                    libraries.AddRange(ParseLibraryFolders(File.ReadAllText(vdf)));
                }
                catch (IOException)
                {
                    // Can't read it, so we only know about the main library.
                }
            }

            return libraries
                .Select(path => path.TrimEnd('\\', '/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Pulls the library paths out of "libraryfolders.vdf". Quick regex, no full VDF parser needed.</summary>
        public static IEnumerable<string> ParseLibraryFolders(string vdf)
        {
            foreach (Match match in Regex.Matches(vdf, "\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\""))
            {
                yield return match.Groups[1].Value.Replace("\\\\", "\\");
            }
        }

        private static string SteamPath()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    string path = key != null ? key.GetValue("SteamPath") as string : null;
                    if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                    {
                        return Path.GetFullPath(path);
                    }
                }
            }
            catch (Exception)
            {
                // No registry (or no access to it).
            }

            string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            return Directory.Exists(defaultPath) ? defaultPath : null;
        }
    }
}
