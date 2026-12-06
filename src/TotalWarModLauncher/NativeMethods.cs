using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TotalWarModLauncher
{
    internal static class NativeMethods
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// Sends files to the Recycle Bin instead of deleting them for good, so a wrong click can be undone.
        /// We already asked the user, so Windows doesn't ask again. Throws if a file can't be moved (game running?).
        /// </summary>
        public static void SendToRecycleBin(IEnumerable<string> paths)
        {
            foreach (string path in paths.Where(File.Exists))
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                    Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
                    Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
            }
        }

        /// <summary>SendMessage that never throws. These are all nice-to-haves, not worth crashing over.</summary>
        public static void TrySendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                SendMessage(hWnd, msg, wParam, lParam);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Grey hint text in an empty TextBox. .NET Framework doesn't have PlaceholderText, so it's this.</summary>
        public static void SetCueBanner(TextBox textBox, string text)
        {
            try
            {
                SendMessage(textBox.Handle, EM_SETCUEBANNER, new IntPtr(1), text);
            }
            catch (Exception)
            {
                // Not on Windows (Mono): no hint, no big deal.
            }
        }
    }
}
