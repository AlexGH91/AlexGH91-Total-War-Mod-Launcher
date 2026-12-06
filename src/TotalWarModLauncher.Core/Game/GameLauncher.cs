using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using TotalWarModLauncher.Core.Mods;
using TotalWarModLauncher.Core.Packs;

namespace TotalWarModLauncher.Core.Game
{
    /// <summary>
    /// Starts the game with our mod list (Rome II and every Total War after it take the list the same way). Same recipe Runcher uses (https://github.com/Frodo45127/runcher):
    /// - write "mod_list.txt" in the game folder (UTF-8)
    /// - packs outside /data need their folder added with "add_working_directory"
    /// - one "mod" line per mod pack, in load order (movie packs just need the folder)
    /// - run the game exe with "mod_list.txt;" as argument
    /// </summary>
    public static class GameLauncher
    {
        public const string SteamAppIdFileName = "steam_appid.txt";

        public static string BuildModListContent(GameInstall install, IEnumerable<ModItem> enabledMods)
        {
            var folders = new List<string>();
            var packs = new List<string>();
            string dataPath = NormalizeFolder(install.DataPath);

            foreach (ModItem item in enabledMods.Where(item => item.Enabled))
            {
                string folder = NormalizeFolder(Path.GetDirectoryName(item.Entry.PackPath));
                bool inData = string.Equals(folder, dataPath, StringComparison.OrdinalIgnoreCase);

                if (!inData && !folders.Contains(folder, StringComparer.OrdinalIgnoreCase))
                {
                    folders.Add(folder);
                }

                if (item.Entry.FileType == PackFileType.Mod)
                {
                    packs.Add("mod \"" + item.Entry.Id + "\";");
                }
            }

            var builder = new StringBuilder();
            foreach (string folder in folders)
            {
                builder.Append("add_working_directory \"").Append(folder).Append("\";\n");
            }

            builder.Append(string.Join("\n", packs));
            return builder.ToString();
        }

        /// <summary>Write mod_list.txt and start the game.</summary>
        public static Process Launch(GameInstall install, ModList mods, bool createSteamAppIdFile)
        {
            if (!File.Exists(install.ExecutablePath))
            {
                throw new FileNotFoundException("Game executable not found.", install.ExecutablePath);
            }

            // Shogun 2 reads this file as UTF-16 (no byte order mark), the later games as UTF-8.
            Encoding encoding = install.Game.ModListIsUtf16 ? (Encoding)new UnicodeEncoding(false, false) : new UTF8Encoding(false);
            File.WriteAllText(install.ModListPath, BuildModListContent(install, mods.EnabledItems), encoding);

            string appIdPath = Path.Combine(install.GamePath, SteamAppIdFileName);
            // Only Steam's version restarts itself through Steam; the others have no use for this file.
            if (createSteamAppIdFile && install.IsSteam && !File.Exists(appIdPath))
            {
                File.WriteAllText(appIdPath, install.Game.SteamAppId, Encoding.ASCII);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = install.ExecutablePath,
                Arguments = GameInstall.ModListFileName + ";",
                WorkingDirectory = install.GamePath,
                UseShellExecute = false,
            };

            return Process.Start(startInfo);
        }

        private static string NormalizeFolder(string folder)
        {
            // Backslashes, like Runcher does (full path, without the "\\?\" prefix).
            return Path.GetFullPath(folder).TrimEnd('\\', '/');
        }
    }
}
