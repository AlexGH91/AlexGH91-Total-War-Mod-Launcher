using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher.Controls
{
    /// <summary>One mod that clashes with the selected one.</summary>
    public sealed class ConflictRow
    {
        public string OtherId { get; set; }
        public string Name { get; set; }
        public string Detail { get; set; }
        public int Position { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public bool IsConflict { get; set; }
    }

    /// <summary>The conflicts list in the side panel. Hand-drawn like the mod list; colours under "Theme" in Properties.</summary>
    public class ConflictListBox : ListBox, IThemedControl
    {
        private float scale = 1f;

        [Category("Theme")]
        [Description("Background of the selected row.")]
        [DefaultValue(typeof(Color), "45, 50, 58")]
        public Color SelectionColor { get; set; }

        [Category("Theme")]
        [Description("Details line and mods that only share tables.")]
        [DefaultValue(typeof(Color), "139, 144, 153")]
        public Color SubTextColor { get; set; }

        [Category("Theme")]
        [Description("Badges with the items won.")]
        [DefaultValue(typeof(Color), "98, 190, 120")]
        public Color WinColor { get; set; }

        [Category("Theme")]
        [Description("Badges with the items lost.")]
        [DefaultValue(typeof(Color), "232, 170, 70")]
        public Color LoseColor { get; set; }

        [DefaultValue(46)]
        public int RowHeight { get; set; }

        public ConflictListBox()
        {
            SelectionColor = Theme.Dark.Selection;
            SubTextColor = Theme.Dark.SubText;
            WinColor = Theme.Dark.Win;
            LoseColor = Theme.Dark.Lose;
            RowHeight = 46;
            DrawMode = DrawMode.OwnerDrawFixed;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
            ItemHeight = RowHeight;
            DoubleBuffered = true;
        }

        public void SetRows(IEnumerable<ConflictRow> rows)
        {
            BeginUpdate();
            Items.Clear();
            foreach (ConflictRow row in rows)
            {
                Items.Add(row);
            }

            EndUpdate();
        }

        public ConflictRow SelectedRow
        {
            get { return SelectedItem as ConflictRow; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            using (Graphics g = CreateGraphics())
            {
                scale = g.DpiX / 96f;
            }

            ItemHeight = S(RowHeight);
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        private Palette Colors()
        {
            return new Palette
            {
                IsDark = BackColor.GetBrightness() < 0.5f,
                Text = ForeColor,
                Selection = SelectionColor,
                SubText = SubTextColor,
                Win = WinColor,
                Lose = LoseColor,
            };
        }

        public void Recolor(Palette from, Palette to)
        {
            SelectionColor = Theme.Swap(SelectionColor, from, to, palette => palette.Selection);
            SubTextColor = Theme.Swap(SubTextColor, from, to, palette => palette.SubText);
            WinColor = Theme.Swap(WinColor, from, to, palette => palette.Win);
            LoseColor = Theme.Swap(LoseColor, from, to, palette => palette.Lose);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Palette p = Colors();
            Graphics g = e.Graphics;
            Rectangle bounds = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            using (var back = new SolidBrush(BackColor))
            {
                g.FillRectangle(back, bounds);
            }

            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            var row = (ConflictRow)Items[e.Index];
            Rectangle card = Rectangle.Inflate(bounds, -S(2), -S(2));
            Color background = selected ? p.Selection : BackColor;

            if (selected)
            {
                using (GraphicsPath path = Theme.RoundedRect(card, S(6)))
                using (var brush = new SolidBrush(background))
                {
                    g.FillPath(brush, path);
                }
            }

            int right = card.Right - S(8);
            using (var small = new Font(Font.FontFamily, Font.Size * 0.85f))
            {
                if (row.IsConflict)
                {
                    right = DrawPill(g, Lang.T("loses {0}", row.Losses), row.Losses > 0 ? p.Lose : p.SubText, right, bounds, small, background, p);
                    right = DrawPill(g, Lang.T("wins {0}", row.Wins), row.Wins > 0 ? p.Win : p.SubText, right - S(4), bounds, small, background, p);
                }

                string name = (row.Position > 0 ? "#" + row.Position + "  " : string.Empty) + row.Name;
                var nameBounds = new Rectangle(card.Left + S(8), card.Top + S(4), right - card.Left - S(16), card.Height / 2 - S(2));
                var detailBounds = new Rectangle(card.Left + S(8), card.Top + card.Height / 2, right - card.Left - S(16), card.Height / 2 - S(4));

                using (var bold = new Font(Font, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, name, bold, nameBounds, row.IsConflict ? p.Text : p.SubText, TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }

                TextRenderer.DrawText(g, row.Detail, small, detailBounds, p.SubText, TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        private int DrawPill(Graphics g, string text, Color color, int right, Rectangle bounds, Font font, Color background, Palette p)
        {
            Size size = TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding);
            var pill = new Rectangle(right - size.Width - S(14), bounds.Top + (bounds.Height - size.Height - S(8)) / 2, size.Width + S(14), size.Height + S(8));
            using (GraphicsPath path = Theme.RoundedRect(pill, pill.Height / 2f))
            using (var fill = new SolidBrush(Theme.Mix(background, color, p.IsDark ? 0.16f : 0.12f)))
            {
                g.FillPath(fill, path);
            }

            TextRenderer.DrawText(g, text, font, pill, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return pill.Left;
        }
    }
}
