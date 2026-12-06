using System;
using System.IO;
using TotalWarModLauncher.Core.Packs;

namespace TotalWarModLauncher.Core.Mods
{
    /// <summary>
    /// Movie pack <-> mod pack.
    ///
    /// Movie packs in /data always load, and above every mod, so you can't reorder or switch them off (looking at you,
    /// Para Bellum). Turned into a mod pack they behave like any other mod. We only flip the type in the header, the
    /// content doesn't change, and the first time we keep a copy of the original in the backups folder.
    /// </summary>
    public static class PackTypeConverter
    {
        /// <summary>Flip the pack type (backing up the original first). Returns where the backup is.</summary>
        public static string Convert(string packPath, PackFileType newType, string backupFolder)
        {
            PackFile header = PackFile.ReadHeader(packPath);
            if (header.FileType != PackFileType.Mod && header.FileType != PackFileType.Movie)
            {
                throw new InvalidOperationException("Only mod and movie packs can be converted.");
            }

            if (header.FileType == newType)
            {
                return null;
            }

            Directory.CreateDirectory(backupFolder);
            string backup = Path.Combine(backupFolder, Path.GetFileName(packPath));
            if (!File.Exists(backup))
            {
                File.Copy(packPath, backup);
            }

            PackFile.SetFileType(packPath, newType);
            return backup;
        }
    }
}
