using System;
using System.Collections.Generic;
using System.Linq;

namespace TotalWarModLauncher.Core.Game
{
    /// <summary>
    /// What changes from one Total War game to the next, as far as a mod manager cares: where Steam puts it, what the
    /// exe is called, which pack format it uses and which table layouts.
    ///
    /// Values from RPFM's game definitions (https://github.com/Frodo45127/rpfm, rpfm_lib/src/games/supported_games.rs).
    /// </summary>
    public sealed class GameInfo
    {
        /// <summary>Short id used in our own files and folders ("rome2", "warhammer3"...).</summary>
        public string Key { get; private set; }

        /// <summary>Name shown to the user.</summary>
        public string Name { get; private set; }

        public string SteamAppId { get; private set; }
        public string ExecutableName { get; private set; }

        /// <summary>Folder name under "steamapps/common".</summary>
        public string SteamFolderName { get; private set; }

        /// <summary>"PFH3" to "PFH6": the format mod packs of this game use. Reading takes all of them for any game.</summary>
        public string PackVersion { get; private set; }

        /// <summary>Shogun 2 wants its mod list file in UTF-16; everything after it reads plain UTF-8.</summary>
        public bool ModListIsUtf16 { get; private set; }

        /// <summary>Embedded resource with the table layouts.</summary>
        public string SchemaResource { get; private set; }

        /// <summary>The game's own packs, for games where "data/manifest.txt" can't be trusted to list them all.</summary>
        public IReadOnlyList<string> KnownVanillaPacks { get; private set; }

        private GameInfo()
        {
        }

        public override string ToString()
        {
            return Name;
        }

        public static readonly GameInfo Rome2 = new GameInfo
        {
            Key = "rome2",
            Name = "Total War: Rome II",
            SteamAppId = "214950",
            ExecutableName = "Rome2.exe",
            SteamFolderName = "Total War Rome II",
            PackVersion = "PFH4",
            SchemaResource = "schema_rome2.json",
            KnownVanillaPacks = new[]
            {
                "blood_rome2.pack", "boot.pack", "data.pack", "data_rome2.pack", "divided.pack", "gaul.pack", "greeks.pack", "invasion.pack",
                "local_en_shared_rome2.pack", "local_cz.pack", "local_en.pack", "local_fr.pack", "local_ge.pack", "local_it.pack", "local_pl.pack",
                "local_ru.pack", "local_tr.pack", "local_sp.pack", "models.pack", "models_rome2.pack", "models2.pack", "models2_rome2.pack",
                "models3_rome2.pack", "movies.pack", "movies_rome2.pack", "music.pack", "music_rome2.pack", "music_en_shared_rome2.pack",
                "music_fr.pack", "music_ge.pack", "music_it.pack", "music_ru.pack", "music_sp.pack", "punic.pack", "sound.pack", "sound_rome2.pack",
                "terrain.pack", "terrain_rome2.pack", "terrain2.pack", "terrain2_rome2.pack", "terrain3_rome2.pack", "tiles.pack", "tiles_rome2.pack",
                "tiles2.pack", "tiles2_rome2.pack", "tiles3.pack", "tiles3_rome2.pack", "tiles4.pack", "tiles4_rome2.pack",
            },
        };

        public static readonly GameInfo Attila = new GameInfo
        {
            Key = "attila",
            Name = "Total War: Attila",
            SteamAppId = "325610",
            ExecutableName = "Attila.exe",
            SteamFolderName = "Total War Attila",
            PackVersion = "PFH4",
            SchemaResource = "schema_attila.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Warhammer = new GameInfo
        {
            Key = "warhammer",
            Name = "Total War: Warhammer",
            SteamAppId = "364360",
            ExecutableName = "Warhammer.exe",
            SteamFolderName = "Total War WARHAMMER",
            PackVersion = "PFH4",
            SchemaResource = "schema_warhammer.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Warhammer2 = new GameInfo
        {
            Key = "warhammer2",
            Name = "Total War: Warhammer II",
            SteamAppId = "594570",
            ExecutableName = "Warhammer2.exe",
            SteamFolderName = "Total War WARHAMMER II",
            PackVersion = "PFH5",
            SchemaResource = "schema_warhammer_2.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Shogun2 = new GameInfo
        {
            Key = "shogun2",
            Name = "Total War: Shogun 2",
            SteamAppId = "34330",
            ExecutableName = "shogun2.exe",
            SteamFolderName = "Total War SHOGUN 2",
            PackVersion = "PFH3",
            ModListIsUtf16 = true,
            SchemaResource = "schema_shogun_2.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Thrones = new GameInfo
        {
            Key = "thrones",
            Name = "Total War Saga: Thrones of Britannia",
            SteamAppId = "712100",
            ExecutableName = "thrones.exe",
            SteamFolderName = "Total War Saga Thrones of Britannia",
            PackVersion = "PFH4",
            SchemaResource = "schema_thrones.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo ThreeKingdoms = new GameInfo
        {
            Key = "threekingdoms",
            Name = "Total War: Three Kingdoms",
            SteamAppId = "779340",
            ExecutableName = "Three_Kingdoms.exe",
            SteamFolderName = "Total War THREE KINGDOMS",
            PackVersion = "PFH5",
            SchemaResource = "schema_three_kingdoms.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "database.pack", "movies.pack" },
        };

        public static readonly GameInfo Troy = new GameInfo
        {
            Key = "troy",
            Name = "Total War Saga: Troy",
            SteamAppId = "1099410",
            ExecutableName = "Troy.exe",
            SteamFolderName = "Total War Saga Troy",
            PackVersion = "PFH6",
            SchemaResource = "schema_troy.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Pharaoh = new GameInfo
        {
            Key = "pharaoh",
            Name = "Total War: Pharaoh",
            SteamAppId = "1937780",
            ExecutableName = "Pharaoh.exe",
            SteamFolderName = "Total War PHARAOH",
            PackVersion = "PFH5",
            SchemaResource = "schema_pharaoh.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo PharaohDynasties = new GameInfo
        {
            Key = "pharaohdynasties",
            Name = "Total War: Pharaoh Dynasties",
            SteamAppId = "2951630",
            ExecutableName = "Pharaoh.exe",
            SteamFolderName = "Total War PHARAOH DYNASTIES",
            PackVersion = "PFH5",
            SchemaResource = "schema_pharaoh_dynasties.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "movies.pack" },
        };

        public static readonly GameInfo Warhammer3 = new GameInfo
        {
            Key = "warhammer3",
            Name = "Total War: Warhammer III",
            SteamAppId = "1142710",
            ExecutableName = "Warhammer3.exe",
            SteamFolderName = "Total War WARHAMMER III",
            PackVersion = "PFH5",
            SchemaResource = "schema_warhammer_3.json.gz",
            KnownVanillaPacks = new[] { "boot.pack", "data.pack", "db.pack", "movies.pack" },
        };

        /// <summary>Every game we know, in the order the game list shows them (the order they came out).</summary>
        public static readonly IReadOnlyList<GameInfo> All = new[]
        {
            Shogun2, Rome2, Attila, Warhammer, Warhammer2, Thrones, ThreeKingdoms, Troy, Warhammer3, Pharaoh, PharaohDynasties,
        };

        /// <summary>Game by key. Unknown or empty keys give Rome II, which is where this launcher started.</summary>
        public static GameInfo Find(string key)
        {
            return All.FirstOrDefault(game => string.Equals(game.Key, key, StringComparison.OrdinalIgnoreCase)) ?? Rome2;
        }
    }
}
