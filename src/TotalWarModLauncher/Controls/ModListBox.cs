using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace TotalWarModLauncher.Controls
{
    public enum BadgeKind
    {
        Neutral,
        Warning,
        Good,

        /// <summary>Red: something likely to crash the game.</summary>
        Danger,
    }

    /// <summary>Little pill on the right side of a row ("3 lost", "5 won").</summary>
    public sealed class Badge
    {
        public string Text { get; set; }
        public BadgeKind Kind { get; set; }

        public Badge(string text, BadgeKind kind)
        {
            Text = text;
            Kind = kind;
        }
    }

    /// <summary>One line of the list. Either a section header or a mod.</summary>
    public sealed class ModRow
    {
        // Only used by headers.
        public bool IsHeader { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public string Action { get; set; }

        // Only used by mods.
        public string Id { get; set; }
        public string PackPath { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public bool Checked { get; set; }
        public bool CanToggle { get; set; }

        /// <summary>Load order position, 1 = top priority. 0 when the mod is off.</summary>
        public int Position { get; set; }

        /// <summary>Can you drag it? Off mods and movie packs can't move.</summary>
        public bool Draggable { get; set; }

        public List<Badge> Badges { get; set; }
        public string ToolTip { get; set; }

        public ModRow()
        {
            Badges = new List<Badge>();
        }
    }

    /// <summary>
    /// The main mod list. Everything is drawn by hand (picture, name, where it comes from, conflict badges) because
    /// a plain ListBox can't do any of that. Handles the check boxes, multi-selection and drag and drop.
    /// Colours are in the "Theme" category of the Properties window.
    /// </summary>
    public class ModListBox : ListBox, IThemedControl
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int LB_SETANCHORINDEX = 0x019C;
        private const int LB_SETCARETINDEX = 0x019E;
        private const int DragThreshold = 6;

        private readonly ToolTip toolTip = new ToolTip { InitialDelay = 600, ReshowDelay = 200, AutoPopDelay = 20000 };
        private float scale = 1f;
        private int hoverIndex = -1;
        private string toolTipText;

        // Drag and drop bookkeeping.
        private Point dragStart;
        private List<string> dragIds;
        private bool dragging;
        private int dropIndex = -1;
        private bool dropAfter;

        // Clicking a mod that's already part of a multi-selection would normally drop the selection right away, which
        // makes dragging several mods impossible. So we wait for the mouse up: no drag happened -> select just that one.
        private int pendingClickIndex = -1;

        /// <summary>User clicked a check box (or pressed Space). Gets the ids to flip.</summary>
        public event Action<IList<string>> ToggleRequested;

        /// <summary>Mods were dropped somewhere: ids to move + the mod they go before (null = end of the load order).</summary>
        public event Action<IList<string>, string> MoveRequested;

        /// <summary>The link on the right of a section header ("Activate all" etc.) was clicked.</summary>
        public event Action<ModRow> HeaderActionClicked;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ModIcons Icons { get; set; }

        [Category("Theme")]
        [Description("Selected row bar, ticks, drop line and header links.")]
        [DefaultValue(typeof(Color), "224, 164, 58")]
        public Color AccentColor { get; set; }

        [Category("Theme")]
        [Description("Tick mark inside the check boxes.")]
        [DefaultValue(typeof(Color), "27, 27, 27")]
        public Color AccentTextColor { get; set; }

        [Category("Theme")]
        [Description("Background of the selected rows.")]
        [DefaultValue(typeof(Color), "45, 50, 58")]
        public Color SelectionColor { get; set; }

        [Category("Theme")]
        [Description("Background of the row under the mouse.")]
        [DefaultValue(typeof(Color), "35, 39, 45")]
        public Color HoverColor { get; set; }

        [Category("Theme")]
        [Description("Dots of the drag handle.")]
        [DefaultValue(typeof(Color), "52, 57, 65")]
        public Color HandleColor { get; set; }

        [Category("Theme")]
        [Description("Background of the placeholder picture (mods without a picture).")]
        [DefaultValue(typeof(Color), "38, 42, 48")]
        public Color PictureBackColor { get; set; }

        [Category("Theme")]
        [Description("Secondary text: location, size, position, header details.")]
        [DefaultValue(typeof(Color), "139, 144, 153")]
        public Color SubTextColor { get; set; }

        [Category("Theme")]
        [Description("Badges with the conflicts won.")]
        [DefaultValue(typeof(Color), "98, 190, 120")]
        public Color WinColor { get; set; }

        [Category("Theme")]
        [Description("Badges with the conflicts lost.")]
        [DefaultValue(typeof(Color), "232, 170, 70")]
        public Color LoseColor { get; set; }

        [Category("Theme")]
        [Description("Badges for mods that are likely to crash the game (Mod check).")]
        [DefaultValue(typeof(Color), "240, 98, 88")]
        public Color DangerColor { get; set; }

        [DefaultValue(52)]
        public int RowHeight { get; set; }

        [DefaultValue(34)]
        public int HeaderHeight { get; set; }

        public ModListBox()
        {
            AccentColor = Theme.Dark.Accent;
            AccentTextColor = Theme.Dark.AccentText;
            SelectionColor = Theme.Dark.Selection;
            HoverColor = Theme.Dark.Hover;
            HandleColor = Theme.Dark.Border;
            PictureBackColor = Theme.Dark.SurfaceAlt;
            SubTextColor = Theme.Dark.SubText;
            WinColor = Theme.Dark.Win;
            LoseColor = Theme.Dark.Lose;
            DangerColor = Theme.Dark.Danger;
            RowHeight = 52;
            HeaderHeight = 34;
            DrawMode = DrawMode.OwnerDrawVariable;
            SelectionMode = SelectionMode.MultiExtended;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
            DoubleBuffered = true;
        }

        /// <summary>What's on screen right now.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IEnumerable<ModRow> Rows
        {
            get { return Items.Cast<ModRow>(); }
        }

        /// <summary>Swap in new rows without losing the selection or jumping the scroll position.</summary>
        public void SetRows(IList<ModRow> rows, IEnumerable<string> select = null)
        {
            HashSet<string> selected = new HashSet<string>(select ?? SelectedIds(), StringComparer.OrdinalIgnoreCase);
            int top = TopIndex;

            BeginUpdate();
            Items.Clear();
            foreach (ModRow row in rows)
            {
                Items.Add(row);
            }

            for (int i = 0; i < Items.Count; i++)
            {
                var row = (ModRow)Items[i];
                if (!row.IsHeader && selected.Contains(row.Id))
                {
                    SetSelected(i, true);
                }
            }

            if (top < Items.Count)
            {
                TopIndex = top;
            }

            EndUpdate();
        }

        /// <summary>Just repaint, for when only badges/tooltips changed.</summary>
        public void RefreshRows()
        {
            Invalidate();
        }

        public List<string> SelectedIds()
        {
            return SelectedItems.Cast<ModRow>().Where(row => !row.IsHeader).Select(row => row.Id).ToList();
        }

        /// <summary>Top-most selected mod, or null.</summary>
        public ModRow FocusedRow()
        {
            return SelectedItems.Cast<ModRow>().FirstOrDefault(row => !row.IsHeader);
        }

        /// <summary>Ctrl+A. Headers are skipped, they can't be selected.</summary>
        public void SelectAllMods()
        {
            BeginUpdate();
            for (int i = 0; i < Items.Count; i++)
            {
                SetSelected(i, !((ModRow)Items[i]).IsHeader);
            }

            EndUpdate();
        }

        public void SelectMod(string id)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                var row = (ModRow)Items[i];
                if (!row.IsHeader && string.Equals(row.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    ClearSelected();
                    SetSelected(i, true);
                    return;
                }
            }
        }

        // ---- Drawing ----

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            using (Graphics g = CreateGraphics())
            {
                scale = g.DpiX / 96f;
            }
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        /// <summary>Packs our colour properties into a Palette so the drawing code stays short.</summary>
        private Palette Colors()
        {
            return new Palette
            {
                IsDark = BackColor.GetBrightness() < 0.5f,
                Text = ForeColor,
                Surface = BackColor,
                SurfaceAlt = PictureBackColor,
                Accent = AccentColor,
                AccentText = AccentTextColor,
                Selection = SelectionColor,
                Hover = HoverColor,
                Border = HandleColor,
                SubText = SubTextColor,
                Win = WinColor,
                Lose = LoseColor,
                Danger = DangerColor,
            };
        }

        public void Recolor(Palette from, Palette to)
        {
            AccentColor = Theme.Swap(AccentColor, from, to, palette => palette.Accent);
            AccentTextColor = Theme.Swap(AccentTextColor, from, to, palette => palette.AccentText);
            SelectionColor = Theme.Swap(SelectionColor, from, to, palette => palette.Selection);
            HoverColor = Theme.Swap(HoverColor, from, to, palette => palette.Hover);
            HandleColor = Theme.Swap(HandleColor, from, to, palette => palette.Border);
            PictureBackColor = Theme.Swap(PictureBackColor, from, to, palette => palette.SurfaceAlt);
            SubTextColor = Theme.Swap(SubTextColor, from, to, palette => palette.SubText);
            WinColor = Theme.Swap(WinColor, from, to, palette => palette.Win);
            LoseColor = Theme.Swap(LoseColor, from, to, palette => palette.Lose);
            DangerColor = Theme.Swap(DangerColor, from, to, palette => palette.Danger);
            Invalidate();
        }

        protected override void OnMeasureItem(MeasureItemEventArgs e)
        {
            base.OnMeasureItem(e);
            if (e.Index >= 0 && e.Index < Items.Count)
            {
                e.ItemHeight = S(((ModRow)Items[e.Index]).IsHeader ? HeaderHeight : RowHeight);
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Palette p = Colors();
            Graphics g = e.Graphics;
            Rectangle bounds = e.Bounds;

            using (var back = new SolidBrush(BackColor))
            {
                g.FillRectangle(back, bounds);
            }

            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            var row = (ModRow)Items[e.Index];

            if (row.IsHeader)
            {
                DrawHeader(g, bounds, row, p);
            }
            else
            {
                DrawMod(g, bounds, row, p, (e.State & DrawItemState.Selected) != 0, e.Index == hoverIndex);
            }

            if (dragging && e.Index == dropIndex)
            {
                int y = dropAfter ? bounds.Bottom - S(2) : bounds.Top;
                using (var pen = new Pen(p.Accent, S(2)))
                {
                    g.DrawLine(pen, bounds.Left + S(8), y, bounds.Right - S(8), y);
                }
            }
        }

        private void DrawHeader(Graphics g, Rectangle bounds, ModRow row, Palette p)
        {
            Rectangle text = new Rectangle(bounds.Left + S(10), bounds.Top + S(10), bounds.Width - S(20), bounds.Height - S(10));
            using (var bold = new Font(Font.FontFamily, Font.Size * 0.9f, FontStyle.Bold))
            {
                Size titleSize = TextRenderer.MeasureText(g, row.Title, bold, text.Size, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, row.Title, bold, text, p.Text, TextFormatFlags.NoPadding | TextFormatFlags.Left);

                if (!string.IsNullOrEmpty(row.Detail))
                {
                    var detail = new Rectangle(text.Left + titleSize.Width + S(8), text.Top, text.Width - titleSize.Width - S(8) - S(90), text.Height);
                    using (var small = new Font(Font.FontFamily, Font.Size * 0.9f))
                    {
                        TextRenderer.DrawText(g, row.Detail, small, detail, p.SubText, TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                    }
                }
            }

            if (!string.IsNullOrEmpty(row.Action))
            {
                using (var small = new Font(Font.FontFamily, Font.Size * 0.9f))
                {
                    TextRenderer.DrawText(g, row.Action, small, HeaderActionBounds(bounds), p.Accent, TextFormatFlags.NoPadding | TextFormatFlags.Right);
                }
            }
        }

        private void DrawMod(Graphics g, Rectangle bounds, ModRow row, Palette p, bool selected, bool hover)
        {
            Rectangle card = Rectangle.Inflate(bounds, -S(4), -S(2));
            Color back = selected ? p.Selection : hover ? p.Hover : BackColor;
            if (back != BackColor)
            {
                using (GraphicsPath path = Theme.RoundedRect(card, S(6)))
                using (var brush = new SolidBrush(back))
                {
                    g.FillPath(brush, path);
                }
            }

            if (selected)
            {
                using (var accent = new SolidBrush(p.Accent))
                {
                    g.FillRectangle(accent, card.Left, card.Top + S(6), S(3), card.Height - S(12));
                }
            }

            RowLayout layout = GetLayout(bounds);

            // The six dots on the left.
            if (row.Draggable)
            {
                using (var dot = new SolidBrush(p.Border))
                {
                    for (int y = 0; y < 3; y++)
                    {
                        for (int x = 0; x < 2; x++)
                        {
                            g.FillEllipse(dot, layout.Handle.Left + x * S(5), layout.Handle.Top + y * S(5), S(3), S(3));
                        }
                    }
                }
            }

            // Load order number.
            if (row.Position > 0)
            {
                TextRenderer.DrawText(g, row.Position.ToString(), Font, layout.Position, p.SubText, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            DrawCheckBox(g, layout.CheckBox, row.Checked, row.CanToggle, p);

            Image image = Icons != null && row.PackPath != null ? Icons.Thumbnail(row.PackPath) : null;
            ModIcons.Draw(g, image, layout.Picture, row.Name, p, S(5));

            // Badges go first (right aligned) so we know how much room is left for the name.
            int right = layout.Text.Right;
            using (var badgeFont = new Font(Font.FontFamily, Font.Size * 0.85f))
            {
                foreach (Badge badge in Enumerable.Reverse(row.Badges))
                {
                    Size size = TextRenderer.MeasureText(g, badge.Text, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
                    var pill = new Rectangle(right - size.Width - S(16), bounds.Top + (bounds.Height - size.Height - S(8)) / 2, size.Width + S(16), size.Height + S(8));
                    Color color = badge.Kind == BadgeKind.Warning ? p.Lose : badge.Kind == BadgeKind.Good ? p.Win : badge.Kind == BadgeKind.Danger ? p.Danger : p.SubText;
                    using (GraphicsPath path = Theme.RoundedRect(pill, pill.Height / 2f))
                    using (var fill = new SolidBrush(Theme.Mix(back, color, p.IsDark ? 0.16f : 0.12f)))
                    {
                        g.FillPath(fill, path);
                    }

                    TextRenderer.DrawText(g, badge.Text, badgeFont, pill, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    right = pill.Left - S(6);
                }

                var nameBounds = new Rectangle(layout.Text.Left, layout.Text.Top, right - layout.Text.Left - S(8), layout.Text.Height / 2);
                var subBounds = new Rectangle(layout.Text.Left, layout.Text.Top + layout.Text.Height / 2, right - layout.Text.Left - S(8), layout.Text.Height / 2);
                Color nameColor = row.Checked ? p.Text : Theme.Mix(p.Text, back, 0.25f);

                using (var bold = new Font(Font, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, row.Name, bold, nameBounds, nameColor, TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }

                TextRenderer.DrawText(g, row.Subtitle, badgeFont, subBounds, p.SubText, TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawCheckBox(Graphics g, Rectangle box, bool isChecked, bool enabled, Palette p)
        {
            using (GraphicsPath path = Theme.RoundedRect(box, S(4)))
            {
                if (isChecked)
                {
                    Color fill = enabled ? p.Accent : Theme.Mix(p.Accent, p.Surface, 0.5f);
                    using (var brush = new SolidBrush(fill))
                    {
                        g.FillPath(brush, path);
                    }

                    using (var pen = new Pen(p.AccentText, Math.Max(1.5f, S(2))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.Left + box.Width * 0.24f, box.Top + box.Height * 0.52f),
                            new PointF(box.Left + box.Width * 0.43f, box.Top + box.Height * 0.70f),
                            new PointF(box.Left + box.Width * 0.76f, box.Top + box.Height * 0.32f),
                        });
                    }
                }
                else
                {
                    using (var pen = new Pen(p.SubText, Math.Max(1f, S(1.5f))))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }

        private struct RowLayout
        {
            public Rectangle Handle;
            public Rectangle Position;
            public Rectangle CheckBox;
            public Rectangle Picture;
            public Rectangle Text;
        }

        private RowLayout GetLayout(Rectangle bounds)
        {
            int x = bounds.Left + S(12);
            int centerY = bounds.Top + bounds.Height / 2;
            var layout = new RowLayout();

            layout.Handle = new Rectangle(x, centerY - S(6), S(8), S(13));
            x += S(14);
            layout.Position = new Rectangle(x, bounds.Top, S(26), bounds.Height);
            x += S(34);
            layout.CheckBox = new Rectangle(x, centerY - S(9), S(18), S(18));
            x += S(30);
            int picture = bounds.Height - S(14);
            layout.Picture = new Rectangle(x, centerY - picture / 2, picture, picture);
            x += picture + S(12);
            layout.Text = new Rectangle(x, bounds.Top + S(6), bounds.Right - x - S(12), bounds.Height - S(12));
            return layout;
        }

        private Rectangle HeaderActionBounds(Rectangle bounds)
        {
            return new Rectangle(bounds.Right - S(130), bounds.Top + S(10), S(118), bounds.Height - S(10));
        }

        // ---- Mouse ----

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_LBUTTONDOWN:
                {
                    Point point = PointFromLParam(m.LParam);
                    int index = IndexFromPoint(point);
                    if (index >= 0 && index < Items.Count)
                    {
                        var row = (ModRow)Items[index];
                        Rectangle bounds = GetItemRectangle(index);

                        if (row.IsHeader)
                        {
                            // Headers aren't selectable, only their link does something.
                            if (!string.IsNullOrEmpty(row.Action) && HeaderActionBounds(bounds).Contains(point) && HeaderActionClicked != null)
                            {
                                HeaderActionClicked(row);
                            }

                            Focus();
                            return;
                        }

                        if (Rectangle.Inflate(GetLayout(bounds).CheckBox, S(5), S(8)).Contains(point))
                        {
                            List<string> ids = GetSelected(index) && SelectedItems.Count > 1 ? SelectedIds() : new List<string> { row.Id };
                            Focus();
                            if (ToggleRequested != null)
                            {
                                ToggleRequested(ids);
                            }

                            return;
                        }

                        // Might be the start of a drag. Grab the selection now, the ListBox will mess with it in a moment.
                        bool modifiers = (Control.ModifierKeys & (Keys.Control | Keys.Shift)) != 0;
                        dragStart = point;
                        dragIds = !row.Draggable
                            ? null
                            : GetSelected(index) && !modifiers
                                ? SelectedItems.Cast<ModRow>().Where(selected => selected.Draggable).Select(selected => selected.Id).ToList()
                                : new List<string> { row.Id };

                        // Ctrl/Shift clicks: let the ListBox do its normal thing.
                        if (!modifiers && GetSelected(index) && SelectedItems.Count > 1)
                        {
                            pendingClickIndex = index;
                            Focus();
                            Capture = true;
                            return;
                        }
                    }

                    break;
                }

                case WM_RBUTTONDOWN:
                {
                    // Right click on something already selected keeps the selection (so the menu acts on all of it).
                    Point point = PointFromLParam(m.LParam);
                    int index = IndexFromPoint(point);
                    Focus();
                    if (index >= 0 && index < Items.Count && GetItemRectangle(index).Contains(point))
                    {
                        var row = (ModRow)Items[index];
                        if (!row.IsHeader && !GetSelected(index))
                        {
                            SelectOnly(index);
                        }
                    }

                    break;
                }

                case WM_MOUSEMOVE:
                {
                    Point point = PointFromLParam(m.LParam);
                    if (dragIds != null && (Control.MouseButtons & MouseButtons.Left) != 0)
                    {
                        if (!dragging && (Math.Abs(point.X - dragStart.X) > S(DragThreshold) || Math.Abs(point.Y - dragStart.Y) > S(DragThreshold)))
                        {
                            dragging = true;
                            Cursor = Cursors.SizeNS;
                        }

                        if (dragging)
                        {
                            UpdateDrop(point);

                            // Swallow it, otherwise the ListBox extends the selection while we drag.
                            return;
                        }
                    }

                    break;
                }

                case WM_LBUTTONUP:
                {
                    if (pendingClickIndex >= 0)
                    {
                        int clicked = pendingClickIndex;
                        pendingClickIndex = -1;
                        Capture = false;
                        if (dragging)
                        {
                            List<string> movedIds = dragIds;
                            string target = DropTargetId();
                            EndDrag();
                            if (MoveRequested != null && movedIds != null && movedIds.Count > 0 && target != "\0")
                            {
                                MoveRequested(movedIds, target);
                            }
                        }
                        else
                        {
                            dragIds = null;
                            SelectOnly(clicked);
                        }

                        return;
                    }

                    if (dragging)
                    {
                        List<string> ids = dragIds;
                        string before = DropTargetId();
                        EndDrag();
                        base.WndProc(ref m);

                        if (MoveRequested != null && ids != null && before != "\0")
                        {
                            MoveRequested(ids, before);
                        }

                        return;
                    }

                    dragIds = null;
                    break;
                }
            }

            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = IndexFromPoint(e.Location);
            if (index != hoverIndex)
            {
                int old = hoverIndex;
                hoverIndex = index;
                InvalidateRow(old);
                InvalidateRow(index);

                string text = index >= 0 && index < Items.Count ? ((ModRow)Items[index]).ToolTip : null;
                if (text != toolTipText)
                {
                    toolTipText = text;
                    toolTip.SetToolTip(this, text ?? string.Empty);
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            int old = hoverIndex;
            hoverIndex = -1;
            InvalidateRow(old);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (dragging)
            {
                EndDrag();
            }

            if (pendingClickIndex >= 0)
            {
                pendingClickIndex = -1;
                Capture = false;
            }
        }

        private void UpdateDrop(Point point)
        {
            // Auto-scroll when dragging close to the top/bottom edge.
            if (point.Y < S(20) && TopIndex > 0)
            {
                TopIndex--;
            }
            else if (point.Y > ClientSize.Height - S(20) && TopIndex < Items.Count - 1)
            {
                TopIndex++;
            }

            int index = IndexFromPoint(new Point(S(20), Math.Max(0, Math.Min(point.Y, ClientSize.Height - 1))));
            bool after = false;
            if (index >= 0)
            {
                Rectangle bounds = GetItemRectangle(index);
                after = point.Y > bounds.Top + bounds.Height / 2;
            }

            if (index != dropIndex || after != dropAfter)
            {
                int old = dropIndex;
                dropIndex = index;
                dropAfter = after;
                InvalidateRow(old);
                InvalidateRow(index);
            }
        }

        /// <summary>Where the drop lands: id to insert before, null = end of the load order, "\0" = nowhere useful.</summary>
        private string DropTargetId()
        {
            if (dropIndex < 0 || dropIndex >= Items.Count)
            {
                return "\0";
            }

            // Insert before the first draggable row at/after the drop point. Movie packs don't count (pinned on top),
            // and hitting the "not active" header means "put it last".
            int start = dropAfter ? dropIndex + 1 : dropIndex;
            for (int i = start; i < Items.Count; i++)
            {
                var row = (ModRow)Items[i];
                if (row.IsHeader)
                {
                    if (i == 0)
                    {
                        continue;
                    }

                    return null;
                }

                if (row.Draggable)
                {
                    return row.Id;
                }
            }

            return null;
        }

        private void EndDrag()
        {
            dragging = false;
            dragIds = null;
            int old = dropIndex;
            dropIndex = -1;
            Cursor = Cursors.Default;
            InvalidateRow(old);
        }

        /// <summary>Select just this row. Also moves the Shift+click anchor here, or ranges start from the wrong place.</summary>
        private void SelectOnly(int index)
        {
            BeginUpdate();
            ClearSelected();
            SetSelected(index, true);
            EndUpdate();
            NativeMethods.TrySendMessage(Handle, LB_SETANCHORINDEX, (IntPtr)index, IntPtr.Zero);
            NativeMethods.TrySendMessage(Handle, LB_SETCARETINDEX, (IntPtr)index, IntPtr.Zero);
        }

        private void InvalidateRow(int index)
        {
            if (index >= 0 && index < Items.Count)
            {
                Invalidate(GetItemRectangle(index));
            }
        }

        private static Point PointFromLParam(IntPtr lParam)
        {
            int value = unchecked((int)lParam.ToInt64());
            return new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                toolTip.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
