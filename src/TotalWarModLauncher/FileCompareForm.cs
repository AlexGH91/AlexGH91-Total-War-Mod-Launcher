using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Conflicts;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    /// <summary>
    /// Two versions of the same file next to each other: the one the game uses on the left, the ignored one on the
    /// right. Pictures (dds, png, jpg...) are shown as pictures, scripts and xml as text with the changed lines marked.
    /// </summary>
    public partial class FileCompareForm : Form
    {
        /// <summary>Past this we only show the start of a text file; nobody reads 5 MB of xml in a text box.</summary>
        private const int MaxTextLength = 2 * 1024 * 1024;

        /// <summary>Colouring lines one by one is slow in a RichTextBox, so stop marking after this many.</summary>
        private const int MaxMarkedLines = 3000;

        private static readonly string[] PictureExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff" };

        public FileCompareForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            UiText.Attach(this);
        }

        /// <summary>Fill both sides. Either array can be null when that pack doesn't have the file any more.</summary>
        public void ShowFiles(string path, string winnerName, byte[] winner, string loserName, byte[] loser)
        {
            Text = Lang.T("Compare") + "  —  " + path;
            lblPath.Text = path;

            string winnerText;
            string loserText;
            string winnerInfo = ShowSide(path, winner, picWinner, txtWinner, out winnerText);
            string loserInfo = ShowSide(path, loser, picLoser, txtLoser, out loserText);
            lblWinner.Text = Lang.T("WINNER (used by the game):") + "  " + winnerName + "   ·   " + winnerInfo;
            lblLoser.Text = Lang.T("LOSER (ignored):") + "  " + loserName + "   ·   " + loserInfo;

            bool identical = winner != null && loser != null && winner.Length == loser.Length && winner.SequenceEqual(loser);
            if (identical)
            {
                lblResult.Text = Lang.T("The two files are identical: this conflict changes nothing.");
            }
            else if (winnerText != null && loserText != null)
            {
                int onlyWinner = ShowText(txtWinner, path, winnerText, loserText, Theme.Current.Win);
                int onlyLoser = ShowText(txtLoser, path, loserText, winnerText, Theme.Current.Lose);
                lblResult.Text = Lang.T("{0} line(s) only in the winner, {1} line(s) only in the loser (marked).", onlyWinner, onlyLoser);
                return;
            }
            else
            {
                lblResult.Text = Lang.T("The two files are different.");
            }

            // Nothing to mark (identical, or only one side is text): still worth the colours.
            if (winnerText != null) ShowText(txtWinner, path, winnerText, null, Theme.Current.Win);
            if (loserText != null) ShowText(txtLoser, path, loserText, null, Theme.Current.Lose);
        }

        /// <summary>Show one file as a picture or as text. Returns the caption (size, format); text comes back for the line marking.</summary>
        private static string ShowSide(string path, byte[] data, PictureBox picture, RichTextBox box, out string text)
        {
            text = null;
            picture.Visible = false;
            box.Visible = true;
            if (data == null)
            {
                box.Text = Lang.T("(this pack doesn't have the file any more: press Refresh in the launcher)");
                return Lang.T("missing");
            }

            string size = Lang.T("{0} bytes", data.Length.ToString("N0"));
            string extension = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                Image image = null;
                string format = null;
                if (DdsImage.IsDds(data))
                {
                    DdsImage dds = DdsImage.Decode(data);
                    image = ToBitmap(dds);
                    format = dds.Format;
                }
                else if (PictureExtensions.Contains(extension))
                {
                    // The stream has to stay open as long as the image lives, so it's simply not disposed here.
                    image = Image.FromStream(new MemoryStream(data));
                    format = extension.TrimStart('.').ToUpperInvariant();
                }

                if (image != null)
                {
                    picture.Image = image;
                    picture.Visible = true;
                    box.Visible = false;
                    return image.Width + " x " + image.Height + "  " + format + "   ·   " + size;
                }
            }
            catch (Exception error)
            {
                box.Text = Lang.T("This picture can't be shown: {0}", error.Message);
                return size;
            }

            text = ConflictDetails.AsText(data);
            if (text == null)
            {
                box.Text = Lang.T("Binary file: nothing readable to show here.");
                return size;
            }

            text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            if (text.Length > MaxTextLength)
            {
                text = text.Substring(0, MaxTextLength) + "\n" + Lang.T("… (cut here, the file is longer)");
            }

            box.Text = text;
            return Lang.T("{0} lines", text.Count(character => character == '\n') + 1) + "   ·   " + size;
        }

        /// <summary>
        /// Put the text in the box with syntax colours (lua, xml), and a background on the lines the other file
        /// doesn't have at all. Returns how many such lines there are.
        /// </summary>
        private static int ShowText(RichTextBox box, string path, string text, string otherText, Color colour)
        {
            var marked = new HashSet<int>();
            int count = 0;
            if (otherText != null)
            {
                var otherLines = new HashSet<string>(otherText.Split('\n').Select(line => line.Trim()), StringComparer.Ordinal);
                string[] lines = text.Split('\n');
                for (int line = 0; line < lines.Length; line++)
                {
                    string trimmed = lines[line].Trim();
                    if (trimmed.Length > 0 && !otherLines.Contains(trimmed))
                    {
                        count++;
                        if (count <= MaxMarkedLines)
                        {
                            marked.Add(line);
                        }
                    }
                }
            }

            try
            {
                box.Rtf = CodeHighlighter.ToRtf(text, path, marked, Blend(colour, box.BackColor, 0.30), box.ForeColor, Theme.Current.IsDark, box.Font.Name, box.Font.Size);
                box.Select(0, 0);
            }
            catch (Exception)
            {
                // RTF went wrong on some odd character: plain text is still better than nothing.
                box.Text = text;
            }

            return count;
        }

        private static Color Blend(Color colour, Color into, double amount)
        {
            return Color.FromArgb(
                (int)(colour.R * amount + into.R * (1 - amount)),
                (int)(colour.G * amount + into.G * (1 - amount)),
                (int)(colour.B * amount + into.B * (1 - amount)));
        }

        private static Bitmap ToBitmap(DdsImage dds)
        {
            var bitmap = new Bitmap(dds.Width, dds.Height, PixelFormat.Format32bppArgb);
            BitmapData bits = bitmap.LockBits(new Rectangle(0, 0, dds.Width, dds.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < dds.Height; y++)
                {
                    Marshal.Copy(dds.Bgra, y * dds.Width * 4, IntPtr.Add(bits.Scan0, y * bits.Stride), dds.Width * 4);
                }
            }
            finally
            {
                bitmap.UnlockBits(bits);
            }

            return bitmap;
        }

        private void chkActualSize_CheckedChanged(object sender, EventArgs e)
        {
            // Zoom fits the picture in the window; actual size is handy for small icons that would get blurry.
            PictureBoxSizeMode mode = chkActualSize.Checked ? PictureBoxSizeMode.CenterImage : PictureBoxSizeMode.Zoom;
            picWinner.SizeMode = mode;
            picLoser.SizeMode = mode;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
