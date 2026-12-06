using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace TotalWarModLauncher
{
    /// <summary>
    /// "Read this" window with a bit of layout: headings, coloured words, two-column rows. Used for the conflicts
    /// legend. The page is written in a tiny markup so the text stays easy to edit:
    ///
    ///   # Title                 big heading
    ///   ## Section              section heading in the accent colour
    ///   plain line              body text (indented under its section)
    ///   - name | description    two columns, the name in bold
    ///   [g]..[/] [o]..[/] [x]..[/]   green (wins), orange (loses), grey words
    ///   [b]..[/] [a]..[/]            bold, accent
    /// </summary>
    public partial class HelpForm : Form
    {
        private static readonly Regex Tag = new Regex(@"\[(g|o|x|b|a|/)\]", RegexOptions.Compiled);

        public HelpForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            UiText.Attach(this);
        }

        public static void ShowPage(IWin32Window owner, string title, string markup)
        {
            using (var form = new HelpForm())
            {
                form.Text = title;
                form.Render(markup);
                form.ShowDialog(owner);
            }
        }

        private void Render(string markup)
        {
            Palette palette = Theme.Current;
            string family = txtHelp.Font.FontFamily.Name;
            float size = txtHelp.Font.Size;
            txtHelp.Clear();

            foreach (string raw in markup.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw;
                txtHelp.SelectionStart = txtHelp.TextLength;
                txtHelp.SelectionLength = 0;

                if (line.StartsWith("# ", StringComparison.Ordinal))
                {
                    Paragraph(0, 0, 0);
                    Append(line.Substring(2) + "\n", palette.Text, new Font(family, size + 6, FontStyle.Bold));
                }
                else if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    Paragraph(0, 0, 0);
                    Append("\n", palette.Text, new Font(family, size - 4));
                    Append(line.Substring(3) + "\n", palette.Accent, new Font(family, size + 2, FontStyle.Bold));
                }
                else if (line.StartsWith("- ", StringComparison.Ordinal) && line.Contains("|"))
                {
                    // Name on the left, description on the right; long descriptions wrap under themselves.
                    int bar = line.IndexOf('|');
                    Paragraph(18, 190, 208);
                    Inline(line.Substring(2, bar - 2).Trim(), palette.Text, new Font(family, size, FontStyle.Bold), palette);
                    Append("\t", palette.Text, txtHelp.Font);
                    Inline(line.Substring(bar + 1).Trim(), palette.Text, txtHelp.Font, palette);
                    Append("\n", palette.Text, txtHelp.Font);
                }
                else
                {
                    Paragraph(18, 0, 0);
                    Inline(line, palette.Text, txtHelp.Font, palette);
                    Append("\n", palette.Text, txtHelp.Font);
                }
            }

            txtHelp.Select(0, 0);
        }

        /// <summary>Left indent, how much further the wrapped lines go in, and the tab stop of the second column.</summary>
        private void Paragraph(int indent, int hanging, int tab)
        {
            txtHelp.SelectionIndent = indent;
            txtHelp.SelectionHangingIndent = hanging;
            txtHelp.SelectionTabs = tab > 0 ? new[] { tab } : new int[0];
        }

        /// <summary>Text with [g]..[/] style tags in it.</summary>
        private void Inline(string text, Color colour, Font font, Palette palette)
        {
            Color current = colour;
            Font currentFont = font;
            int at = 0;
            foreach (Match match in Tag.Matches(text))
            {
                Append(text.Substring(at, match.Index - at), current, currentFont);
                at = match.Index + match.Length;
                switch (match.Groups[1].Value)
                {
                    case "g": current = palette.Win; currentFont = new Font(font, FontStyle.Bold); break;
                    case "o": current = palette.Lose; currentFont = new Font(font, FontStyle.Bold); break;
                    case "x": current = palette.SubText; currentFont = new Font(font, FontStyle.Bold); break;
                    case "a": current = palette.Accent; currentFont = new Font(font, FontStyle.Bold); break;
                    case "b": currentFont = new Font(font, FontStyle.Bold); break;
                    default: current = colour; currentFont = font; break;
                }
            }

            Append(text.Substring(at), current, currentFont);
        }

        private void Append(string text, Color colour, Font font)
        {
            if (text.Length == 0)
            {
                return;
            }

            txtHelp.SelectionStart = txtHelp.TextLength;
            txtHelp.SelectionLength = 0;
            txtHelp.SelectionColor = colour;
            txtHelp.SelectionFont = font;
            txtHelp.AppendText(text);
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
