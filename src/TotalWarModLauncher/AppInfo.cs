using System;
using System.Drawing;
using System.Windows.Forms;

namespace TotalWarModLauncher
{
    /// <summary>The name and the icon of the launcher, in one place.</summary>
    internal static class AppInfo
    {
        /// <summary>The name in window titles and messages. Never translated.</summary>
        public const string Name = "AlexGH91 Total War Mod Launcher";

        private static Icon icon;
        private static bool iconLoaded;

        /// <summary>
        /// Gives a window the icon of the exe (app.ico, set in the project file), so every window has the same one
        /// without a copy of it in each form.
        /// </summary>
        public static void ApplyIcon(Form form)
        {
            if (!iconLoaded)
            {
                iconLoaded = true;
                try
                {
                    icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
                catch (Exception)
                {
                    // No icon is not worth an error: the window keeps the default one.
                }
            }

            if (icon != null)
            {
                form.Icon = icon;
            }
        }
    }
}
