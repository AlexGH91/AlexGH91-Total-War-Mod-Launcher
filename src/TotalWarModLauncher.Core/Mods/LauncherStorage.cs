using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace TotalWarModLauncher.Core.Mods
{
    /// <summary>Everything we remember between runs (ends up in settings.json).</summary>
    public sealed class LauncherSettings
    {
        public string GamePath { get; set; }

        /// <summary>The current load order, with on/off for each mod.</summary>
        public List<ModState> Mods { get; set; }

        public string LastProfile { get; set; }

        /// <summary>Drop a steam_appid.txt in the game folder before launching. Without it the game may relaunch itself through Steam and forget the mod list.</summary>
        public bool CreateSteamAppIdFile { get; set; }

        public bool CloseOnLaunch { get; set; }

        /// <summary>"Dark" or "Light".</summary>
        public string Theme { get; set; }

        /// <summary>Movie packs we turned into mod packs, so we know which ones we're allowed to turn back.</summary>
        public List<string> ConvertedMovies { get; set; }

        /// <summary>File name of the newest compatibility patch. Starts as the default, follows the patch if you rename it.</summary>
        public string PatchPackName { get; set; }

        /// <summary>All the compatibility patches the launcher made. Every fix goes into a new pack.</summary>
        public List<string> PatchPackNames { get; set; }

        /// <summary>How many patches we've made so far; keeps the files of a newer patch sorting before the older ones.</summary>
        public int PatchCounter { get; set; }

        public LauncherSettings()
        {
            PatchPackName = Conflicts.PatchBuilder.PatchPackName;
            Mods = new List<ModState>();
            ConvertedMovies = new List<string>();
            PatchPackNames = new List<string>();
            CreateSteamAppIdFile = true;
            Theme = "Dark";
        }
    }

    /// <summary>What we remember across games (launcher.json).</summary>
    public sealed class LauncherState
    {
        public string Game { get; set; }

        /// <summary>Code of the language file in use ("it"); empty until one is picked, and then Windows' language decides.</summary>
        public string Language { get; set; }
    }

    /// <summary>A preset: a name and a load order.</summary>
    public sealed class Profile
    {
        public string Name { get; set; }
        public List<ModState> Mods { get; set; }

        public Profile()
        {
            Mods = new List<ModState>();
        }
    }

    /// <summary>
    /// All our files live in %APPDATA%\TotalWarModLauncher. This class is the only one touching them.
    ///
    /// Every game has its own settings, load order, presets and backups. Rome II keeps them right in the root (that's
    /// where they were when this was a Rome II only launcher), the others get "games\[key]".
    /// </summary>
    public sealed class LauncherStorage
    {
        public const string DefaultGame = "rome2";

        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public string RootPath { get; private set; }

        /// <summary>The game whose files we're reading and writing. Change it with <see cref="SwitchGame"/>.</summary>
        public string GameKey { get; private set; }

        /// <summary>Folder of the current game's files.</summary>
        public string GameRoot
        {
            get { return string.Equals(GameKey, DefaultGame, StringComparison.OrdinalIgnoreCase) ? RootPath : Path.Combine(RootPath, "games", GameKey); }
        }

        public string SettingsPath { get { return Path.Combine(GameRoot, "settings.json"); } }
        public string ProfilesPath { get { return Path.Combine(GameRoot, "profiles"); } }
        public string BackupsPath { get { return Path.Combine(GameRoot, "backups"); } }

        /// <summary>The one file that isn't about a single game: which game was open last.</summary>
        public string LauncherStatePath { get { return Path.Combine(RootPath, "launcher.json"); } }

        /// <summary>Our folder under %APPDATA%.</summary>
        public const string FolderName = "TotalWarModLauncher";

        /// <summary>What the folder was called when the launcher was only for Rome II.</summary>
        private const string OldFolderName = "Rome2Launcher";

        public LauncherStorage()
            : this(DefaultRoot())
        {
        }

        /// <summary>
        /// %APPDATA%\TotalWarModLauncher. If that isn't there yet but the folder of the old Rome II launcher is, it gets
        /// renamed, so settings, presets and backups come along. If the rename fails we simply keep using the old one.
        /// </summary>
        private static string DefaultRoot()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string root = Path.Combine(appData, FolderName);
            string oldRoot = Path.Combine(appData, OldFolderName);
            if (!Directory.Exists(root) && Directory.Exists(oldRoot))
            {
                try
                {
                    Directory.Move(oldRoot, root);
                }
                catch (Exception)
                {
                    return oldRoot;
                }
            }

            return root;
        }

        public LauncherStorage(string rootPath)
        {
            RootPath = rootPath;
            GameKey = DefaultGame;
        }

        /// <summary>From now on read and write the files of this game.</summary>
        public void SwitchGame(string gameKey)
        {
            GameKey = string.IsNullOrWhiteSpace(gameKey) ? DefaultGame : gameKey.Trim().ToLowerInvariant();
        }

        /// <summary>Key of the game that was open when the launcher was closed (Rome II the first time).</summary>
        public string LoadLastGame()
        {
            LauncherState state = Load<LauncherState>(LauncherStatePath);
            return state != null && !string.IsNullOrWhiteSpace(state.Game) ? state.Game : DefaultGame;
        }

        public void SaveLastGame(string gameKey)
        {
            LauncherState state = Load<LauncherState>(LauncherStatePath) ?? new LauncherState();
            state.Game = gameKey;
            Save(LauncherStatePath, state);
        }

        /// <summary>The language picked last time, null if none was ever picked.</summary>
        public string LoadLanguage()
        {
            LauncherState state = Load<LauncherState>(LauncherStatePath);
            return state != null && !string.IsNullOrWhiteSpace(state.Language) ? state.Language : null;
        }

        public void SaveLanguage(string code)
        {
            LauncherState state = Load<LauncherState>(LauncherStatePath) ?? new LauncherState();
            state.Language = code;
            Save(LauncherStatePath, state);
        }

        public LauncherSettings LoadSettings()
        {
            return Load<LauncherSettings>(SettingsPath) ?? new LauncherSettings();
        }

        /// <summary>Where another game was last found, without switching to it (null if we never knew).</summary>
        public string SavedGamePath(string gameKey)
        {
            string current = GameKey;
            try
            {
                SwitchGame(gameKey);
                LauncherSettings other = Load<LauncherSettings>(SettingsPath);
                return other != null ? other.GamePath : null;
            }
            finally
            {
                GameKey = current;
            }
        }

        public void SaveSettings(LauncherSettings settings)
        {
            Save(SettingsPath, settings);
        }

        public List<string> ProfileNames()
        {
            if (!Directory.Exists(ProfilesPath))
            {
                return new List<string>();
            }

            return Directory.GetFiles(ProfilesPath, "*.json")
                .Select(path => Load<Profile>(path))
                .Where(profile => profile != null && !string.IsNullOrWhiteSpace(profile.Name))
                .Select(profile => profile.Name)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public Profile LoadProfile(string name)
        {
            return Load<Profile>(ProfilePath(name));
        }

        public void SaveProfile(Profile profile)
        {
            Save(ProfilePath(profile.Name), profile);
        }

        public void DeleteProfile(string name)
        {
            string path = ProfilePath(name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        /// <summary>Preset file path. Characters Windows doesn't like in file names become "_".</summary>
        public string ProfilePath(string name)
        {
            var builder = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in name.Trim())
            {
                builder.Append(invalid.Contains(c) ? '_' : c);
            }

            return Path.Combine(ProfilesPath, builder + ".json");
        }

        /// <summary>Workshop cache. Re-downloadable, so backups skip it.</summary>
        public string WorkshopCachePath { get { return Path.Combine(RootPath, "workshop"); } }

        /// <summary>
        /// Zips up settings, presets and the original movie packs ("backups" folder). The Workshop cache stays out,
        /// we can always fetch it again. Returns how many files went in.
        /// </summary>
        public int CreateBackup(string zipPath)
        {
            if (!Directory.Exists(RootPath))
            {
                throw new DirectoryNotFoundException("There is nothing to back up yet: " + RootPath + " doesn't exist.");
            }

            string root = Path.GetFullPath(RootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string cache = Path.GetFullPath(WorkshopCachePath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullZip = Path.GetFullPath(zipPath);
            string temp = fullZip + ".tmp";
            int count = 0;

            if (File.Exists(temp))
            {
                File.Delete(temp);
            }

            using (ZipArchive zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                foreach (string file in Directory.GetFiles(RootPath, "*", SearchOption.AllDirectories))
                {
                    string full = Path.GetFullPath(file);
                    if (full.StartsWith(cache, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(full, fullZip, StringComparison.OrdinalIgnoreCase)
                        || full.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string name = full.Substring(root.Length).Replace(Path.DirectorySeparatorChar, '/');
                    zip.CreateEntryFromFile(full, name, CompressionLevel.Optimal);
                    count++;
                }
            }

            if (File.Exists(fullZip))
            {
                File.Delete(fullZip);
            }

            File.Move(temp, fullZip);
            return count;
        }

        /// <summary>
        /// Puts a <see cref="CreateBackup"/> zip back. Files in the zip overwrite ours, anything else is left alone.
        /// Only settings.json, profiles\ and backups\ (of every game) are taken from the zip, so picking the wrong zip by mistake can't
        /// dump random stuff in here. Returns how many files were restored.
        /// </summary>
        public int RestoreBackup(string zipPath)
        {
            string root = Path.GetFullPath(RootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            {
                List<ZipArchiveEntry> entries = zip.Entries.Where(entry => entry.Name.Length > 0).ToList();
                bool valid = entries.Any(entry => IsBackupEntry(entry.FullName));
                if (!valid)
                {
                    throw new InvalidDataException("This zip isn't a TotalWarModLauncher backup (no settings.json, presets or backups inside).");
                }

                int count = 0;
                foreach (ZipArchiveEntry entry in entries)
                {
                    if (!IsBackupEntry(entry.FullName))
                    {
                        continue;
                    }

                    string target = Path.GetFullPath(Path.Combine(RootPath, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, true);
                    count++;
                }

                return count;
            }
        }

        private static bool IsBackupEntry(string name)
        {
            string path = name.Replace('\\', '/');
            if (string.Equals(path, "launcher.json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // The other games keep the same three things one level down, in "games/[key]/".
            if (path.StartsWith("games/", StringComparison.OrdinalIgnoreCase))
            {
                int slash = path.IndexOf('/', 6);
                if (slash < 0)
                {
                    return false;
                }

                path = path.Substring(slash + 1);
            }

            return string.Equals(path, "settings.json", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("profiles/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("backups/", StringComparison.OrdinalIgnoreCase);
        }

        private T Load<T>(string path) where T : class
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return serializer.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (Exception)
            {
                // A broken json shouldn't stop the launcher from opening. Start fresh instead.
                return null;
            }
        }

        private void Save(string path, object value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            // Temp file + move, so a crash halfway through doesn't wipe the old file.
            string temp = path + ".tmp";
            File.WriteAllText(temp, serializer.Serialize(value), new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temp, path);
        }
    }
}
