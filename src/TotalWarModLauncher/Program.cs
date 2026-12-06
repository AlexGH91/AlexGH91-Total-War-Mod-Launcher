using System;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Localization;
using TotalWarModLauncher.Core.Mods;

namespace TotalWarModLauncher
{
    internal static class Program
    {
        // Nothing fancy here, everything starts in MainForm.
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (sender, e) =>
                MessageBox.Show(Lang.T("Unexpected error: {0}", e.Exception.Message) + "\n\n" + e.Exception, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);

            // The language picked last time; the first time, Windows' language if there's a file for it.
            try
            {
                Lang.UseEmbedded(typeof(Program).Assembly);
                Lang.Set(new LauncherStorage().LoadLanguage());
            }
            catch (Exception)
            {
                // English it is: a language must never stop the launcher from starting.
            }

            Application.Run(new MainForm());
        }
    }
}
