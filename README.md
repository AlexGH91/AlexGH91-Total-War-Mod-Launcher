# AlexGH91 Total War Mod Launcher

<img src="docs/icon.png" width="96" alt="icon" align="right">

A mod launcher and conflict fixer for Total War games, by Alex. One exe, nothing to install.

![The mod list](docs/loadorder.jpg)

## Download

Get `TotalWarModLauncher.exe` from the [Releases](../../releases) page and run it. Needs Windows 10 or 11
(.NET Framework 4.8, already included). Put it wherever you like, not inside the game folder.

## What it does

- **Every game in one place**: pick the game at the top left. Each one keeps its own load order, presets and patches.
- **Load order**: mods from `/data` and from the Steam Workshop, with pictures and Workshop titles. Drag and drop,
  multi-select, search, activate or deactivate, rename, delete.
- **Presets**: save and load sets of mods with their order.
- **Conflicts**: every overwritten file, DB row and text, with the mod that wins and the two values side by side.
  Pictures, scripts and xml files open next to each other.
- **Fixes**: choose who wins and the launcher makes a compatibility patch pack for you, or fixes the conflict
  inside the mod itself. The original mods are never changed without a backup.
- **Mod check**: finds what usually crashes the game (outdated tables, missing references, missing required packs).
- **Pack viewer**: browse a pack, with DB tables and texts decoded.
- **Movie packs** can be turned into normal mods, so they can be ordered or switched off.
- Dark and light themes, five languages, backup and restore of the launcher's settings.

Keyboard: Space activate/deactivate, Alt+↑↓ move, Ctrl+A select all, Ctrl+F search, F5 refresh, Enter play.

## Games

| Game | Tested |
| --- | --- |
| Shogun 2, Rome II, Attila, Thrones of Britannia, Warhammer II, Three Kingdoms, Troy, Warhammer III, Pharaoh, Pharaoh Dynasties | yes |
| Warhammer | not yet (same pack format as Rome II and Attila) |

Not supported: Rome Remastered, Empire, Napoleon and the older games (they load mods in a different way).

Made for and tested with the **Steam** versions. Other versions should work too, but are not tested: the launcher
also looks for games installed by the Epic Games Launcher, lists the packs in the game's own `mods` folder (where
those versions keep their mods), and you can always select the game folder by hand in Settings. The Microsoft Store /
Game Pass versions are not supported.

## How conflicts work

The first mod in the list has the highest priority, but only for whole files:

| Conflict | Who wins |
| --- | --- |
| Two packs have the same file | The pack higher in the load order. Movie packs always come first. |
| Two packs have a row with the same key in the same DB table (or the same text key) | The table file whose name sorts first alphabetically, whatever the load order. |

Rows that are identical in both mods, and tables two mods share without touching the same rows, are not conflicts.
The **How conflicts work** button in the conflict window explains colours and fixes.

![Conflict details](docs/conflicts-compare.jpg)

![Two versions of a file side by side](docs/conflicts.jpg)

## Languages

English, Italian, Spanish, French and German are built in: pick one in the **Language** list at the bottom left, it
changes on the spot.

To add or change a language, use **Launcher files ▾ → Open languages folder**. It writes the language files into a
`Languages` folder next to the exe. Copy `en.json`, name the copy after your language (`pt.json`), translate the
right side of each line and set `_language` to the name to show:

```json
{
  "_language": "Italiano",
  "Play": "Gioca",
  "{0} mods found.": "{0} mod trovate."
}
```

Keep the `{0}` placeholders and the marks of the help page (`[g]`, `[/]`, `##`, `|`). Texts you leave out stay in
English.

## Where things are saved

Settings, presets, backups and the Workshop cache are in `%APPDATA%\TotalWarModLauncher`. In the game folder the
launcher only writes `mod_list.txt` (the list of active mods the game is started with), optionally `steam_appid.txt`,
and the patch packs you create in `/data`.

## Build

Visual Studio 2022 with the **.NET desktop development** workload. Open `TotalWarModLauncher.sln` and build.
The **Release** configuration gives the single file `src\TotalWarModLauncher\bin\Release\net48\TotalWarModLauncher.exe`.
Every window can be edited in the Windows Forms designer.

## Credits

- Pack, DB table and text formats follow [RPFM](https://github.com/Frodo45127/rpfm) by Ismael Gutiérrez González,
  and the table definitions are converted from the [RPFM schemas](https://github.com/Frodo45127/rpfm-schemas)
  (MIT License).
- The Zstandard reader is a C# port of the educational decoder of [zstd](https://github.com/facebook/zstd) (BSD
  License); the LZMA reader follows the LZMA SDK (public domain).

Details and licenses in `THIRD_PARTY_NOTICES.md`. Not affiliated with Creative Assembly or SEGA.
