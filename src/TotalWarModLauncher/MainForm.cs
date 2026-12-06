using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TotalWarModLauncher.Controls;
using TotalWarModLauncher.Core.Conflicts;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Diagnostics;
using TotalWarModLauncher.Core.Game;
using TotalWarModLauncher.Core.Mods;
using TotalWarModLauncher.Core.Workshop;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    public partial class MainForm : Form
    {
        // The first entry of the preset list, in the language in use.
        private static string NoPreset { get { return Lang.T("No preset"); } }

        private readonly LauncherStorage storage = new LauncherStorage();
        private readonly ModIcons icons = new ModIcons();
        private readonly WorkshopCache workshop;
        private Palette appliedTheme = Theme.Designed;

        // Last mod check. Thrown away when the active mods change, since it would be about a different setup.
        private DiagnosticsResult diagnostics;
        private bool checkingMods;
        private int workshopRefresh;
        private bool forceWorkshopRefresh;
        private LauncherSettings settings = new LauncherSettings();

        // The game we're managing right now. Everything per game (settings, presets, patches) follows it.
        private GameInfo game = GameInfo.Rome2;
        private readonly Dictionary<string, Image> gameIcons = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private GameInstall install;
        private ScanResult scan = new ScanResult();
        private ModList modList = new ModList();

        private ConflictAnalysis analysis;
        private CancellationTokenSource analysisCancellation;
        private int analysisVersion;
        private readonly System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer { Interval = 250 };
        private readonly System.Windows.Forms.Timer iconsTimer = new System.Windows.Forms.Timer { Interval = 100 };

        public MainForm()
        {
            InitializeComponent();

            listMods.Icons = icons;
            workshop = new WorkshopCache(Path.Combine(storage.RootPath, "workshop"));
            workshop.Load();
            icons.FallbackPath = WorkshopPicturePath;
            listMods.ToggleRequested += ToggleMods;
            listMods.MoveRequested += (ids, before) => { modList.MoveBefore(ids, before); OnModsChanged(false); };
            listMods.HeaderActionClicked += ListMods_HeaderActionClicked;

            // Thumbnails come in from worker threads. Repainting on every single one made the list flicker, so a short timer batches them.
            icons.Loaded += path =>
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(() => iconsTimer.Start()));
                }
            };
            iconsTimer.Tick += (sender, e) =>
            {
                iconsTimer.Stop();
                listMods.Invalidate();
                picMod.Invalidate();
            };

            searchTimer.Tick += (sender, e) =>
            {
                searchTimer.Stop();
                RefreshList();
            };

            NativeMethods.SetCueBanner(txtSearch, Lang.T("Search mods by name or Workshop number   (Ctrl+F)"));
            Theme.Apply(this);
            UiText.Attach(this, RefreshLanguage);
        }
        
        /// <summary>The language changed: rewrite the texts this form builds by itself (the designer's ones are already done).</summary>
        private void RefreshLanguage()
        {
            NativeMethods.SetCueBanner(txtSearch, Lang.T("Search mods by name or Workshop number   (Ctrl+F)"));
            SelectTheme();
            FillLanguages();
            cmbGame.Invalidate();
            if (settings == null || modList == null)
            {
                return;
            }
        
            ShowGameTexts();
            RefreshPresets(settings.LastProfile);
            RefreshList();
            UpdateSelectedMod();
            btnCheckMods.Text = diagnostics != null && diagnostics.Issues.Any(issue => issue.Severity == Severity.Error)
                ? Lang.T("Check mods ({0}!)", diagnostics.Issues.Count(issue => issue.Severity == Severity.Error)) : Lang.T("Check mods");
            SetStatus(Lang.T("Language: {0}", cmbLanguage.Text));
        }
        
        // "Dark" and "Light" in the language in use: the position in the list says which is which.
        private void SelectTheme()
        {
            cmbTheme.Items.Clear();
            cmbTheme.Items.Add(Lang.T("Dark"));
            cmbTheme.Items.Add(Lang.T("Light"));
            cmbTheme.SelectedIndex = Theme.Current == Theme.Light ? 1 : 0;
        }
        
        // Every *.json of the Languages folder, with the one in use selected.
        private void FillLanguages()
        {
            cmbLanguage.Items.Clear();
            foreach (LanguageInfo language in Lang.Available())
            {
                cmbLanguage.Items.Add(language);
                if (string.Equals(language.Code, Lang.Code, StringComparison.OrdinalIgnoreCase))
                {
                    cmbLanguage.SelectedItem = language;
                }
            }
        }
        
        private void cmbLanguage_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var language = cmbLanguage.SelectedItem as LanguageInfo;
            if (language == null || string.Equals(language.Code, Lang.Code, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        
            storage.SaveLanguage(language.Code);
            Lang.Set(language.Code);
        }
        
        // Whatever was added to the Languages folder while we were running shows up when the list opens.
        private void cmbLanguage_DropDown(object sender, EventArgs e)
        {
            FillLanguages();
        }
        
        private void ShowGameTexts()
        {
            btnPlay.Text = "▶  " + Lang.T("Play");
            toolTip.SetToolTip(btnPlay, Lang.T("Write mod_list.txt with the active mods and start {0} (Enter)", game.Name));
        }

        // ---- Loading ----

        private void MainForm_Shown(object sender, EventArgs e)
        {
            game = GameInfo.Find(storage.LoadLastGame());
            storage.SwitchGame(game.Key);
            settings = storage.LoadSettings();
            Theme.SetCurrent(settings.Theme);
            ApplyTheme();
            SelectTheme();
            FillLanguages();

            FillGames();
            LoadGame();
            listMods.Focus();
        }

        // ---- Games ----

        /// <summary>One line of the game list.</summary>
        private sealed class GameChoice
        {
            public GameInfo Game;

            /// <summary>Where the game is installed, null when we can't find it.</summary>
            public string Path;

            public override string ToString()
            {
                return Game.Name;
            }
        }

        /// <summary>Fill the game list: every game we support, with where it's installed (saved folder first, then Steam).</summary>
        private void FillGames()
        {
            cmbGame.BeginUpdate();
            cmbGame.Items.Clear();
            foreach (GameInfo info in GameInfo.All)
            {
                string saved = info == game ? settings.GamePath : storage.SavedGamePath(info.Key);
                string path = GameInstall.IsValid(saved, info) ? saved : GameInstall.Detect(info);
                cmbGame.Items.Add(new GameChoice { Game = info, Path = path });
            }

            cmbGame.EndUpdate();
            SelectCurrentGame();
        }

        private void SelectCurrentGame()
        {
            foreach (GameChoice choice in cmbGame.Items)
            {
                if (choice.Game == game)
                {
                    cmbGame.SelectedItem = choice;
                }
            }
        }

        /// <summary>The icon of the game's own exe, so the list looks like the games without us shipping their artwork.</summary>
        private Image GameIcon(GameChoice choice)
        {
            Image image;
            if (gameIcons.TryGetValue(choice.Game.Key, out image))
            {
                return image;
            }

            image = null;
            try
            {
                string exe = choice.Path == null ? null : Path.Combine(choice.Path, choice.Game.ExecutableName);
                if (exe != null && File.Exists(exe))
                {
                    using (Icon icon = Icon.ExtractAssociatedIcon(exe))
                    {
                        image = icon != null ? icon.ToBitmap() : null;
                    }
                }
            }
            catch (Exception)
            {
                // No icon then, the name is enough.
            }

            gameIcons[choice.Game.Key] = image;
            return image;
        }

        private void cmbGame_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }

            var choice = (GameChoice)cmbGame.Items[e.Index];
            Palette palette = Theme.Current;
            bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var back = new SolidBrush(selected ? palette.Selection : palette.SurfaceAlt))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }

            int size = Math.Min(e.Bounds.Height - 2, 20);
            Image image = GameIcon(choice);
            if (image != null)
            {
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(image, e.Bounds.Left + 3, e.Bounds.Top + (e.Bounds.Height - size) / 2, size, size);
            }

            string text = choice.Game.Name + (choice.Path == null ? "   " + Lang.T("(not installed)") : string.Empty);
            var area = new Rectangle(e.Bounds.Left + size + 9, e.Bounds.Top, e.Bounds.Width - size - 9, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font, area, choice.Path == null ? palette.SubText : palette.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void cmbGame_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var choice = cmbGame.SelectedItem as GameChoice;
            if (choice == null || choice.Game == game)
            {
                return;
            }

            if (checkingMods)
            {
                SetStatus(Lang.T("Wait for the mod check to finish before changing game."));
                SelectCurrentGame();
                return;
            }

            SwitchGame(choice.Game);
        }

        /// <summary>
        /// Put the current game away (its load order is saved) and bring up another one with its own settings, load order,
        /// presets and patches. Theme and "close on launch" are yours, not the game's, so they carry over.
        /// </summary>
        private void SwitchGame(GameInfo newGame)
        {
            SaveState();
            if (analysisCancellation != null)
            {
                analysisCancellation.Cancel();
            }

            analysis = null;
            diagnostics = null;
            patchingModId = null;

            LauncherSettings previous = settings;
            game = newGame;
            storage.SwitchGame(game.Key);
            storage.SaveLastGame(game.Key);
            settings = storage.LoadSettings();
            settings.Theme = previous.Theme;
            settings.CloseOnLaunch = previous.CloseOnLaunch;

            LoadGame();
            FillGames();
        }

        /// <summary>Find the current game's folder (ask if Steam doesn't know) and show its mods and presets.</summary>
        private void LoadGame()
        {
            if (!GameInstall.IsValid(settings.GamePath, game))
            {
                string detected = GameInstall.Detect(game);
                if (detected != null)
                {
                    settings.GamePath = detected;
                    storage.SaveSettings(settings);
                }
                else
                {
                    MessageBox.Show(this, Lang.T("{0} was not found automatically. Please select the game folder (the one with {1}).", game.Name, game.ExecutableName), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    OpenSettings();
                }
            }

            ReloadMods();
            RefreshPresets(settings.LastProfile);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (analysisCancellation != null)
            {
                analysisCancellation.Cancel();
            }

            SaveState();
        }

        /// <summary>Rescan data + Workshop and rebuild the list. The saved order survives.</summary>
        private void ReloadMods()
        {
            icons.Clear();

            Text = AppInfo.Name + "  ·  " + game.Name;
            ShowGameTexts();

            if (!GameInstall.IsValid(settings.GamePath, game))
            {
                if (analysisCancellation != null)
                {
                    analysisCancellation.Cancel();
                }

                install = null;
                analysis = null;
                scan = new ScanResult();
                modList = new ModList();
                RefreshList();
                SetStatus(Lang.T("{0}: game folder not set. Open Settings to select it.", game.Name));
                return;
            }

            install = new GameInstall(settings.GamePath, game);
            Text = AppInfo.Name + "  ·  " + game.Name + "  ·  " + install.GamePath;

            try
            {
                Cursor = Cursors.WaitCursor;
                scan = ModScanner.Scan(install);
                modList = ModList.Build(scan.Mods, settings.Mods);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            RefreshList();
            StartAnalysis();

            var status = new List<string> { Lang.T("{0} mods found.", scan.Mods.Count) };
            if (modList.MissingMods.Count > 0)
            {
                status.Add(Lang.T("Missing: {0}.", string.Join(", ", modList.MissingMods)));
            }

            if (scan.Warnings.Count > 0)
            {
                status.Add(Lang.T("{0} warning(s): {1}", scan.Warnings.Count, string.Join(" ", scan.Warnings)));
            }

            SetStatus(string.Join(" ", status));
            SaveState();
            RefreshWorkshop(forceWorkshopRefresh);
            forceWorkshopRefresh = false;
        }

        private void SaveState()
        {
            settings.Mods = modList.ToStates();
            try
            {
                storage.SaveSettings(settings);
            }
            catch (Exception error)
            {
                SetStatus(Lang.T("Could not save settings: {0}", error.Message));
            }
        }

        // ---- Mod list ----

        /// <summary>Two sections: the load order (active mods, top = highest priority) and everything else, A to Z.</summary>
        private void RefreshList(IEnumerable<string> select = null)
        {
            string search = txtSearch.Text.Trim();
            Func<ModItem, bool> matches = item => search.Length == 0
                || item.Id.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || DisplayName(item.Entry).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || (item.Entry.WorkshopId != null && item.Entry.WorkshopId.Contains(search));

            List<ModItem> ticked = modList.EnabledItems.ToList();
            List<ModItem> notTicked = modList.Items.Where(item => !item.Enabled).OrderBy(item => DisplayName(item.Entry), StringComparer.CurrentCultureIgnoreCase).ToList();
            Dictionary<string, int> positions = modList.EnabledPositions();
            List<string> order = LoadOrder();

            var rows = new List<ModRow>();
            if (!rbNotActive.Checked)
            {
                rows.Add(new ModRow
                {
                    IsHeader = true,
                    Title = Lang.T("LOAD ORDER"),
                    Detail = "·  " + Lang.T("{0} active  ·  upper mods win when two change the same file  ·  Ctrl/Shift+click for several  ·  drag or Alt+↑↓", ticked.Count),
                    Action = ticked.Any(item => item.Entry.CanBeToggled) ? Lang.T("Deactivate all") : null,
                });

                rows.AddRange(ticked.Where(matches).Select(item => BuildRow(item, positions, order)));
            }

            if (!rbActive.Checked)
            {
                rows.Add(new ModRow
                {
                    IsHeader = true,
                    Title = Lang.T("NOT ACTIVE"),
                    Detail = "·  " + notTicked.Count + "  ·  " + Lang.T("A to Z"),
                    Action = notTicked.Count > 0 ? Lang.T("Activate all") : null,
                });

                rows.AddRange(notTicked.Where(matches).Select(item => BuildRow(item, positions, order)));
            }

            listMods.SetRows(rows, select);
            lblCounts.Text = Lang.T("{0} mods  ·  {1} active  ·  {2} not active", modList.Items.Count, ticked.Count, notTicked.Count);
            UpdateSelectedMod();
        }

        private ModRow BuildRow(ModItem item, Dictionary<string, int> positions, List<string> order)
        {
            ModEntry entry = item.Entry;
            int position;
            positions.TryGetValue(item.Id, out position);

            var row = new ModRow
            {
                Id = item.Id,
                PackPath = entry.PackPath,
                Name = DisplayName(entry),
                Subtitle = IsPatch(item.Id)
                    ? entry.Id + "  ·  " + Lang.T("compatibility patch made by this launcher") + "  ·  " + FormatSize(entry.Size) + "  ·  " + Lang.T("keep it above the mods it fixes")
                    : entry.Id + "  ·  " + SourceText(entry) + "  ·  " + FormatSize(entry.Size)
                            + (entry.IsMovie ? "  ·  " + Lang.T("movie pack, always loaded with top priority") : string.Empty),
                Checked = item.Enabled,
                CanToggle = entry.CanBeToggled,
                Position = item.Enabled ? position : 0,
                Draggable = item.Enabled && !entry.IsMovie,
            };

            if (!item.Enabled)
            {
                row.ToolTip = entry.PackPath;
                return row;
            }

            // Mod check results go first: a crash risk matters more than who wins a row.
            string health = null;
            if (diagnostics != null)
            {
                List<ModIssue> issues = diagnostics.For(item.Id).Where(issue => issue.Severity != Severity.Info).ToList();
                int crashes = issues.Count(issue => issue.Severity == Severity.Error);
                if (issues.Count > 0)
                {
                    row.Badges.Add(new Badge("⚠ " + (crashes > 0 ? Lang.T("{0} crash risk(s)", crashes) : Lang.T("{0} issue(s)", issues.Count)),
                        crashes > 0 ? BadgeKind.Danger : BadgeKind.Warning));
                    health = Lang.T("Mod check:") + " " + string.Join("\n", issues.Take(6).Select(issue => "• " + issue.Title)) + (issues.Count > 6 ? "\n…" : string.Empty) + "\n\n";
                }
            }

            if (analysis == null)
            {
                row.Badges.Add(new Badge(Lang.T("checking…"), BadgeKind.Neutral));
                row.ToolTip = Lang.T("Checking conflicts…");
                return row;
            }

            List<ConflictSummary> conflicts = analysis.Summaries(item.Id, order).Where(summary => summary.IsConflict).ToList();
            if (conflicts.Count == 0)
            {
                row.ToolTip = health + Lang.T("No conflicts with the other active mods.");
                return row;
            }

            // Just two numbers on the row: how much of this mod gets overwritten, and how much of other mods it overwrites.
            int losses = conflicts.Sum(summary => summary.Losses);
            int wins = conflicts.Sum(summary => summary.Wins);
            row.Badges.Add(new Badge(Lang.T("{0} lost", losses), losses > 0 ? BadgeKind.Warning : BadgeKind.Neutral));
            row.Badges.Add(new Badge(Lang.T("{0} won", wins), wins > 0 ? BadgeKind.Good : BadgeKind.Neutral));

            row.ToolTip = health + Lang.T("Conflicts with {0} mod(s):", conflicts.Count) + "\n" + string.Join("\n", conflicts.Select(summary =>
                    "#" + PositionOf(summary.OtherId, positions) + " " + summary.OtherId + ": " + Lang.T("{0} files, {1} DB rows, {2} loc keys  (wins {3}, loses {4})", summary.Files, summary.DbRows, summary.LocKeys, summary.Wins, summary.Losses)))
                    + "\n\n" + Lang.T("Double-click for every detail.");
            return row;
        }

        private static int PositionOf(string id, Dictionary<string, int> positions)
        {
            int position;
            return positions.TryGetValue(id, out position) ? position : 0;
        }

        private void listMods_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateSelectedMod();
        }

        private void listMods_DoubleClick(object sender, EventArgs e)
        {
            ShowConflictDetails(null);
        }

        private void listMods_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A)
            {
                listMods.SelectAllMods();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                DeleteSelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                RenameSelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space)
            {
                ToggleMods(listMods.SelectedIds());
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.Alt && e.KeyCode == Keys.Up)
            {
                MoveSelected(-1);
                e.Handled = true;
            }
            else if (e.Alt && e.KeyCode == Keys.Down)
            {
                MoveSelected(1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                btnPlay.PerformClick();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F)
            {
                txtSearch.Focus();
                txtSearch.SelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                btnRefresh.PerformClick();
                e.Handled = true;
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                txtSearch.Clear();
                listMods.Focus();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter)
            {
                listMods.Focus();
                e.SuppressKeyPress = true;
            }
        }

        private void filter_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked)
            {
                RefreshList();
            }
        }

        private void ListMods_HeaderActionClicked(ModRow header)
        {
            if (header.Title == Lang.T("LOAD ORDER"))
            {
                foreach (ModItem item in modList.Items)
                {
                    modList.SetEnabled(item.Id, false);
                }
            }
            else
            {
                modList.EnableAtEnd(modList.Items.Where(item => !item.Enabled).OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase).Select(item => item.Id).ToList());
            }

            OnModsChanged(true);
        }

        private void ToggleMods(IList<string> ids)
        {
            List<ModItem> items = ids.Select(id => modList.Find(id)).Where(item => item != null && item.Entry.CanBeToggled).ToList();
            if (items.Count == 0)
            {
                return;
            }

            // Mixed selection? Turn them all on (they go to the bottom of the load order). Otherwise turn them all off.
            if (items.Any(item => !item.Enabled))
            {
                modList.EnableAtEnd(items.Where(item => !item.Enabled).Select(item => item.Id).ToList());
            }
            else
            {
                foreach (ModItem item in items)
                {
                    modList.SetEnabled(item.Id, false);
                }
            }

            OnModsChanged(true, ids);
        }

        private void btnSort_Click(object sender, EventArgs e)
        {
            modList.SortAlphabetically();
            OnModsChanged(false);
        }

        private void btnMoveUp_Click(object sender, EventArgs e) { MoveSelected(-1); }
        private void btnMoveDown_Click(object sender, EventArgs e) { MoveSelected(1); }

        /// <summary>Selected mods that can actually move: active ones, but not movie packs (those are pinned on top).</summary>
        private List<string> SelectedMovableIds()
        {
            return listMods.SelectedIds().Where(id =>
            {
                ModItem item = modList.Find(id);
                return item != null && item.Enabled && !item.Entry.IsMovie;
            }).ToList();
        }

        private void MoveSelected(int offset)
        {
            // One step each, so if you picked #2 and #5 they stay apart instead of getting glued together.
            List<string> ids = SelectedMovableIds();
            if (ids.Count == 0 || !modList.MoveStep(ids, offset < 0))
            {
                return;
            }

            OnModsChanged(false, listMods.SelectedIds());
        }

        private void MoveSelectedToEdge(bool top)
        {
            List<string> ids = SelectedMovableIds();
            if (ids.Count == 0)
            {
                return;
            }

            // Top = right before the first active mod we're not moving. Bottom = after the last active one.
            string before = top
                ? modList.EnabledItems.Where(item => !item.Entry.IsMovie).Select(item => item.Id).FirstOrDefault(id => !ids.Contains(id, StringComparer.OrdinalIgnoreCase))
                : null;
            if (top && before == null)
            {
                return;
            }

            modList.MoveBefore(ids, before);
            OnModsChanged(false, listMods.SelectedIds());
        }

        /// <summary>Activate or deactivate the whole selection. Newly activated mods land at the bottom of the load order.</summary>
        private void SetSelectedTicked(bool ticked)
        {
            List<string> selected = listMods.SelectedIds();
            List<ModItem> items = selected.Select(id => modList.Find(id)).Where(item => item != null && item.Entry.CanBeToggled && item.Enabled != ticked).ToList();
            if (items.Count == 0)
            {
                return;
            }

            if (ticked)
            {
                modList.EnableAtEnd(items.Select(item => item.Id).ToList());
            }
            else
            {
                foreach (ModItem item in items)
                {
                    modList.SetEnabled(item.Id, false);
                }
            }

            OnModsChanged(true, selected);
        }

        private void contextMods_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            List<ModItem> items = listMods.SelectedIds().Select(id => modList.Find(id)).Where(item => item != null).ToList();
            if (items.Count == 0)
            {
                e.Cancel = true;
                return;
            }

            int toTick = items.Count(item => item.Entry.CanBeToggled && !item.Enabled);
            int toUntick = items.Count(item => item.Entry.CanBeToggled && item.Enabled);
            int movable = items.Count(item => item.Enabled && !item.Entry.IsMovie);

            menuActivate.Text = toTick > 1 ? Lang.T("Activate {0} mods", toTick) : Lang.T("Activate");
            menuDeactivate.Text = toUntick > 1 ? Lang.T("Deactivate {0} mods", toUntick) : Lang.T("Deactivate");
            menuActivate.Enabled = toTick > 0;
            menuDeactivate.Enabled = toUntick > 0;
            int deletable = items.Count(item => ModRemover.CanDelete(item.Entry));
            int fromWorkshop = items.Count(item => item.Entry.Source == ModSource.Workshop);
            menuDelete.Enabled = deletable > 0;
            menuDelete.Text = deletable > 1 ? Lang.T("Delete {0} mods...", deletable) : Lang.T("Delete...");
            menuConflicts.Enabled = items.Count == 1 && items[0].Enabled && analysis != null;
            menuOpenWorkshop.Visible = fromWorkshop > 0;
            menuOpenWorkshop.Text = fromWorkshop > 1 ? Lang.T("Open {0} mods in Steam Workshop", fromWorkshop) : Lang.T("Open in Steam Workshop");

            ModItem single = items.Count == 1 ? items[0] : null;
            menuRename.Enabled = single != null && single.Entry.Source == ModSource.Data;
            menuRename.Text = single != null && single.Entry.Source == ModSource.Workshop ? Lang.T("Rename...  (Workshop mods are managed by Steam)") : Lang.T("Rename...");
            menuMoveTop.Enabled = movable > 0;
            menuMoveUp.Enabled = movable > 0;
            menuMoveDown.Enabled = movable > 0;
            menuMoveBottom.Enabled = movable > 0;
        }

        private void menuActivate_Click(object sender, EventArgs e) { SetSelectedTicked(true); }
        private void menuDeactivate_Click(object sender, EventArgs e) { SetSelectedTicked(false); }
        private void menuMoveTop_Click(object sender, EventArgs e) { MoveSelectedToEdge(true); }
        private void menuMoveBottom_Click(object sender, EventArgs e) { MoveSelectedToEdge(false); }
        private void menuSelectAll_Click(object sender, EventArgs e) { listMods.SelectAllMods(); }
        private void menuRename_Click(object sender, EventArgs e) { RenameSelected(); }
        private void menuDelete_Click(object sender, EventArgs e) { DeleteSelected(); }
        private void menuConflicts_Click(object sender, EventArgs e) { ShowConflictDetails(null); }

        /// <summary>Workshop page of every selected Workshop mod: in the Steam client, or in the browser with Ctrl held.</summary>
        private void menuOpenWorkshop_Click(object sender, EventArgs e)
        {
            bool browser = (ModifierKeys & Keys.Control) != 0;
            foreach (ModItem item in listMods.SelectedIds().Select(id => modList.Find(id))
                .Where(item => item != null && item.Entry.Source == ModSource.Workshop && item.Entry.WorkshopId != null).Take(10))
            {
                OpenWorkshopPage(item.Entry.WorkshopId, browser);
            }
        }

        private void OpenWorkshopPage(string id, bool browser)
        {
            try
            {
                Process.Start(browser ? WorkshopClient.PageUrl(id) : WorkshopClient.SteamClientUrl(id));
            }
            catch (Exception)
            {
                // No Steam client: the browser shows the same page.
                try
                {
                    Process.Start(WorkshopClient.PageUrl(id));
                }
                catch (Exception error)
                {
                    SetStatus(Lang.T("Couldn't open the Workshop page: {0}", error.Message));
                }
            }
        }

        /// <summary>
        /// Deletes the selected data-folder mods (to the Recycle Bin, pictures included) and forgets them everywhere:
        /// load order, presets, converted movie list and, if it was the patch, the patch setting.
        /// Workshop mods in the selection are left alone; Steam manages those, you unsubscribe from their Workshop page.
        /// </summary>
        private void DeleteSelected()
        {
            List<ModItem> items = listMods.SelectedIds().Select(id => modList.Find(id)).Where(item => item != null).ToList();
            List<ModItem> toDelete = items.Where(item => ModRemover.CanDelete(item.Entry)).ToList();
            int fromWorkshop = items.Count(item => item.Entry.Source == ModSource.Workshop);
            if (toDelete.Count == 0)
            {
                if (fromWorkshop > 0)
                {
                    SetStatus(Lang.T("Workshop mods are managed by Steam: open their Workshop page and unsubscribe there."));
                }

                return;
            }

            string list = string.Join("\n", toDelete.Take(15).Select(item => "  " + item.Id)) + (toDelete.Count > 15 ? "\n  " + Lang.T("… and {0} more", toDelete.Count - 15) : string.Empty);
            string question = (toDelete.Count == 1 ? Lang.T("Move this mod to the Recycle Bin?") : Lang.T("Move these {0} mods to the Recycle Bin?", toDelete.Count)) + "\n\n" + list
                    + "\n\n" + Lang.T("They're also removed from the load order and from every preset. You can get the files back from the Recycle Bin.")
                    + (fromWorkshop > 0 ? "\n\n" + Lang.T("{0} Workshop mod(s) in the selection are skipped: unsubscribe from their Workshop page instead.", fromWorkshop) : string.Empty);
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
            {
                return;
            }

            SaveState();
            var deleted = new List<string>();
            var failed = new List<string>();
            foreach (ModItem item in toDelete)
            {
                try
                {
                    NativeMethods.SendToRecycleBin(ModRemover.FilesOf(item.Entry));
                    deleted.Add(item.Id);
                }
                catch (Exception error)
                {
                    failed.Add(item.Id + ": " + error.Message);
                }
            }

            if (deleted.Count > 0)
            {
                // Same as renaming: everything we saved knows mods by file name, so clean it all up.
                ModRemover.RemoveIn(settings.Mods, deleted);
                foreach (string name in storage.ProfileNames())
                {
                    Profile profile = storage.LoadProfile(name);
                    if (profile != null && ModRemover.RemoveIn(profile.Mods, deleted) > 0)
                    {
                        storage.SaveProfile(profile);
                    }
                }

                settings.ConvertedMovies.RemoveAll(id => deleted.Contains(id, StringComparer.OrdinalIgnoreCase));
                PatchNames().RemoveAll(id => deleted.Contains(id, StringComparer.OrdinalIgnoreCase));
                if (deleted.Contains(settings.PatchPackName, StringComparer.OrdinalIgnoreCase))
                {
                    settings.PatchPackName = PatchNames().LastOrDefault() ?? PatchBuilder.PatchPackName;
                }

                storage.SaveSettings(settings);
                ReloadMods();
            }

            if (failed.Count > 0)
            {
                MessageBox.Show(this, Lang.T("Couldn't delete:") + "\n\n" + string.Join("\n", failed), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (deleted.Count > 0)
            {
                SetStatus(Lang.T("{0} mod(s) moved to the Recycle Bin: {1}.", deleted.Count, string.Join(", ", deleted)));
            }
        }

        /// <summary>
        /// Renames the selected pack on disk (data folder only) and fixes every place that knows it by name:
        /// the current load order, all presets, converted movie packs and, if it's the patch, the patch setting.
        /// </summary>
        private void RenameSelected()
        {
            List<string> selected = listMods.SelectedIds();
            ModItem item = selected.Count == 1 ? modList.Find(selected[0]) : null;
            if (item == null || install == null)
            {
                return;
            }

            if (item.Entry.Source != ModSource.Data)
            {
                SetStatus(Lang.T("{0} comes from the Workshop: Steam manages that file, so it can't be renamed here.", DisplayName(item.Entry)));
                return;
            }

            string oldId = item.Id;
            string newId;
            using (var form = new ProfileNameForm
            {
                Text = Lang.T("Rename mod"),
                Prompt = Lang.T("New pack file name:"),
                OkText = Lang.T("Rename"),
                ProfileName = Path.GetFileNameWithoutExtension(oldId),
            })
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                SaveState();
                try
                {
                    newId = ModRenamer.Rename(item.Entry, form.ProfileName, install.DataPath, install.VanillaPacks(), storage.BackupsPath);
                }
                catch (ArgumentException error)
                {
                    MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, Lang.T("Couldn't rename {0} (is the game running?)", oldId) + "\n\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            if (string.Equals(newId, oldId, StringComparison.Ordinal))
            {
                return;
            }

            // Everything we saved refers to mods by file name, so update it all before rescanning.
            ModRenamer.RenameIn(settings.Mods, oldId, newId);
            int presets = 0;
            foreach (string name in storage.ProfileNames())
            {
                Profile profile = storage.LoadProfile(name);
                if (profile != null && ModRenamer.RenameIn(profile.Mods, oldId, newId))
                {
                    storage.SaveProfile(profile);
                    presets++;
                }
            }

            for (int i = 0; i < settings.ConvertedMovies.Count; i++)
            {
                if (string.Equals(settings.ConvertedMovies[i], oldId, StringComparison.OrdinalIgnoreCase))
                {
                    settings.ConvertedMovies[i] = newId;
                }
            }

            bool wasPatch = IsPatch(oldId);
            if (wasPatch)
            {
                List<string> patches = PatchNames();
                int index = patches.FindIndex(id => string.Equals(id, oldId, StringComparison.OrdinalIgnoreCase));
                if (index >= 0)
                {
                    patches[index] = newId;
                }

                if (string.Equals(settings.PatchPackName, oldId, StringComparison.OrdinalIgnoreCase))
                {
                    settings.PatchPackName = newId;
                }
            }

            storage.SaveSettings(settings);
            ReloadMods();
            listMods.SelectMod(newId);
            SetStatus(Lang.T("{0} renamed to {1}", oldId, newId) + (presets > 0 ? Lang.T(", updated in {0} preset(s)", presets) : string.Empty)
                    + (wasPatch ? ". " + Lang.T("New conflict fixes keep going into this patch.") : "."));
        }

        /// <summary>
        /// Call this after touching the list. Turning mods on/off means re-reading packs; just moving them around
        /// doesn't, the winners are worked out again from what we already have.
        /// </summary>
        private void OnModsChanged(bool enabledChanged, IEnumerable<string> select = null)
        {
            SaveState();
            if (enabledChanged)
            {
                ClearDiagnostics();
                StartAnalysis(false);
            }

            RefreshList(select);
        }

        // ---- Selected mod ----

        private ModItem SelectedMod()
        {
            ModRow row = listMods.FocusedRow();
            return row != null ? modList.Find(row.Id) : null;
        }

        private void UpdateSelectedMod()
        {
            ModItem item = SelectedMod();
            btnOpenFolder.Enabled = item != null;
            btnViewPack.Enabled = item != null;
            btnConflictDetails.Enabled = item != null && item.Enabled && analysis != null;
            btnMoveUp.Enabled = item != null && item.Enabled && !item.Entry.IsMovie;
            btnMoveDown.Enabled = btnMoveUp.Enabled;
            UpdateConvertButton(item);
            picMod.Invalidate();

            if (item == null)
            {
                lblModName.Text = Lang.T("Select a mod");
                lblModSource.Text = string.Empty;
                lblModSize.Text = string.Empty;
                lblModPosition.Text = string.Empty;
                lblModConflicts.Text = string.Empty;
                listConflicts.SetRows(Enumerable.Empty<ConflictRow>());
                ShowWorkshopDetails(null);
                return;
            }

            ModEntry entry = item.Entry;
            Dictionary<string, int> positions = modList.EnabledPositions();
            lblModName.Text = DisplayName(entry);
            toolTip.SetToolTip(lblModName, DisplayName(entry));
            // Pack file name on its own line: that's what the game (and mod_list.txt) actually uses.
            lblModSource.Text = entry.Id;
            toolTip.SetToolTip(lblModSource, entry.PackPath);
            ShowWorkshopDetails(entry);
            lblModSize.Text = SourceText(entry) + "  ·  " + FormatSize(entry.Size);
            toolTip.SetToolTip(lblModSize, lblModSize.Text + "  ·  " + Lang.T("changed {0}", entry.LastModified.ToString("d MMM yyyy", CultureInfo.InvariantCulture)));
            lblModPosition.Text = (item.Enabled ? Lang.T("#{0} of {1}", PositionOf(item.Id, positions), positions.Count) + (entry.IsMovie ? "  ·  " + Lang.T("movie pack") : string.Empty) : Lang.T("Not active"))
                    + "  ·  " + Lang.T("changed {0}", entry.LastModified.ToString("d MMM yyyy", CultureInfo.InvariantCulture));

            if (!item.Enabled)
            {
                lblModConflicts.Text = Lang.T("Activate the mod to check its conflicts with the others.");
                listConflicts.SetRows(Enumerable.Empty<ConflictRow>());
                return;
            }

            if (analysis == null)
            {
                lblModConflicts.Text = Lang.T("Checking conflicts…");
                listConflicts.SetRows(Enumerable.Empty<ConflictRow>());
                return;
            }

            List<ConflictSummary> summaries = analysis.Summaries(item.Id, LoadOrder());
            List<ConflictSummary> conflicts = summaries.Where(summary => summary.IsConflict).ToList();
            if (conflicts.Count == 0)
            {
                lblModConflicts.Text = summaries.Count > 0
                    ? Lang.T("No conflicts. Shares DB tables with {0} mod(s), without colliding rows.", summaries.Count)
                    : Lang.T("No conflicts with the other active mods.");
            }
            else
            {
                int wins = conflicts.Sum(summary => summary.Wins);
                int losses = conflicts.Sum(summary => summary.Losses);
                lblModConflicts.Text = Lang.T("Conflicts with {0} mod(s): replaces {1} item(s) of other mods, {2} of its item(s) are replaced.", conflicts.Count, wins, losses)
                        + (summaries.Count > conflicts.Count ? " " + Lang.T("Shares tables cleanly with {0} more.", summaries.Count - conflicts.Count) : string.Empty);
            }

            listConflicts.SetRows(summaries.Select(summary => new ConflictRow
            {
                OtherId = summary.OtherId,
                Name = OtherModName(summary.OtherId),
                Position = PositionOf(summary.OtherId, positions),
                Wins = summary.Wins,
                Losses = summary.Losses,
                IsConflict = summary.IsConflict,
                Detail = summary.IsConflict
                    ? Lang.T("{0} files  ·  {1} DB rows  ·  {2} loc keys", summary.Files, summary.DbRows, summary.LocKeys)
                    : summary.DecidedByPatch > 0 ? Lang.T("{0} item(s) decided by your compatibility patch", summary.DecidedByPatch)
                    : Lang.T("shares {0} table(s) without collisions", summary.SharedTables),
            }));
        }

        /// <summary>Only for movie packs in /data (to make them orderable), or for the ones we converted earlier (to undo it).</summary>
        private void UpdateConvertButton(ModItem item)
        {
            bool canConvert = item != null && item.Entry.Source == ModSource.Data;
            bool isMovie = canConvert && item.Entry.IsMovie;
            bool wasMovie = canConvert && !item.Entry.IsMovie && settings.ConvertedMovies.Contains(item.Id, StringComparer.OrdinalIgnoreCase);

            btnConvertType.Visible = isMovie || wasMovie;
            btnConvertType.Text = isMovie ? Lang.T("Make it a normal mod (orderable)") : Lang.T("Turn it back into a movie pack");
        }

        private void btnConvertType_Click(object sender, EventArgs e)
        {
            ModItem item = SelectedMod();
            if (item == null || item.Entry.Source != ModSource.Data)
            {
                return;
            }

            bool toMod = item.Entry.IsMovie;
            string message = toMod
                ? Lang.T("{0} is a movie pack: the game always loads it, with a higher priority than every mod.", item.Id) + "\n\n"
                        + Lang.T("As a normal mod pack you can move it in the load order (to let other mods win) or deactivate it.") + "\n"
                        + Lang.T("Only the pack type in its header changes. A copy of the original is kept in:") + "\n" + storage.BackupsPath + "\n\n" + Lang.T("Convert it?")
                : Lang.T("Turn {0} back into a movie pack? It will be always loaded again, with top priority.", item.Id);

            if (MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                PackTypeConverter.Convert(item.Entry.PackPath, toMod ? Core.Packs.PackFileType.Mod : Core.Packs.PackFileType.Movie, storage.BackupsPath);
            }
            catch (IOException error)
            {
                MessageBox.Show(this, Lang.T("Could not change the pack (is the game running?): {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, Lang.T("Could not change the pack: {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            settings.ConvertedMovies.RemoveAll(id => string.Equals(id, item.Id, StringComparison.OrdinalIgnoreCase));
            if (toMod)
            {
                settings.ConvertedMovies.Add(item.Id);
            }

            string modId = item.Id;
            SaveState();
            ReloadMods();
            listMods.SelectMod(modId);
            SetStatus(toMod
                ? Lang.T("{0} is now a normal mod: drag it below the mods that should win over it, or deactivate it.", modId)
                : Lang.T("{0} is a movie pack again.", modId));
        }

        private void picMod_Paint(object sender, PaintEventArgs e)
        {
            ModItem item = SelectedMod();
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var back = new SolidBrush(panelCard.BackColor))
            {
                e.Graphics.FillRectangle(back, picMod.ClientRectangle);
            }

            Rectangle bounds = new Rectangle(0, 0, picMod.Width - 1, picMod.Height - 1);
            if (item == null)
            {
                ModIcons.Draw(e.Graphics, null, bounds, "?", Theme.Current, 8);
                return;
            }

            ModIcons.Draw(e.Graphics, icons.Preview(item.Entry.PackPath), bounds, DisplayName(item.Entry), Theme.Current, 8);
        }

        // ---- Conflicts ----

        /// <summary>Kicks off the conflict check for the active mods on a background thread.</summary>
        private void StartAnalysis(bool refresh = true)
        {
            if (analysisCancellation != null)
            {
                analysisCancellation.Cancel();
            }

            analysis = null;
            int version = ++analysisVersion;
            analysisCancellation = new CancellationTokenSource();
            CancellationToken token = analysisCancellation.Token;
            string patchName = settings.PatchPackName;
            List<string> patchNames = PatchNames().ToList();

            List<ModRef> refs = modList.EnabledItems
                .Select(item => new ModRef(item.Id, item.Entry.PackPath, item.Entry.IsMovie))
                .ToList();

            progressAnalysis.Visible = true;
            Schema schema = Schema.For(game);
            if (refresh)
            {
                RefreshList();
            }

            // A newer run cancels this one, which is fine. Catching it here keeps VS from breaking on it every time
            // as a "user-unhandled" exception.
            Task.Factory.StartNew(() =>
                {
                    try
                    {
                        return ConflictAnalysis.Analyse(refs, schema, token, patchName, patchNames);
                    }
                    catch (OperationCanceledException)
                    {
                        return null;
                    }
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)
                .ContinueWith(task =>
                {
                    if (IsDisposed || version != analysisVersion)
                    {
                        return;
                    }

                    progressAnalysis.Visible = false;
                    if (task.IsCanceled || (!task.IsFaulted && task.Result == null))
                    {
                        return;
                    }

                    if (task.IsFaulted)
                    {
                        Exception error = task.Exception.GetBaseException();
                        SetStatus(Lang.T("Conflict analysis failed: {0}", error.Message));
                        return;
                    }

                    analysis = task.Result;
                    RefreshList();

                    SetStatus(analysis.Errors.Count > 0
                        ? Lang.T("Conflicts checked. {0} file(s) could not be read and were skipped (see the conflict details).", analysis.Errors.Count)
                        : Lang.T("Conflicts checked."));
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private List<string> LoadOrder()
        {
            return modList.EnabledItems.Select(item => item.Id).ToList();
        }

        private void listConflicts_DoubleClick(object sender, EventArgs e)
        {
            ConflictRow row = listConflicts.SelectedRow;
            ShowConflictDetails(row != null ? row.OtherId : null);
        }

        private void btnConflictDetails_Click(object sender, EventArgs e)
        {
            ShowConflictDetails(null);
        }

        // The mod whose conflicts window is open; a patch made from there takes its name.
        private string patchingModId;

        private void ShowConflictDetails(string focusOtherId)
        {
            ModItem item = SelectedMod();
            if (item == null || !item.Enabled || analysis == null)
            {
                return;
            }

            using (var form = new ConflictsForm())
            {
                patchingModId = item.Id;
                form.GameSchema = Schema.For(game);
                form.ShowConflicts(analysis, item.Id, LoadOrder(), DisplayName, focusOtherId);
                form.PatchRequested = ApplyPatch;
                form.PatchRemoveRequested = RemoveFromPatch;
                form.InPackFixRequested = FixInsideMod;
                form.ShowDialog(this);
            }
        }

        /// <summary>
        /// Copies what the user picked from the winner into the compatibility patch, then turns the patch on and puts it
        /// right above the mod it was made for. The spot only matters for whole files; DB rows win anyway because of the !!! file names.
        /// </summary>
        private bool ApplyPatch(List<PatchRequest> requests)
        {
            if (install == null || requests == null || requests.Count == 0)
            {
                return false;
            }

            // Every fix gets a pack of its own, so you can switch one off or delete it without touching the others.
            // The pack is named after the file of the mod whose conflicts are being fixed; in the list it then shows up
            // with that mod's title (see DisplayName).
            ModItem patched = patchingModId == null ? null : modList.Find(patchingModId);
            string patchName = patched != null && !IsPatch(patched.Id)
                ? PatchBuilder.NewPatchNameFor(install.DataPath, Path.GetFileName(patched.Entry.PackPath), PatchNames())
                : PatchBuilder.NewPatchName(install.DataPath, PatchNames());
            string fileTag = PatchBuilder.FileTag(settings.PatchCounter + 1);

            int rowsCopied = 0;
            int filesCopied = 0;
            int missing = 0;
            var winners = new List<string>();
            try
            {
                Cursor = Cursors.WaitCursor;
                foreach (PatchRequest request in requests)
                {
                    ModItem winner = modList.Find(request.WinnerId);
                    if (winner == null)
                    {
                        continue;
                    }

                    PatchResult result = request.Files != null
                        ? PatchBuilder.AddFiles(install.DataPath, winner.Entry.PackPath, request.Files, patchName)
                        : PatchBuilder.AddRows(install.DataPath, winner.Entry.PackPath, request.Table, request.Rows, Schema.For(game), patchName, fileTag);

                    if (request.Files != null)
                    {
                        filesCopied += result.RowsCopied;
                    }
                    else
                    {
                        rowsCopied += result.RowsCopied;
                    }

                    missing += result.MissingKeys.Count;
                    if (result.FilesWritten.Count > 0 && !winners.Contains(winner.Id))
                    {
                        winners.Add(winner.Id);
                    }
                }
            }
            catch (Exception error)
            {
                // Whatever got written before the error stays in the patch; rescan so the list shows it.
                MessageBox.Show(this, Lang.T("Could not write the compatibility patch (is the game running?): {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                if (rowsCopied + filesCopied == 0)
                {
                    return false;
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (rowsCopied + filesCopied == 0)
            {
                MessageBox.Show(this, Lang.T("Nothing was copied: the rows or files weren't found in the winning mod(s)."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // The patch is brand new, so remember it and rescan to pick it up.
            PatchNames().Add(patchName);
            settings.PatchPackName = patchName;
            settings.PatchCounter++;
            SaveState();
            scan = ModScanner.Scan(install);
            modList = ModList.Build(scan.Mods, settings.Mods);
            modList.EnableAtEnd(new[] { patchName });
            modList.MoveBefore(new[] { patchName }, PatchAnchor(requests, patched != null ? patched.Id : winners.FirstOrDefault()));
            OnModsChanged(true, winners.Take(1));

            SetStatus(Lang.T("New compatibility patch ({0}): {1} row(s) and {2} file(s) now win ({3}).", patchName, rowsCopied, filesCopied, string.Join(", ", winners.Select(OtherModName)))
                    + (missing > 0 ? " " + Lang.T("{0} not found.", missing) : string.Empty));
            return true;
        }

        /// <summary>
        /// "Fix inside this mod": instead of a patch pack, rename the mod's own table/loc files inside its pack so they
        /// sort first and its rows win against everybody. The original pack is copied to the backups folder first.
        /// </summary>
        private bool FixInsideMod(string modId)
        {
            ModItem item = modList.Find(modId);
            if (install == null || item == null || analysis == null)
            {
                return false;
            }

            InPackFixPlan plan = InPackFix.Plan(analysis, modId, LoadOrder());
            string skipped = plan.Skipped.Count == 0 ? string.Empty
                : "\n\n" + Lang.T("Left alone ({0}):", plan.Skipped.Count) + "\n" + string.Join("\n", plan.Skipped.Take(8).Select(reason => "  " + reason)) + (plan.Skipped.Count > 8 ? "\n  …" : string.Empty);
            string files = plan.LostFiles == 0 ? string.Empty
                : "\n\n" + Lang.T("{0} whole file(s) this mod loses can't be fixed this way: for files the load order decides, so move the mod higher (or use a compatibility patch).", plan.LostFiles);

            if (plan.Renames.Count == 0)
            {
                MessageBox.Show(this, Lang.T("{0} doesn't lose any DB row or loc key that a rename inside the pack could fix.", DisplayName(item.Entry)) + skipped + files, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            string backup = Path.Combine(storage.BackupsPath, "before_fix", Path.GetFileNameWithoutExtension(item.Entry.PackPath) + "." + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pack");
            string question = Lang.T("Make {0} win {1} row(s) / loc key(s) it loses now, by renaming {2} file(s) inside its pack:", DisplayName(item.Entry), plan.Fixed, plan.Renames.Count) + "\n\n"
                + string.Join("\n", plan.Renames.Take(12).Select(rename => "  " + rename.OldPath + "\n      →  " + rename.NewPath.Substring(rename.NewPath.LastIndexOf('/') + 1) + "   (" + rename.Fixed + ")"))
                + (plan.Renames.Count > 12 ? "\n  " + Lang.T("… and {0} more", plan.Renames.Count - 12) : string.Empty)
                + "\n\n" + Lang.T("Nothing inside the files changes, only their names (that's what decides who wins a row). The pack as it is now is copied to:") + "\n  " + backup
                + (item.Entry.Source == ModSource.Workshop ? "\n\n" + Lang.T("This is a Workshop mod: when its author updates it, Steam downloads the pack again and this fix has to be redone.") : string.Empty)
                + skipped + files;
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return false;
            }

            int renamed;
            try
            {
                Cursor = Cursors.WaitCursor;
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                File.Copy(item.Entry.PackPath, backup, false);
                renamed = InPackFix.Apply(item.Entry.PackPath, plan);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, Lang.T("Could not change the pack (is the game running?): {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            // The pack changed on disk: rescan so the conflicts are worked out again.
            scan = ModScanner.Scan(install);
            modList = ModList.Build(scan.Mods, settings.Mods);
            OnModsChanged(true, new[] { modId });
            SetStatus(Lang.T("{0}: {1} file(s) renamed inside the pack, {2} row(s) / loc key(s) now win. Original kept in {3}", DisplayName(item.Entry), renamed, plan.Fixed, backup));
            return true;
        }

        /// <summary>
        /// Where a new patch goes in the load order: right above the mod it was made for. Rows win by file name
        /// wherever the patch sits, but copied files only win over mods below it, so if one of those files also lives in
        /// a mod higher up, the patch goes above that one instead. Null (nothing found) puts it after the last mod.
        /// </summary>
        private string PatchAnchor(List<PatchRequest> requests, string patchedId)
        {
            var above = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (patchedId != null)
            {
                above.Add(patchedId);
            }

            if (analysis != null)
            {
                foreach (PatchRequest request in requests.Where(item => item.Files != null))
                {
                    var files = new HashSet<string>(request.Files, StringComparer.OrdinalIgnoreCase);
                    foreach (ModItem other in modList.EnabledItems.Where(item => !string.Equals(item.Id, request.WinnerId, StringComparison.OrdinalIgnoreCase)))
                    {
                        bool swapped;
                        PairData pair = analysis.Pair(request.WinnerId, other.Id, out swapped);
                        if (pair != null && pair.Files.Any(files.Contains))
                        {
                            above.Add(other.Id);
                        }
                    }
                }
            }

            ModItem first = modList.EnabledItems.FirstOrDefault(item => above.Contains(item.Id) && !item.Entry.IsMovie);
            return first != null ? first.Id : patchedId;
        }

        private bool RemoveFromPatch(List<string> paths)
        {
            if (install == null)
            {
                return false;
            }

            int removed;
            try
            {
                // The files can sit in any of our patches, so look in all of them.
                removed = 0;
                foreach (string patchName in PatchNames().ToList())
                {
                    removed += PatchBuilder.RemoveFiles(install.DataPath, paths, patchName);
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, Lang.T("Could not change the compatibility patch (is the game running?): {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            SaveState();
            ReloadMods();
            SetStatus(Lang.T("{0} file(s) removed from the compatibility patches.", removed));
            return removed > 0;
        }

        internal string DisplayName(string id)
        {
            ModItem item = modList.Find(id);
            Dictionary<string, int> positions = modList.EnabledPositions();
            string prefix = positions.ContainsKey(id) ? "#" + positions[id] + " " : string.Empty;
            return item != null ? prefix + DisplayName(item.Entry) + "  (" + id + ")" : prefix + id;
        }

        // ---- Other actions ----

        private void btnViewPack_Click(object sender, EventArgs e)
        {
            ModItem item = SelectedMod();
            if (item == null)
            {
                return;
            }

            var form = new PackViewerForm { GameSchema = Schema.For(game) };
            try
            {
                form.LoadPack(item.Entry.PackPath);
                form.Show(this);
            }
            catch (Exception error)
            {
                form.Dispose();
                MessageBox.Show(this, Lang.T("Could not open the pack: {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnOpenFolder_Click(object sender, EventArgs e)
        {
            ModItem item = SelectedMod();
            if (item != null && File.Exists(item.Entry.PackPath))
            {
                Process.Start("explorer.exe", "/select,\"" + item.Entry.PackPath + "\"");
            }
        }

        // ---- Mod check ----

        private void btnCheckMods_Click(object sender, EventArgs e)
        {
            RunModCheck(null);
        }

        private void ClearDiagnostics()
        {
            if (diagnostics != null)
            {
                diagnostics = null;
                btnCheckMods.Text = Lang.T("Check mods");
            }
        }

        /// <summary>
        /// Runs the crash checks on the active mods in the background, then shows the results and puts a red/orange
        /// badge on the mods with problems. It reads the game's own packs too, so it takes a few seconds.
        /// </summary>
        private void RunModCheck(string focusModId)
        {
            if (install == null || checkingMods)
            {
                return;
            }

            List<ModRef> mods = modList.EnabledItems.Select(item => new ModRef(item.Id, item.Entry.PackPath, item.Entry.IsMovie)).ToList();
            if (mods.Count == 0)
            {
                SetStatus(Lang.T("No active mods to check."));
                return;
            }

            checkingMods = true;
            btnCheckMods.Enabled = false;
            progressAnalysis.Visible = true;
            var progress = new Progress<string>(SetStatus);
            GameInstall checkedInstall = install;
            Schema checkedSchema = Schema.For(game);
            List<ModRef> inactive = modList.Items.Where(item => !item.Enabled).Select(item => new ModRef(item.Id, item.Entry.PackPath, item.Entry.IsMovie)).ToList();
            Task.Run(() => ModDiagnostics.Run(checkedInstall, mods, checkedSchema, CancellationToken.None, progress, inactive))
                .ContinueWith(task =>
                {
                    checkingMods = false;
                    btnCheckMods.Enabled = true;
                    progressAnalysis.Visible = analysis == null && analysisCancellation != null;
                    if (task.IsFaulted)
                    {
                        Exception error = task.Exception.GetBaseException();
                        SetStatus(Lang.T("Mod check failed: {0}", error.Message));
                        return;
                    }

                    diagnostics = task.Result;
                    int crashes = diagnostics.Issues.Count(issue => issue.Severity == Severity.Error);
                    int problems = diagnostics.Issues.Count(issue => issue.Severity == Severity.Warning);
                    btnCheckMods.Text = crashes > 0 ? Lang.T("Check mods ({0}!)", crashes) : Lang.T("Check mods");
                    SetStatus(Lang.T("Mod check done: {0} likely crash(es), {1} possible problem(s).", crashes, problems));
                    RefreshList();
                    ShowModCheck(focusModId);
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ShowModCheck(string focusModId)
        {
            if (diagnostics == null)
            {
                return;
            }

            using (var form = new DiagnosticsForm())
            {
                form.ShowResult(diagnostics, LoadOrder(), OtherModName, focusModId);
                form.ShowDialog(this);
            }
        }

        // ---- Launcher files ----

        private void btnFiles_Click(object sender, EventArgs e)
        {
            Theme.ApplyMenu(contextFiles);
            menuOpenGameFolder.Enabled = install != null && Directory.Exists(install.GamePath);
            contextFiles.Show(btnFiles, new Point(0, btnFiles.Height));
        }

        private void menuOpenLauncherFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(storage.RootPath);
        }

        private void menuOpenPresetsFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(storage.ProfilesPath);
        }

        // The languages are inside the exe. For who wants to translate, this writes them out as files next to the
        // exe (en.json is the one to copy) and opens the folder: whatever .json is in there is picked up.
        private void menuOpenLanguagesFolder_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFolder(Lang.ExportBuiltIn());
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException))
                {
                    throw;
                }

                MessageBox.Show(this, Lang.T("Couldn't open {0}: {1}", Lang.Folder, error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void menuOpenGameFolder_Click(object sender, EventArgs e)
        {
            if (install == null)
            {
                return;
            }

            string modListPath = Path.Combine(install.GamePath, "mod_list.txt");
            if (File.Exists(modListPath))
            {
                Process.Start("explorer.exe", "/select,\"" + modListPath + "\"");
            }
            else
            {
                OpenFolder(install.GamePath);
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception error)
            {
                SetStatus(Lang.T("Couldn't open {0}: {1}", path, error.Message));
            }
        }

        private void menuSaveBackup_Click(object sender, EventArgs e)
        {
            SaveState();
            using (var dialog = new SaveFileDialog
            {
                Title = Lang.T("Save a backup of the launcher"),
                Filter = Lang.T("Zip files (*.zip)") + "|*.zip",
                FileName = "TotalWarModLauncher backup " + DateTime.Now.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) + ".zip",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                OverwritePrompt = true,
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    Cursor = Cursors.WaitCursor;
                    int count = storage.CreateBackup(dialog.FileName);
                    SetStatus(Lang.T("Backup saved: {0} file(s) in {1}.", count, dialog.FileName));
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, Lang.T("The backup couldn't be saved.") + "\n\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        private void menuRestoreBackup_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Title = Lang.T("Restore a backup of the launcher"),
                Filter = Lang.T("Zip files (*.zip)") + "|*.zip",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                if (MessageBox.Show(this, Lang.T("Restore {0}?", Path.GetFileName(dialog.FileName)) + "\n\n" + Lang.T("The current settings, load order and the presets with the same name will be replaced by the ones in the backup. Other presets are kept."),
                    Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                {
                    return;
                }

                int count;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    count = storage.RestoreBackup(dialog.FileName);
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, Lang.T("The backup couldn't be restored.") + "\n\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                finally
                {
                    Cursor = Cursors.Default;
                }

                // Reload everything from the restored files, no restart needed.
                settings = storage.LoadSettings();
                Theme.SetCurrent(settings.Theme);
                ApplyTheme();
                SelectTheme();
                RefreshPresets(settings.LastProfile);
                ReloadMods();
                SetStatus(Lang.T("Backup restored: {0} file(s) from {1}.", count, dialog.FileName));
            }
        }

        private void btnPlay_Click(object sender, EventArgs e)
        {
            if (install == null)
            {
                MessageBox.Show(this, Lang.T("Select the game folder in Settings first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                SaveState();
                GameLauncher.Launch(install, modList, settings.CreateSteamAppIdFile);
                SetStatus(Lang.T("{0} started with {1} mod(s).", game.Name, modList.EnabledItems.Count(item => !item.Entry.IsMovie)));

                if (settings.CloseOnLaunch)
                {
                    Close();
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, Lang.T("Could not start the game: {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            forceWorkshopRefresh = true;
            SaveState();
            ReloadMods();
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            if (OpenSettings())
            {
                ReloadMods();
            }
        }

        private bool OpenSettings()
        {
            using (var form = new SettingsForm())
            {
                form.LoadSettings(settings, game);
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }

                form.ApplyTo(settings);
                storage.SaveSettings(settings);
                return true;
            }
        }

        private void cmbTheme_SelectionChangeCommitted(object sender, EventArgs e)
        {
            settings.Theme = cmbTheme.SelectedIndex == 1 ? Theme.Light.Name : Theme.Dark.Name;
            Theme.SetCurrent(settings.Theme);
            ApplyTheme();
            SaveState();
        }

        private void ApplyTheme()
        {
            // First time round the form still has its designer colours (dark). After that, start from whatever we applied last.
            Theme.Apply(this, appliedTheme);
            appliedTheme = Theme.Current;
            Theme.ApplyMenu(contextMods);
            Theme.ApplyMenu(contextFiles);
            listMods.Invalidate();
            listConflicts.Invalidate();
            picMod.Invalidate();
        }

        // ---- Presets ----

        private void RefreshPresets(string select)
        {
            cmbPreset.Items.Clear();
            cmbPreset.Items.Add(NoPreset);
            foreach (string name in storage.ProfileNames())
            {
                cmbPreset.Items.Add(name);
            }

            cmbPreset.SelectedItem = select != null && cmbPreset.Items.Contains(select) ? select : NoPreset;
            UpdatePresetButtons();
        }

        private string SelectedPreset()
        {
            var name = cmbPreset.SelectedItem as string;
            return name == NoPreset ? null : name;
        }

        private void UpdatePresetButtons()
        {
            btnSavePreset.Enabled = SelectedPreset() != null;
            btnDeletePreset.Enabled = SelectedPreset() != null;
        }

        private void cmbPreset_SelectionChangeCommitted(object sender, EventArgs e)
        {
            UpdatePresetButtons();
            string name = SelectedPreset();
            settings.LastProfile = name;
            if (name == null)
            {
                SaveState();
                return;
            }

            Profile profile = storage.LoadProfile(name);
            if (profile == null)
            {
                MessageBox.Show(this, Lang.T("Could not read the preset {0}.", name), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Anything the preset doesn't know about gets switched off and parked at the end.
            List<ModState> states = profile.Mods.ToList();
            var inPreset = new HashSet<string>(states.Select(state => state.Id), StringComparer.OrdinalIgnoreCase);
            states.AddRange(modList.Items.Where(item => !inPreset.Contains(item.Id)).Select(item => new ModState(item.Id, false)));

            modList = ModList.Build(scan.Mods, states);
            OnModsChanged(true);

            if (modList.MissingMods.Count > 0)
            {
                MessageBox.Show(this, Lang.T("These mods of the preset are not installed:") + "\n\n" + string.Join("\n", modList.MissingMods), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            SetStatus(Lang.T("Preset {0} loaded.", name));
        }

        private void btnSavePreset_Click(object sender, EventArgs e)
        {
            string name = SelectedPreset();
            if (name == null)
            {
                btnSaveAsPreset_Click(sender, e);
                return;
            }

            storage.SaveProfile(new Profile { Name = name, Mods = modList.ToStates() });
            SetStatus(Lang.T("Preset {0} saved.", name));
        }

        private void btnSaveAsPreset_Click(object sender, EventArgs e)
        {
            using (var form = new ProfileNameForm())
            {
                form.ProfileName = SelectedPreset() ?? string.Empty;
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string name = form.ProfileName;
                if (string.Equals(name, NoPreset, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, Lang.T("Choose another name."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (storage.ProfileNames().Contains(name, StringComparer.OrdinalIgnoreCase)
                    && MessageBox.Show(this, Lang.T("Overwrite the preset {0}?", name), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                storage.SaveProfile(new Profile { Name = name, Mods = modList.ToStates() });
                settings.LastProfile = name;
                SaveState();
                RefreshPresets(name);
                SetStatus(Lang.T("Preset {0} saved.", name));
            }
        }

        private void btnDeletePreset_Click(object sender, EventArgs e)
        {
            string name = SelectedPreset();
            if (name == null || MessageBox.Show(this, Lang.T("Delete the preset {0}?", name), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            storage.DeleteProfile(name);
            settings.LastProfile = null;
            SaveState();
            RefreshPresets(null);
            SetStatus(Lang.T("Preset {0} deleted.", name));
        }

        // ---- Helpers ----

        private void SetStatus(string text)
        {
            lblStatus.Text = text;
            toolTip.SetToolTip(lblStatus, text);
        }

        // ---- Steam Workshop ----

        // "<mod file name> Patch" or "<mod file name>_patch", with an optional number: the names PatchBuilder gives.
        private static readonly Regex PatchNamePattern = new Regex(@"^(.+?)(?: Patch|_patch)(?:[ _](\d+))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Workshop title if we have it, otherwise a readable name made from the .pack file name.</summary>
        private string DisplayName(ModEntry entry)
        {
            // Default patch name is ugly on purpose (it has to sort first), so show something nicer. A renamed patch
            // just uses its new name like any other mod.
            if (PatchBuilder.IsDefaultPatchName(entry.Id))
            {
                string stem = Path.GetFileNameWithoutExtension(PatchBuilder.PatchPackName);
                string number = Path.GetFileNameWithoutExtension(entry.Id).Substring(stem.Length).TrimStart('_');
                return number.Length == 0 ? Lang.T("Compatibility patch") : Lang.T("Compatibility patch") + " " + number;
            }

            // A patch made for a mod ("my_mod_patch.pack", "My Mod Patch 2.pack") is shown with that mod's title, which
            // for Workshop mods is a lot nicer than the file name.
            if (IsPatch(entry.Id) && modList != null)
            {
                Match made = PatchNamePattern.Match(Path.GetFileNameWithoutExtension(entry.Id));
                ModItem source = !made.Success ? null : modList.Items.FirstOrDefault(other =>
                    !IsPatch(other.Id) && string.Equals(Path.GetFileNameWithoutExtension(other.Id), made.Groups[1].Value, StringComparison.OrdinalIgnoreCase));
                if (source != null)
                {
                    return DisplayName(source.Entry) + " Patch" + (made.Groups[2].Success ? " " + made.Groups[2].Value : string.Empty);
                }
            }

            WorkshopItem item = entry.Source == ModSource.Workshop ? workshop.Find(entry.WorkshopId) : null;
            return item != null && !string.IsNullOrWhiteSpace(item.Title) ? item.Title.Trim() : ModEntry.NameFromFile(entry.Id);
        }

        private bool IsPatch(string id)
        {
            return PatchNames().Contains(id, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The patches we made. Older settings files only know the single patch name, so that one is added the
        /// first time we look.
        /// </summary>
        private List<string> PatchNames()
        {
            if (settings.PatchPackNames == null)
            {
                settings.PatchPackNames = new List<string>();
            }

            if (!string.IsNullOrEmpty(settings.PatchPackName) && !settings.PatchPackNames.Contains(settings.PatchPackName, StringComparer.OrdinalIgnoreCase))
            {
                settings.PatchPackNames.Add(settings.PatchPackName);
            }

            return settings.PatchPackNames;
        }

        private string OtherModName(string id)
        {
            ModItem other = modList.Find(id);
            return other != null ? DisplayName(other.Entry) : id;
        }

        /// <summary>Fallback picture for packs that don't ship a .png next to them.</summary>
        private string WorkshopPicturePath(string packPath)
        {
            ModItem item = modList != null ? modList.Items.FirstOrDefault(mod => string.Equals(mod.Entry.PackPath, packPath, StringComparison.OrdinalIgnoreCase)) : null;
            return item != null && item.Entry.Source == ModSource.Workshop ? workshop.PreviewPath(item.Entry.WorkshopId) : null;
        }

        /// <summary>
        /// Grabs titles, descriptions and pictures from Steam in the background. Normally only what's missing or stale,
        /// everything when forced (F5).
        /// </summary>
        private void RefreshWorkshop(bool force)
        {
            if (modList == null)
            {
                return;
            }

            List<ModEntry> entries = modList.Items.Select(item => item.Entry).Where(entry => entry.Source == ModSource.Workshop && entry.WorkshopId != null).ToList();
            List<string> ids = workshop.ToRefresh(entries.Select(entry => entry.WorkshopId), force);
            if (ids.Count == 0)
            {
                return;
            }

            int request = Interlocked.Increment(ref workshopRefresh);
            Task.Run(() =>
            {
                string error = null;
                var newPictures = new List<string>();
                try
                {
                    List<WorkshopItem> fetched = WorkshopClient.FetchDetails(ids);
                    workshop.Store(fetched);
                    workshop.Save();

                    foreach (WorkshopItem item in fetched)
                    {
                        try
                        {
                            if (workshop.UpdatePreview(workshop.Find(item.Id)))
                            {
                                newPictures.AddRange(entries.Where(entry => entry.WorkshopId == item.Id).Select(entry => entry.PackPath));
                            }
                        }
                        catch (Exception)
                        {
                            // Not worth bothering anyone about a missing picture, the placeholder does the job.
                        }
                    }
                }
                catch (Exception failure)
                {
                    error = failure.Message;
                }

                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (request != workshopRefresh)
                        {
                            return;
                        }

                        if (error != null)
                        {
                            SetStatus(Lang.T("Couldn't read the Steam Workshop details ({0}). Names and descriptions saved earlier are still shown.", error));
                            return;
                        }

                        icons.Reload(newPictures);
                        RefreshList();
                        UpdateSelectedMod();
                    }));
                }
            });
        }

        /// <summary>Workshop bit of the side panel: link, info line and description.</summary>
        private void ShowWorkshopDetails(ModEntry entry)
        {
            WorkshopItem item = entry != null && entry.Source == ModSource.Workshop ? workshop.Find(entry.WorkshopId) : null;
            if (entry == null || entry.Source != ModSource.Workshop)
            {
                panelWorkshop.Visible = false;
                return;
            }

            panelWorkshop.Visible = true;
            linkWorkshop.Tag = entry.WorkshopId;
            if (item == null)
            {
                lblWorkshopInfo.Text = "Workshop " + entry.WorkshopId + "  ·  " + Lang.T("details not downloaded yet");
                txtDescription.Text = string.Empty;
                return;
            }

            if (!item.Available)
            {
                lblWorkshopInfo.Text = Lang.T("Not available on the Workshop anymore (removed or private).");
                txtDescription.Text = string.Empty;
                return;
            }

            var info = new List<string>();
            if (item.TimeUpdated > 0)
            {
                info.Add(Lang.T("updated {0}", item.UpdatedUtc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture)));
            }

            if (item.Subscriptions > 0)
            {
                info.Add(Lang.T("{0} subscribers", item.Subscriptions.ToString("N0", CultureInfo.InvariantCulture)));
            }

            if (item.Tags.Count > 0)
            {
                info.Add(string.Join(", ", item.Tags));
            }

            lblWorkshopInfo.Text = string.Join("  ·  ", info);
            toolTip.SetToolTip(lblWorkshopInfo, lblWorkshopInfo.Text);
            txtDescription.Text = BbCode.ToPlainText(item.Description).Replace("\n", "\r\n");
            txtDescription.SelectionStart = 0;
            txtDescription.ScrollToCaret();
        }

        private void linkWorkshop_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string id = linkWorkshop.Tag as string;
            if (string.IsNullOrEmpty(id))
            {
                return;
            }

            // Plain click opens the Steam client; Ctrl+click or right click goes to the browser. If Steam isn't there, browser anyway.
            bool browser = e.Button == MouseButtons.Right || (ModifierKeys & Keys.Control) != 0;
            try
            {
                Process.Start(browser ? WorkshopClient.PageUrl(id) : WorkshopClient.SteamClientUrl(id));
            }
            catch (Exception)
            {
                try
                {
                    Process.Start(WorkshopClient.PageUrl(id));
                }
                catch (Exception error)
                {
                    SetStatus(Lang.T("Couldn't open the Workshop page: {0}", error.Message));
                }
            }
        }

        private static string SourceText(ModEntry entry)
        {
            return entry.Source == ModSource.Data ? Lang.T("Game data folder") : entry.Source == ModSource.Folder ? Lang.T("Game mods folder") : "Workshop " + entry.WorkshopId;
        }

        internal static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024) return (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
            if (bytes >= 1024 * 1024) return (bytes / 1024.0 / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " MB";
            if (bytes >= 1024) return (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
            return bytes + " B";
        }

        private void panelHeader_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
