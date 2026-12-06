using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    /// <summary>
    /// Puts the texts of a window in the current language.
    ///
    /// The designer keeps everything in English: buttons, labels, menus, column headers and tooltips are written
    /// there as usual, and nothing has to be registered anywhere. After InitializeComponent a form calls
    /// <see cref="Attach"/>: we walk whatever the designer created, remember the English text of each thing and
    /// show its translation. When the language changes we do it again, live.
    ///
    /// Texts the code writes later (a status line, the name of the selected mod) aren't ours: if a text is no
    /// longer the one we put there, we leave it alone, and the form rewrites it in the "refresh" it gave us.
    /// </summary>
    internal static class UiText
    {
        // What the designer wrote, and what we showed for it last time.
        private sealed class Original
        {
            public string Text;
            public string ShownText;
            public string ToolTip;
            public string ShownToolTip;
        }

        private static readonly ConditionalWeakTable<object, Original> originals = new ConditionalWeakTable<object, Original>();

        /// <summary>
        /// Translates the form now and again whenever the language changes, until it's closed for good.
        /// "refresh" is for the texts the form builds in code.
        /// </summary>
        public static void Attach(Form form, Action refresh = null)
        {
            // Every window comes through here once, right after it's built: the place to give it the launcher's icon too.
            AppInfo.ApplyIcon(form);
            Apply(form);

            EventHandler changed = (sender, e) =>
            {
                if (form.IsDisposed)
                {
                    return;
                }

                Apply(form);
                if (refresh != null)
                {
                    refresh();
                }
            };

            Lang.Changed += changed;
            form.Disposed += (sender, e) => Lang.Changed -= changed;
        }

        /// <summary>One pass over the form: its controls, its context menus and its tooltips.</summary>
        public static void Apply(Form form)
        {
            var toolTips = new List<ToolTip>();
            foreach (FieldInfo field in form.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                object value = field.GetValue(form);
                var menu = value as ContextMenuStrip;
                if (menu != null)
                {
                    ApplyItems(menu.Items);
                }

                var toolTip = value as ToolTip;
                if (toolTip != null)
                {
                    toolTips.Add(toolTip);
                }
            }

            form.SuspendLayout();
            try
            {
                ApplyControl(form, toolTips);
            }
            finally
            {
                form.ResumeLayout(true);
            }
        }

        private static void ApplyControl(Control control, List<ToolTip> toolTips)
        {
            // What the user types or picks is never a text of ours.
            bool holdsUserText = control is TextBoxBase || control is ComboBox || control is UpDownBase || control is DataGridView || control is ListControl;
            if (!holdsUserText)
            {
                Original original = Remember(control, control.Text, null);
                if (original.Text.Length > 0 && control.Text == original.ShownText)
                {
                    original.ShownText = Lang.T(original.Text);
                    control.Text = original.ShownText;
                }
            }

            foreach (ToolTip toolTip in toolTips)
            {
                ApplyToolTip(toolTip, control);
            }

            var toolStrip = control as ToolStrip;
            if (toolStrip != null)
            {
                ApplyItems(toolStrip.Items);
            }

            var grid = control as DataGridView;
            if (grid != null)
            {
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    Original original = Remember(column, column.HeaderText, column.ToolTipText);
                    if (original.Text.Length > 0 && column.HeaderText == original.ShownText)
                    {
                        original.ShownText = Lang.T(original.Text);
                        column.HeaderText = original.ShownText;
                    }

                    if (original.ToolTip.Length > 0 && column.ToolTipText == original.ShownToolTip)
                    {
                        original.ShownToolTip = Lang.T(original.ToolTip);
                        column.ToolTipText = original.ShownToolTip;
                    }
                }
            }

            var list = control as ListView;
            if (list != null)
            {
                foreach (ColumnHeader column in list.Columns)
                {
                    Original original = Remember(column, column.Text, null);
                    if (original.Text.Length > 0 && column.Text == original.ShownText)
                    {
                        original.ShownText = Lang.T(original.Text);
                        column.Text = original.ShownText;
                    }
                }
            }

            foreach (Control child in control.Controls)
            {
                ApplyControl(child, toolTips);
            }

            if (control.Controls.Count > 0)
            {
                FitButtons(control);
            }
        }

        // How much wider than designed a button is right now, and how far we moved it to make room.
        private sealed class Fit
        {
            public int Extra;
            public int Shift;
        }

        private static readonly ConditionalWeakTable<Control, Fit> fits = new ConditionalWeakTable<Control, Fit>();

        /// <summary>
        /// "Close" fits where "Schließen" doesn't. Buttons, check boxes and radio buttons with a fixed size get as
        /// wide as their translated text needs, and the ones next to them on the same row move over. In English
        /// (or whenever the text fits) everything stays exactly where the designer put it.
        /// </summary>
        private static void FitButtons(Control parent)
        {
            List<ButtonBase> buttons = parent.Controls.OfType<ButtonBase>()
                .Where(button => !button.AutoSize && button.Dock != DockStyle.Fill && button.Dock != DockStyle.Top && button.Dock != DockStyle.Bottom)
                .ToList();
            if (buttons.Count == 0)
            {
                return;
            }

            // Where each one would be without our changes.
            var designed = new Dictionary<ButtonBase, Rectangle>();
            var wanted = new Dictionary<ButtonBase, int>();
            foreach (ButtonBase button in buttons)
            {
                Fit fit = fits.GetOrCreateValue(button);
                var bounds = new Rectangle(button.Left - fit.Shift, button.Top, button.Width - fit.Extra, button.Height);
                designed[button] = bounds;

                int room = button is Button ? 16 : 22;
                int needed = button.Text.Length == 0 ? 0 : TextRenderer.MeasureText(button.Text, button.Font).Width + room;
                wanted[button] = Math.Max(bounds.Width, needed);
            }

            // Docked to a side or inside a flow panel: the container places them, the width is all we set.
            bool flows = parent is FlowLayoutPanel || parent is TableLayoutPanel;
            foreach (ButtonBase button in buttons.Where(button => flows || button.Dock != DockStyle.None).ToList())
            {
                Place(button, designed[button].Left, wanted[button], designed[button]);
                buttons.Remove(button);
            }

            // The rest, row by row. Buttons anchored to the right grow to the left and push their left neighbours;
            // the others grow to the right and push the ones after them.
            foreach (IGrouping<int, ButtonBase> row in buttons.GroupBy(button => buttons.First(other => Math.Abs(designed[other].Top - designed[button].Top) < Math.Max(4, designed[other].Height / 2)).Top))
            {
                Func<ButtonBase, bool> growsLeft = button => (button.Anchor & AnchorStyles.Right) != 0 && (button.Anchor & AnchorStyles.Left) == 0;

                int moved = 0;
                List<ButtonBase> onTheRight = row.Where(growsLeft).OrderByDescending(button => designed[button].Right).ToList();
                foreach (ButtonBase button in onTheRight)
                {
                    int right = designed[button].Right - moved;
                    moved += wanted[button] - designed[button].Width;
                    Place(button, right - wanted[button], wanted[button], designed[button]);
                }

                // A box stretched across the row up to those buttons (the folder box next to "Browse…") gives up the room.
                if (onTheRight.Count > 0)
                {
                    Rectangle last = designed[onTheRight[onTheRight.Count - 1]];
                    foreach (Control sibling in parent.Controls)
                    {
                        bool stretched = (sibling.Anchor & AnchorStyles.Left) != 0 && (sibling.Anchor & AnchorStyles.Right) != 0 && sibling.Dock == DockStyle.None;
                        if (!stretched || sibling.Bottom <= last.Top || sibling.Top >= last.Bottom)
                        {
                            continue;
                        }

                        Fit fit = fits.GetOrCreateValue(sibling);
                        int designedWidth = sibling.Width - fit.Extra;
                        if (sibling.Left + designedWidth <= last.Left + 2 && sibling.Left + designedWidth > last.Left - 40)
                        {
                            fit.Extra = -moved;
                            sibling.Width = designedWidth - moved;
                        }
                    }
                }

                moved = 0;
                foreach (ButtonBase button in row.Where(button => !growsLeft(button)).OrderBy(button => designed[button].Left))
                {
                    // Stretched between both sides: its width follows the window, leave it.
                    if ((button.Anchor & AnchorStyles.Left) != 0 && (button.Anchor & AnchorStyles.Right) != 0)
                    {
                        continue;
                    }

                    Place(button, designed[button].Left + moved, wanted[button], designed[button]);
                    moved += wanted[button] - designed[button].Width;
                }
            }
        }

        private static void Place(Control button, int left, int width, Rectangle designed)
        {
            Fit fit = fits.GetOrCreateValue(button);
            fit.Shift = left - designed.Left;
            fit.Extra = width - designed.Width;
            if (button.Left != left || button.Width != width)
            {
                button.SetBounds(left, button.Top, width, button.Height);
            }
        }

        // A ToolTip component keeps one text per control; each (tooltip, control) pair gets its own memory.
        private static readonly ConditionalWeakTable<Control, Dictionary<ToolTip, Original>> toolTipTexts = new ConditionalWeakTable<Control, Dictionary<ToolTip, Original>>();

        private static void ApplyToolTip(ToolTip toolTip, Control control)
        {
            string current = toolTip.GetToolTip(control) ?? string.Empty;
            Dictionary<ToolTip, Original> perToolTip = toolTipTexts.GetOrCreateValue(control);
            Original original;
            if (!perToolTip.TryGetValue(toolTip, out original))
            {
                original = new Original { Text = current, ShownText = current };
                perToolTip[toolTip] = original;
            }

            if (original.Text.Length > 0 && current == original.ShownText)
            {
                original.ShownText = Lang.T(original.Text);
                toolTip.SetToolTip(control, original.ShownText);
            }
        }

        private static void ApplyItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                Original original = Remember(item, item.Text, item.ToolTipText);
                if (original.Text.Length > 0 && item.Text == original.ShownText)
                {
                    original.ShownText = Lang.T(original.Text);
                    item.Text = original.ShownText;
                }

                if (original.ToolTip.Length > 0 && item.ToolTipText == original.ShownToolTip)
                {
                    original.ShownToolTip = Lang.T(original.ToolTip);
                    item.ToolTipText = original.ShownToolTip;
                }

                var dropDown = item as ToolStripDropDownItem;
                if (dropDown != null)
                {
                    ApplyItems(dropDown.DropDownItems);
                }
            }
        }

        private static Original Remember(object target, string text, string toolTip)
        {
            Original original;
            if (!originals.TryGetValue(target, out original))
            {
                original = new Original { Text = text ?? string.Empty, ShownText = text ?? string.Empty, ToolTip = toolTip ?? string.Empty, ShownToolTip = toolTip ?? string.Empty };
                originals.Add(target, original);
            }

            return original;
        }
    }
}
