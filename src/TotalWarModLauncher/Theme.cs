using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TotalWarModLauncher
{
    /// <summary>
    /// For the hand-drawn lists: their colours are plain properties (so you can change them in the designer),
    /// and they know how to swap them when the theme changes.
    /// </summary>
    public interface IThemedControl
    {
        void Recolor(Palette from, Palette to);
    }

    /// <summary>All the colours one theme needs.</summary>
    public sealed class Palette
    {
        public string Name { get; set; }
        public bool IsDark { get; set; }

        public Color Back { get; set; }
        public Color Surface { get; set; }
        public Color SurfaceAlt { get; set; }
        public Color Border { get; set; }
        public Color Hover { get; set; }
        public Color Selection { get; set; }
        public Color Text { get; set; }
        public Color SubText { get; set; }
        public Color Accent { get; set; }
        public Color AccentText { get; set; }
        public Color Primary { get; set; }
        public Color PrimaryText { get; set; }

        /// <summary>Play button: border, hover, pressed.</summary>
        public Color PrimaryBorder { get; set; }
        public Color PrimaryHover { get; set; }
        public Color PrimaryDown { get; set; }

        /// <summary>Link while you're clicking it.</summary>
        public Color AccentActive { get; set; }

        /// <summary>Zebra rows in the pack viewer tables.</summary>
        public Color GridAlternate { get; set; }

        /// <summary>"This mod wins" green.</summary>
        public Color Win { get; set; }

        /// <summary>"Something of this mod gets overwritten" orange.</summary>
        public Color Lose { get; set; }

        /// <summary>Red for "this is likely to crash the game".</summary>
        public Color Danger { get; set; }
    }

    /// <summary>
    /// Dark and light theme.
    ///
    /// Dark is what's in the designer: the colours are set right in the form properties, so Visual Studio shows the
    /// real thing and you can change anything from the Properties window.
    /// Light is done at runtime: <see cref="Apply(Control, Palette)"/> goes through the controls and swaps every dark
    /// theme colour for its light twin. If you picked a custom colour in the designer it won't match any theme colour,
    /// so it's left as you set it.
    /// </summary>
    public static class Theme
    {
        public static readonly Palette Dark = new Palette
        {
            Name = "Dark",
            IsDark = true,
            Back = Color.FromArgb(20, 22, 26),
            Surface = Color.FromArgb(29, 32, 37),
            SurfaceAlt = Color.FromArgb(38, 42, 48),
            Border = Color.FromArgb(52, 57, 65),
            Hover = Color.FromArgb(35, 39, 45),
            Selection = Color.FromArgb(45, 50, 58),
            Text = Color.FromArgb(232, 230, 227),
            SubText = Color.FromArgb(139, 144, 153),
            Accent = Color.FromArgb(224, 164, 58),
            AccentText = Color.FromArgb(27, 27, 27),
            Primary = Color.FromArgb(192, 57, 43),
            PrimaryText = Color.White,
            PrimaryBorder = Color.FromArgb(217, 99, 87),
            PrimaryHover = Color.FromArgb(210, 67, 52),
            PrimaryDown = Color.FromArgb(118, 35, 26),
            AccentActive = Color.FromArgb(232, 187, 106),
            GridAlternate = Color.FromArgb(33, 36, 42),
            Win = Color.FromArgb(98, 190, 120),
            Lose = Color.FromArgb(232, 170, 70),
            Danger = Color.FromArgb(240, 98, 88),
        };

        public static readonly Palette Light = new Palette
        {
            Name = "Light",
            IsDark = false,
            Back = Color.FromArgb(243, 244, 246),
            Surface = Color.White,
            SurfaceAlt = Color.FromArgb(236, 238, 241),
            Border = Color.FromArgb(213, 216, 221),
            Hover = Color.FromArgb(240, 242, 245),
            Selection = Color.FromArgb(226, 231, 238),
            Text = Color.FromArgb(31, 35, 40),
            SubText = Color.FromArgb(106, 113, 124),
            Accent = Color.FromArgb(183, 121, 31),
            AccentText = Color.White,
            Primary = Color.FromArgb(192, 57, 43),
            PrimaryText = Color.White,
            PrimaryBorder = Color.FromArgb(217, 99, 87),
            PrimaryHover = Color.FromArgb(210, 67, 52),
            PrimaryDown = Color.FromArgb(118, 35, 26),
            AccentActive = Color.FromArgb(223, 159, 65),
            GridAlternate = Color.FromArgb(248, 249, 250),
            Win = Color.FromArgb(36, 128, 70),
            Lose = Color.FromArgb(176, 104, 12),
            Danger = Color.FromArgb(196, 43, 28),
        };

        /// <summary>Whatever the forms look like in the designer (dark).</summary>
        public static Palette Designed { get { return Dark; } }

        public static Palette Current { get; private set; } = Dark;

        public static event EventHandler Changed;

        public static void SetCurrent(string name)
        {
            Palette palette = string.Equals(name, Light.Name, StringComparison.OrdinalIgnoreCase) ? Light : Dark;
            if (palette == Current)
            {
                return;
            }

            Current = palette;
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        // The palette "slots" we know how to swap. Backgrounds and text are kept apart on purpose: light theme uses
        // white both as a background and as button text, and we don't want one turning into the other.
        private static readonly Func<Palette, Color>[] BackRoles =
        {
            p => p.Back, p => p.Surface, p => p.SurfaceAlt, p => p.Border, p => p.Hover, p => p.Selection,
            p => p.Primary, p => p.PrimaryBorder, p => p.PrimaryHover, p => p.PrimaryDown, p => p.GridAlternate,
        };

        private static readonly Func<Palette, Color>[] ForeRoles =
        {
            p => p.Text, p => p.SubText, p => p.PrimaryText, p => p.Accent, p => p.AccentActive, p => p.Win, p => p.Lose, p => p.Danger,
        };

        /// <summary>Use this in a form constructor: goes from the designer look to the current theme.</summary>
        public static void Apply(Control control)
        {
            Apply(control, Designed);
        }

        /// <summary>
        /// Recolour a control and everything inside it, from the theme it has now ("from") to <see cref="Current"/>.
        /// </summary>
        public static void Apply(Control control, Palette from)
        {
            Palette to = Current;

            if (control is Form)
            {
                ApplyTitleBar((Form)control);
            }

            if (control.ContextMenuStrip != null)
            {
                ApplyMenu(control.ContextMenuStrip);
            }

            if (from != to)
            {
                Recolor(control, from, to);
            }

            foreach (Control child in control.Controls)
            {
                Apply(child, from);
            }
        }

        private static void Recolor(Control control, Palette from, Palette to)
        {
            // Leave transparent alone, and only write a colour back when it actually changes (otherwise we'd pin
            // inherited colours onto every child).
            if (control.BackColor != Color.Transparent)
            {
                Color back = Swap(control.BackColor, from, to, BackRoles);
                if (back != control.BackColor)
                {
                    control.BackColor = back;
                }
            }

            Color fore = Swap(control.ForeColor, from, to, ForeRoles);
            if (fore != control.ForeColor)
            {
                control.ForeColor = fore;
            }

            var buttonBase = control as ButtonBase;
            if (buttonBase != null && buttonBase.FlatStyle == FlatStyle.Flat)
            {
                FlatButtonAppearance flat = buttonBase.FlatAppearance;
                if (!flat.BorderColor.IsEmpty) flat.BorderColor = Swap(flat.BorderColor, from, to, BackRoles);
                if (!flat.MouseOverBackColor.IsEmpty) flat.MouseOverBackColor = Swap(flat.MouseOverBackColor, from, to, BackRoles);
                if (!flat.MouseDownBackColor.IsEmpty) flat.MouseDownBackColor = Swap(flat.MouseDownBackColor, from, to, BackRoles);
                if (!flat.CheckedBackColor.IsEmpty) flat.CheckedBackColor = Swap(flat.CheckedBackColor, from, to, BackRoles);
            }

            var link = control as LinkLabel;
            if (link != null)
            {
                link.LinkColor = Swap(link.LinkColor, from, to, ForeRoles);
                link.ActiveLinkColor = Swap(link.ActiveLinkColor, from, to, ForeRoles);
                link.VisitedLinkColor = Swap(link.VisitedLinkColor, from, to, ForeRoles);
            }

            var tree = control as TreeView;
            if (tree != null)
            {
                tree.LineColor = Swap(tree.LineColor, from, to, BackRoles);
            }

            var grid = control as DataGridView;
            if (grid != null)
            {
                grid.BackgroundColor = Swap(grid.BackgroundColor, from, to, BackRoles);
                grid.GridColor = Swap(grid.GridColor, from, to, BackRoles);
                Recolor(grid.DefaultCellStyle, from, to);
                Recolor(grid.AlternatingRowsDefaultCellStyle, from, to);
                Recolor(grid.ColumnHeadersDefaultCellStyle, from, to);
                Recolor(grid.RowHeadersDefaultCellStyle, from, to);
            }

            var themed = control as IThemedControl;
            if (themed != null)
            {
                themed.Recolor(from, to);
            }
        }

        private static void Recolor(DataGridViewCellStyle style, Palette from, Palette to)
        {
            if (!style.BackColor.IsEmpty) style.BackColor = Swap(style.BackColor, from, to, BackRoles);
            if (!style.SelectionBackColor.IsEmpty) style.SelectionBackColor = Swap(style.SelectionBackColor, from, to, BackRoles);
            if (!style.ForeColor.IsEmpty) style.ForeColor = Swap(style.ForeColor, from, to, ForeRoles);
            if (!style.SelectionForeColor.IsEmpty) style.SelectionForeColor = Swap(style.SelectionForeColor, from, to, ForeRoles);
        }

        /// <summary>
        /// If the colour is one of the given slots in "from", hand back the same slot in "to". Anything else
        /// (say a colour you picked yourself) comes back untouched.
        /// </summary>
        public static Color Swap(Color color, Palette from, Palette to, params Func<Palette, Color>[] roles)
        {
            int argb = color.ToArgb();
            foreach (Func<Palette, Color> role in roles)
            {
                if (role(from).ToArgb() == argb)
                {
                    return role(to);
                }
            }

            return color;
        }

        // ---- Menus and title bar ----

        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        /// <summary>Context menus can't really be styled from the designer, so they get a custom renderer here.</summary>
        public static void ApplyMenu(ToolStrip menu)
        {
            Palette p = Current;
            menu.Renderer = new MenuRenderer(p);
            menu.BackColor = p.Surface;
            menu.ForeColor = p.Text;
            foreach (ToolStripItem item in menu.Items)
            {
                item.ForeColor = p.Text;
            }
        }

        private sealed class MenuRenderer : ToolStripProfessionalRenderer
        {
            private readonly Palette p;

            public MenuRenderer(Palette palette) : base(new MenuColors(palette))
            {
                p = palette;
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                // The default grey for disabled items is unreadable on dark, use our sub text colour instead.
                e.TextColor = e.Item.Enabled ? p.Text : p.SubText;
                base.OnRenderItemText(e);
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            private readonly Palette p;

            public MenuColors(Palette palette)
            {
                p = palette;
                UseSystemColors = false;
            }

            public override Color ToolStripDropDownBackground { get { return p.Surface; } }
            public override Color ImageMarginGradientBegin { get { return p.Surface; } }
            public override Color ImageMarginGradientMiddle { get { return p.Surface; } }
            public override Color ImageMarginGradientEnd { get { return p.Surface; } }
            public override Color MenuBorder { get { return p.Border; } }
            public override Color MenuItemBorder { get { return p.Selection; } }
            public override Color MenuItemSelected { get { return p.Selection; } }
            public override Color MenuItemSelectedGradientBegin { get { return p.Selection; } }
            public override Color MenuItemSelectedGradientEnd { get { return p.Selection; } }
            public override Color SeparatorDark { get { return p.Border; } }
            public override Color SeparatorLight { get { return p.Surface; } }
        }

        /// <summary>Makes the Windows title bar match (dark/light). Needs Windows 10 1809 or newer.</summary>
        public static void ApplyTitleBar(Form form)
        {
            if (!form.IsHandleCreated)
            {
                form.HandleCreated -= Form_HandleCreated;
                form.HandleCreated += Form_HandleCreated;
                return;
            }

            try
            {
                int value = Current.IsDark ? 1 : 0;
                if (DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref value, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref value, sizeof(int));
                }
            }
            catch (Exception)
            {
                // Older Windows (or Mono): no big deal, the title bar just stays the default colour.
            }
        }

        private static void Form_HandleCreated(object sender, EventArgs e)
        {
            ApplyTitleBar((Form)sender);
        }

        // ---- Drawing helpers ----

        public static System.Drawing.Drawing2D.GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Blend two colours: 0 = all a, 1 = all b.</summary>
        public static Color Mix(Color a, Color b, float amount)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }
    }
}
