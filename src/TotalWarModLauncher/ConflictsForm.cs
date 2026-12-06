using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Conflicts;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    /// <summary>What the user picked in the conflicts window: copy these rows/files from the winner into the patch.</summary>
    public sealed class PatchRequest
    {
        public string WinnerId { get; set; }

        /// <summary>DB table, or null for loc entries. Ignored for files.</summary>
        public string Table { get; set; }

        public List<PatchRow> Rows { get; set; }
        public List<string> Files { get; set; }
    }

    /// <summary>The big conflicts window: every file, DB row and loc key a mod fights over, and who wins each one.</summary>
    public partial class ConflictsForm : Form
    {
        /// <summary>Cap per group, or the tree takes forever with big overhauls. "Copy Report" still has everything.</summary>
        private const int MaxItemsPerGroup = 2000;

        /// <summary>Rows/files we open for the values panel when a whole table or group is selected.</summary>
        private const int MaxDetailItems = 300;

        // Decoded tables of the packs we already looked into, so clicking around stays quick.
        private ConflictDetails details = new ConflictDetails(Schema.Rome2);

        /// <summary>Table layouts of the game the mods are for. Set it before ShowConflicts (Rome II if you don't).</summary>
        public Schema GameSchema { get; set; }

        private ConflictAnalysis analysis;
        private string modId;
        private IList<string> order;
        private Func<string, string> displayName;

        /// <summary>
        /// Called when the user picks winners: one request per winner/table (or per winner for files), all going into
        /// the same patch. Return true if the patch got written (we close the window then).
        /// </summary>
        public Func<List<PatchRequest>, bool> PatchRequested { get; set; }

        // Set while we tick nodes from code, so AfterCheck doesn't cascade or recount for every single node.
        private bool checkingFromCode;

        /// <summary>Called to take files back out of the patch. True if anything was removed.</summary>
        public Func<List<string>, bool> PatchRemoveRequested { get; set; }

        /// <summary>
        /// Called for "Fix inside this mod": gets the mod id, edits its pack so it stops losing rows. True if the pack
        /// was changed (we close the window then, the conflicts are different now).
        /// </summary>
        public Func<string, bool> InPackFixRequested { get; set; }

        /// <summary>Stored in each tree node's Tag so the right click menu knows what it's dealing with.</summary>
        private sealed class PatchTarget
        {
            public string OtherId;
            public string Table;
            public bool IsFiles;
            public bool Swapped;
            public List<KeyCollision> Collisions = new List<KeyCollision>();
            public List<string> Files = new List<string>();

            /// <summary>Everything in here is lost by this mod (orange). Mixed groups have it false.</summary>
            public bool AllLost;

            public int Count { get { return IsFiles ? Files.Count : Collisions.Count; } }
        }

        public ConflictsForm()
        {
            InitializeComponent();
            NativeMethods.SetCueBanner(txtFilter, Lang.T("Filter by pack, table, file or key…"));
            Theme.Apply(this);
            UiText.Attach(this);
        }

        public void ShowConflicts(ConflictAnalysis analysis, string modId, IList<string> order, Func<string, string> displayName, string focusOtherId)
        {
            this.analysis = analysis;
            this.modId = modId;
            this.order = order;
            this.displayName = displayName;
            details = new ConflictDetails(GameSchema ?? Schema.Rome2);
            ShowDetails(null);

            List<ConflictSummary> summaries = analysis.Summaries(modId, order);
            int conflicts = summaries.Count(summary => summary.IsConflict);
            Text = Lang.T("Conflicts: {0}", displayName(modId));
            lblSummary.Text = Lang.T("{0} conflicts with {1} enabled mod(s)", displayName(modId), conflicts)
                    + (summaries.Count > conflicts ? Lang.T(", and shares tables without collisions with {0} more.", summaries.Count - conflicts) : ".");

            BuildTree(string.Empty);

            if (focusOtherId != null)
            {
                TreeNode node = treeConflicts.Nodes.Cast<TreeNode>().FirstOrDefault(item => (item.Tag as string) == focusOtherId);
                if (node != null)
                {
                    node.Expand();
                    treeConflicts.SelectedNode = node;
                    node.EnsureVisible();
                }
            }
        }

        private void BuildTree(string filter)
        {
            // Filtering rebuilds the tree, so remember what was ticked and tick it again afterwards.
            HashSet<string> ticked = new HashSet<string>(AllNodes(treeConflicts.Nodes).Where(node => node.Checked).Select(node => node.FullPath), StringComparer.Ordinal);
            checkingFromCode = true;
            try
            {
                BuildTreeNodes(filter);
                if (ticked.Count > 0)
                {
                    foreach (TreeNode node in AllNodes(treeConflicts.Nodes).Where(node => ticked.Contains(node.FullPath)))
                    {
                        node.Checked = true;
                    }
                }
            }
            finally
            {
                checkingFromCode = false;
            }

            UpdateCheckedInfo();
        }

        private void BuildTreeNodes(string filter)
        {
            treeConflicts.BeginUpdate();
            treeConflicts.Nodes.Clear();
            var boldFont = new Font(treeConflicts.Font, FontStyle.Bold);
            string thisName = displayName(modId);

            foreach (ConflictSummary summary in analysis.Summaries(modId, order))
            {
                bool swapped;
                PairData data = analysis.Pair(modId, summary.OtherId, out swapped);
                if (data == null)
                {
                    continue;
                }

                string otherName = displayName(summary.OtherId);
                var modNode = new TreeNode(otherName + "   —   " + Lang.T("files: {0} · DB rows: {1} ({2} tables) · loc keys: {3}", summary.Files, summary.DbRows, summary.TablesWithCollisions, summary.LocKeys)
                        + " · " + Lang.T("identical (harmless): {0} · shared tables without collisions: {1}", summary.Identical, summary.CleanSharedTables) + "   —   " + Lang.T("wins {0}, loses {1}", summary.Wins, summary.Losses)
                        + (summary.DecidedByPatch > 0 ? "   —   " + Lang.T("{0} decided by your compatibility patch (your choice, not counted as lost)", summary.DecidedByPatch) : string.Empty))
                {
                    Tag = summary.OtherId,
                    NodeFont = boldFont,
                    ForeColor = !summary.IsConflict ? Theme.Current.SubText : summary.Losses > 0 ? Theme.Current.Lose : Theme.Current.Win,
                };

                bool modMatches = Matches(otherName, filter);

                // Whole files.
                if (data.Files.Count > 0)
                {
                    Winner winner = analysis.FileWinner(modId, summary.OtherId, order);
                    string winnerName = winner == Winner.This ? thisName : otherName;
                    var group = NewGroup(Lang.T("Overwritten files ({0})   —   used by the game: {1}", data.Files.Count, winnerName), winner);
                    group.Tag = new PatchTarget { OtherId = summary.OtherId, IsFiles = true, Files = data.Files.ToList(), AllLost = winner == Winner.Other };
                    string otherId = summary.OtherId;
                    AddLeaves(group, data.Files.Select(path => Leaf(path, path + "   →   " + winnerName, winner, new PatchTarget { OtherId = otherId, IsFiles = true, Files = new List<string> { path } })), filter, modMatches);
                    AddGroup(modNode, group);
                }

                // DB tables where rows collide.
                foreach (KeyValuePair<string, TableOverlap> table in data.Tables.Where(item => item.Value.Collisions.Count > 0))
                {
                    int wins = table.Value.Collisions.Count(collision => analysis.KeyWinner(modId, summary.OtherId, collision, swapped, order) == Winner.This);
                    int losses = table.Value.Collisions.Count - wins;
                    var group = NewGroup(Lang.T("DB table {0}: {1} colliding row(s)", table.Key, table.Value.Collisions.Count) + "   [" + FilesVs(table.Value, swapped) + "]   —   " + Lang.T("wins {0}, loses {1}", wins, losses),
                        losses > 0 ? Winner.Other : Winner.This);

                    group.Tag = new PatchTarget { OtherId = summary.OtherId, Table = table.Key, Swapped = swapped, Collisions = table.Value.Collisions, AllLost = wins == 0 };
                    AddLeaves(group, CollisionLeaves(table.Value.Collisions, swapped, summary.OtherId, table.Key, thisName, otherName), filter, modMatches || Matches(table.Key, filter));
                    AddGroup(modNode, group);
                }

                // Loc keys.
                if (data.Locs.Count > 0)
                {
                    int wins = data.Locs.Count(collision => analysis.KeyWinner(modId, summary.OtherId, collision, swapped, order) == Winner.This);
                    int losses = data.Locs.Count - wins;
                    var group = NewGroup(Lang.T("Loc keys: {0}", data.Locs.Count) + "   —   " + Lang.T("wins {0}, loses {1}", wins, losses), losses > 0 ? Winner.Other : Winner.This);
                    group.Tag = new PatchTarget { OtherId = summary.OtherId, Swapped = swapped, Collisions = data.Locs, AllLost = wins == 0 };
                    AddLeaves(group, CollisionLeaves(data.Locs, swapped, summary.OtherId, null, thisName, otherName), filter, modMatches);
                    AddGroup(modNode, group);
                }

                // Same row / loc key with the same values in both mods: nothing is lost, so it's grey and not a conflict.
                if (summary.Identical > 0)
                {
                    var group = new TreeNode(Lang.T("Identical in both mods ({0}): same values on both sides, harmless", summary.Identical)) { ForeColor = Theme.Current.SubText };
                    string otherId = summary.OtherId;
                    IEnumerable<TreeNode> leaves = data.Tables.Where(item => item.Value.Identical.Count > 0)
                        .SelectMany(item => item.Value.Identical.Select(collision => IdenticalLeaf(item.Key + ": " + collision.Key, otherId, item.Key, swapped, collision)))
                        .Concat(data.IdenticalLocs.Select(collision => IdenticalLeaf("loc: " + collision.Key, otherId, null, swapped, collision)));
                    AddLeaves(group, leaves, filter, modMatches);
                    AddGroup(modNode, group);
                }

                // Shared tables that merge fine. Just FYI.
                List<KeyValuePair<string, TableOverlap>> shared = data.Tables.Where(item => item.Value.Collisions.Count == 0 && item.Value.Identical.Count == 0).ToList();
                if (shared.Count > 0)
                {
                    var group = new TreeNode(Lang.T("Shared tables without collisions ({0}): these merge cleanly", shared.Count)) { ForeColor = Theme.Current.SubText };
                    AddLeaves(group, shared.Select(table => new TreeNode(table.Key + "   [" + FilesVs(table.Value, swapped) + "]") { ForeColor = Theme.Current.SubText }), filter, modMatches);
                    AddGroup(modNode, group);
                }

                // What a compatibility patch takes from this mod was the user's own choice: grey, and never ticked as "lost".
                if (summary.DecidedByPatch > 0)
                {
                    foreach (TreeNode node in AllNodes(modNode.Nodes).Where(node => node.ForeColor == Theme.Current.Lose))
                    {
                        node.ForeColor = Theme.Current.SubText;
                        var decided = node.Tag as PatchTarget;
                        if (decided != null)
                        {
                            decided.AllLost = false;
                        }
                    }
                }

                if (modNode.Nodes.Count > 0)
                {
                    treeConflicts.Nodes.Add(modNode);
                }
            }

            if (analysis.Errors.Count > 0)
            {
                var errors = new TreeNode(Lang.T("Files that couldn't be read and were skipped ({0})", analysis.Errors.Count)) { ForeColor = Theme.Current.Lose };
                AddLeaves(errors, analysis.Errors.Select(error => new TreeNode(error)), filter, false);
                if (errors.Nodes.Count > 0)
                {
                    treeConflicts.Nodes.Add(errors);
                }
            }

            if (string.IsNullOrEmpty(filter))
            {
                foreach (TreeNode node in treeConflicts.Nodes)
                {
                    node.Expand();
                }
            }
            else
            {
                treeConflicts.ExpandAll();
            }

            if (treeConflicts.Nodes.Count > 0)
            {
                treeConflicts.Nodes[0].EnsureVisible();
            }

            treeConflicts.EndUpdate();
        }

        private IEnumerable<TreeNode> CollisionLeaves(List<KeyCollision> collisions, bool swapped, string otherId, string table, string thisName, string otherName)
        {
            foreach (KeyCollision collision in collisions)
            {
                Winner winner = analysis.KeyWinner(modId, otherId, collision, swapped, order);
                string fileThis;
                string fileOther;
                ConflictAnalysis.CollisionFiles(collision, swapped, out fileThis, out fileOther);
                yield return Leaf(collision.Key, collision.Key + "   [" + fileThis + "  ↔  " + fileOther + "]   →   " + (winner == Winner.This ? thisName : otherName), winner,
                    new PatchTarget { OtherId = otherId, Table = table, Swapped = swapped, Collisions = new List<KeyCollision> { collision } });
            }
        }

        /// <summary>Grey leaf for a row that's the same in both mods. You can look at its values, but there's nothing to patch.</summary>
        private static TreeNode IdenticalLeaf(string text, string otherId, string table, bool swapped, KeyCollision collision)
        {
            return new TreeNode(text)
            {
                Tag = new DetailOnly { Target = new PatchTarget { OtherId = otherId, Table = table, Swapped = swapped, Collisions = new List<KeyCollision> { collision } } },
                ToolTipText = text,
                ForeColor = Theme.Current.SubText,
            };
        }

        /// <summary>Tag of nodes that can show their values in the bottom panel but can't go into a patch.</summary>
        private sealed class DetailOnly
        {
            public PatchTarget Target;
        }

        private void treeConflicts_AfterSelect(object sender, TreeViewEventArgs e)
        {
            ShowDetails(e.Node);
        }

        /// <summary>The node's target if it stands for exactly one overwritten file, the only thing we can open side by side.</summary>
        private static PatchTarget SingleFile(TreeNode node)
        {
            PatchTarget target = node == null ? null : node.Tag as PatchTarget;
            return target != null && target.IsFiles && target.Files.Count == 1 ? target : null;
        }

        private void btnViewFile_Click(object sender, EventArgs e)
        {
            ViewFile(treeConflicts.SelectedNode);
        }

        private void treeConflicts_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            ViewFile(e.Node);
        }

        /// <summary>Open the winner's and the loser's version of a file next to each other (picture or text).</summary>
        private void ViewFile(TreeNode node)
        {
            PatchTarget target = SingleFile(node);
            ModRef thisMod = analysis == null ? null : analysis.Mod(modId);
            ModRef otherMod = target == null || analysis == null ? null : analysis.Mod(target.OtherId);
            if (target == null || thisMod == null || otherMod == null)
            {
                return;
            }

            bool thisWins = analysis.FileWinner(modId, target.OtherId, order) == Winner.This;
            string path = target.Files[0];
            try
            {
                Cursor = Cursors.WaitCursor;
                byte[] mine = details.ReadFile(thisMod.PackPath, path);
                byte[] theirs = details.ReadFile(otherMod.PackPath, path);
                using (var form = new FileCompareForm())
                {
                    form.ShowFiles(path,
                        thisWins ? displayName(modId) : displayName(target.OtherId), thisWins ? mine : theirs,
                        thisWins ? displayName(target.OtherId) : displayName(modId), thisWins ? theirs : mine);
                    Cursor = Cursors.Default;
                    form.ShowDialog(this);
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, Lang.T("Could not open the file: {0}", error.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void chkOnlyDifferences_CheckedChanged(object sender, EventArgs e)
        {
            ShowDetails(treeConflicts.SelectedNode);
        }

        /// <summary>
        /// Fill the panel at the bottom with what the two mods really have for the selected node: every column of a
        /// colliding row, the text of a loc key, or the size of a file, winner next to loser.
        /// </summary>
        private void ShowDetails(TreeNode node)
        {
            gridDetail.Rows.Clear();
            btnViewFile.Enabled = SingleFile(node) != null;
            PatchTarget target = node == null ? null : node.Tag as PatchTarget;
            DetailOnly detailOnly = node == null ? null : node.Tag as DetailOnly;
            if (target == null && detailOnly != null)
            {
                target = detailOnly.Target;
            }

            if (target == null || analysis == null)
            {
                lblDetail.Text = Lang.T("Select a row, a table, loc keys or a file above to see what each mod puts there.");
                return;
            }

            ModRef thisMod = analysis.Mod(modId);
            ModRef otherMod = analysis.Mod(target.OtherId);
            if (thisMod == null || otherMod == null)
            {
                lblDetail.Text = Lang.T("One of the two mods isn't enabled any more.");
                return;
            }

            string thisName = displayName(modId);
            string otherName = displayName(target.OtherId);
            bool onlyDifferences = chkOnlyDifferences.Checked;
            int shown = 0;
            int identical = 0;

            // Rows that are the same in both mods, kept aside: if nothing differs at all we show them anyway,
            // an empty panel would just look broken.
            var same = new List<Tuple<List<ValueDifference>, string, bool>>();
            try
            {
                Cursor = Cursors.WaitCursor;
                if (target.IsFiles)
                {
                    bool thisWins = analysis.FileWinner(modId, target.OtherId, order) == Winner.This;
                    foreach (string path in target.Files.Take(MaxDetailItems))
                    {
                        // Files are few columns anyway, so they're always shown in full.
                        AddDetailRows(details.CompareFile(thisWins ? thisMod.PackPath : otherMod.PackPath, thisWins ? otherMod.PackPath : thisMod.PackPath, path), thisWins ? thisName : otherName, thisWins, false);
                        shown++;
                    }
                }
                else
                {
                    foreach (KeyCollision collision in target.Collisions.Take(MaxDetailItems))
                    {
                        bool thisWins = analysis.KeyWinner(modId, target.OtherId, collision, target.Swapped, order) == Winner.This;
                        string fileThis;
                        string fileOther;
                        ConflictAnalysis.CollisionFiles(collision, target.Swapped, out fileThis, out fileOther);
                        List<ValueDifference> values = details.CompareRow(
                            thisWins ? thisMod.PackPath : otherMod.PackPath, thisWins ? fileThis : fileOther,
                            thisWins ? otherMod.PackPath : thisMod.PackPath, thisWins ? fileOther : fileThis,
                            target.Table, collision.Key);

                        shown++;
                        if (values.All(value => !value.Differs))
                        {
                            identical++;
                            if (onlyDifferences)
                            {
                                same.Add(Tuple.Create(values, thisWins ? thisName : otherName, thisWins));
                                continue;
                            }
                        }

                        AddDetailRows(values, thisWins ? thisName : otherName, thisWins, onlyDifferences);
                    }

                    if (gridDetail.Rows.Count == 0)
                    {
                        foreach (Tuple<List<ValueDifference>, string, bool> row in same)
                        {
                            AddDetailRows(row.Item1, row.Item2, row.Item3, false);
                        }

                        same.Clear();
                    }
                }
            }
            catch (Exception error)
            {
                lblDetail.Text = Lang.T("Could not read the values: {0}", error.Message);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            int total = target.Count;
            string what = target.IsFiles ? Lang.T("file(s)") : target.Table != null ? Lang.T("row(s) of {0}", target.Table) : Lang.T("loc key(s)");
            lblDetail.Text = thisName + "  ↔  " + otherName + "   ·   " + (shown < total ? Lang.T("{0} of {1}", shown, total) : shown.ToString()) + " " + what
                + (target.IsFiles ? string.Empty
                        : identical == shown && shown > 0 ? "   ·   " + Lang.T("same values in both mods: harmless, nothing really changes")
                        : "   ·   " + Lang.T("{0} identical in both mods", identical) + (same.Count > 0 ? " " + Lang.T("(hidden)") : string.Empty));
        }

        private void AddDetailRows(List<ValueDifference> values, string winnerName, bool thisWins, bool onlyDifferences)
        {
            foreach (ValueDifference value in values)
            {
                if (onlyDifferences && !value.Differs)
                {
                    continue;
                }

                int index = gridDetail.Rows.Add(value.Key, value.Column, winnerName, value.WinnerValue, value.LoserValue);
                DataGridViewRow row = gridDetail.Rows[index];
                row.Cells[2].Style.ForeColor = thisWins ? Theme.Current.Win : Theme.Current.Lose;
                if (value.Differs)
                {
                    row.Cells[3].Style.ForeColor = Theme.Current.Win;
                    row.Cells[4].Style.ForeColor = Theme.Current.Lose;
                }
                else
                {
                    row.Cells[3].Style.ForeColor = Theme.Current.SubText;
                    row.Cells[4].Style.ForeColor = Theme.Current.SubText;
                }
            }
        }

        private static TreeNode NewGroup(string text, Winner side)
        {
            return new TreeNode(text) { ForeColor = side == Winner.This ? Theme.Current.Win : Theme.Current.Lose };
        }

        private static TreeNode Leaf(string key, string text, Winner side, PatchTarget target)
        {
            target.AllLost = side == Winner.Other;
            return new TreeNode(text)
            {
                Tag = target,
                ToolTipText = text,
                ForeColor = side == Winner.This ? Theme.Current.Win : Theme.Current.Lose,
            };
        }

        /// <summary>Add the children that match the filter (all of them if the parent already matched), up to the cap.</summary>
        private static void AddLeaves(TreeNode group, IEnumerable<TreeNode> leaves, string filter, bool parentMatches)
        {
            bool groupMatches = parentMatches || Matches(group.Text, filter);
            int total = 0;
            foreach (TreeNode leaf in leaves)
            {
                if (!groupMatches && !Matches(leaf.Text, filter))
                {
                    continue;
                }

                total++;
                if (total <= MaxItemsPerGroup)
                {
                    group.Nodes.Add(leaf);
                }
            }

            if (total > MaxItemsPerGroup)
            {
                group.Nodes.Add(new TreeNode(Lang.T("… and {0} more. Use \"Copy Report\" to get the full list.", total - MaxItemsPerGroup)) { ForeColor = Theme.Current.SubText });
            }
        }

        private static void AddGroup(TreeNode modNode, TreeNode group)
        {
            if (group.Nodes.Count > 0)
            {
                modNode.Nodes.Add(group);
            }
        }

        private static bool Matches(string text, string filter)
        {
            return string.IsNullOrEmpty(filter) || text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string FilesVs(TableOverlap overlap, bool swapped)
        {
            SortedSet<string> filesThis = swapped ? overlap.FilesB : overlap.FilesA;
            SortedSet<string> filesOther = swapped ? overlap.FilesA : overlap.FilesB;
            Func<SortedSet<string>, string> join = files => string.Join(", ", files.Select(path => path.Substring(path.LastIndexOf('/') + 1)));
            return join(filesThis) + "  ↔  " + join(filesOther);
        }

        // ---- Choosing winners ----

        private void treeConflicts_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            // TreeView doesn't select on right click by default, which is confusing. Fix that.
            if (e.Button == MouseButtons.Right)
            {
                treeConflicts.SelectedNode = e.Node;
            }
        }

        private void contextTree_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // The menu can show up before the node gets selected, so look at what's under the mouse instead.
            TreeNode node = treeConflicts.GetNodeAt(treeConflicts.PointToClient(Cursor.Position));
            if (node != null)
            {
                treeConflicts.SelectedNode = node;
            }

            PatchTarget target = treeConflicts.SelectedNode != null ? treeConflicts.SelectedNode.Tag as PatchTarget : null;
            if (target == null || PatchRequested == null)
            {
                e.Cancel = true;
                return;
            }

            string items = target.Count + " " + (target.IsFiles ? Lang.T("file(s)") : target.Table != null ? Lang.T("row(s)") : Lang.T("loc key(s)"));
            SetupMenuItem(menuMakeThisWin, modId, target.OtherId, target, items);
            SetupMenuItem(menuMakeOtherWin, target.OtherId, modId, target, items);

            // "Remove from patch" only makes sense when the patch is one of the two sides.
            bool patchInvolved = IsPatch(modId) || IsPatch(target.OtherId);
            menuRemoveFromPatch.Visible = patchInvolved && PatchRemoveRequested != null;
            menuRemoveFromPatch.Text = target.IsFiles ? Lang.T("Remove these files from the compatibility patch") : Lang.T("Remove the patch file with these rows (all its rows)");
        }

        private void SetupMenuItem(ToolStripMenuItem item, string winnerId, string loserId, PatchTarget target, string items)
        {
            item.Text = Lang.T("Make {0} win  ({1})", displayName(winnerId), items);
            item.Enabled = true;
            item.ToolTipText = Lang.T("Copies them into the compatibility patch, which then wins over both mods. The mods aren't changed.");

            ModRef winner = analysis.Mod(winnerId);
            ModRef loser = analysis.Mod(loserId);
            if (IsPatch(winnerId))
            {
                item.Enabled = false;
                item.Text += "  —  " + Lang.T("this is the patch already");
            }
            else if (target.IsFiles && loser != null && loser.IsMovie && (winner == null || !winner.IsMovie))
            {
                // The patch is a normal mod pack, so on whole files it can never beat a movie pack. Don't offer it.
                item.Enabled = false;
                item.Text += "  —  " + Lang.T("movie packs always win files: make it a normal mod first");
            }
        }

        private bool IsPatch(string id)
        {
            // The patch can be renamed, so ask the analysis which pack it is instead of trusting the default name.
            return analysis != null && analysis.IsPatch(id);
        }

        private void menuRemoveFromPatch_Click(object sender, EventArgs e)
        {
            var target = treeConflicts.SelectedNode != null ? treeConflicts.SelectedNode.Tag as PatchTarget : null;
            if (target == null || PatchRemoveRequested == null)
            {
                return;
            }

            bool patchIsThis = IsPatch(modId);
            List<string> paths = target.IsFiles
                ? target.Files.ToList()
                : target.Collisions.Select(collision =>
                {
                    string fileThis;
                    string fileOther;
                    ConflictAnalysis.CollisionFiles(collision, target.Swapped, out fileThis, out fileOther);
                    return patchIsThis ? fileThis : fileOther;
                }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (PatchRemoveRequested(paths))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void menuMakeThisWin_Click(object sender, EventArgs e)
        {
            RequestPatch(true);
        }

        private void menuMakeOtherWin_Click(object sender, EventArgs e)
        {
            RequestPatch(false);
        }

        private void RequestPatch(bool thisWins)
        {
            var target = treeConflicts.SelectedNode != null ? treeConflicts.SelectedNode.Tag as PatchTarget : null;
            if (target == null || PatchRequested == null)
            {
                return;
            }

            if (PatchRequested(new List<PatchRequest> { BuildRequest(target, thisWins) }))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private PatchRequest BuildRequest(PatchTarget target, bool thisWins)
        {
            var request = new PatchRequest
            {
                WinnerId = thisWins ? modId : target.OtherId,
                Table = target.Table,
            };

            if (target.IsFiles)
            {
                request.Files = target.Files.ToList();
            }
            else
            {
                request.Rows = target.Collisions.Select(collision =>
                {
                    string fileThis;
                    string fileOther;
                    ConflictAnalysis.CollisionFiles(collision, target.Swapped, out fileThis, out fileOther);
                    return new PatchRow(collision.Key, thisWins ? fileThis : fileOther);
                }).ToList();
            }

            return request;
        }

        /// <summary>Why a target can't be patched with this winner, or null if it's fine.</summary>
        private string CantPatch(PatchTarget target, bool thisWins)
        {
            string winnerId = thisWins ? modId : target.OtherId;
            string loserId = thisWins ? target.OtherId : modId;
            if (IsPatch(winnerId))
            {
                return Lang.T("the patch already wins");
            }

            ModRef winner = analysis.Mod(winnerId);
            ModRef loser = analysis.Mod(loserId);
            if (target.IsFiles && loser != null && loser.IsMovie && (winner == null || !winner.IsMovie))
            {
                return Lang.T("a movie pack wins those files");
            }

            return null;
        }

        // ---- Several at once (check boxes) ----

        private static IEnumerable<TreeNode> AllNodes(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                yield return node;
                foreach (TreeNode child in AllNodes(node.Nodes))
                {
                    yield return child;
                }
            }
        }

        /// <summary>
        /// Ticked things to patch. A ticked group (say a whole DB table) counts once, its ticked rows aren't added
        /// again on top of it.
        /// </summary>
        private List<PatchTarget> CheckedTargets()
        {
            var targets = new List<PatchTarget>();
            CollectChecked(treeConflicts.Nodes, targets);
            return targets;
        }

        private static void CollectChecked(TreeNodeCollection nodes, List<PatchTarget> targets)
        {
            foreach (TreeNode node in nodes)
            {
                var target = node.Tag as PatchTarget;
                if (node.Checked && target != null)
                {
                    targets.Add(target);
                    continue;
                }

                CollectChecked(node.Nodes, targets);
            }
        }

        private void treeConflicts_AfterCheck(object sender, TreeViewEventArgs e)
        {
            if (checkingFromCode)
            {
                return;
            }

            // Ticking a mod or a table ticks everything under it.
            checkingFromCode = true;
            try
            {
                foreach (TreeNode child in AllNodes(e.Node.Nodes))
                {
                    child.Checked = e.Node.Checked;
                }
            }
            finally
            {
                checkingFromCode = false;
            }

            UpdateCheckedInfo();
        }

        private void UpdateCheckedInfo()
        {
            List<PatchTarget> targets = CheckedTargets();
            int rows = targets.Where(target => !target.IsFiles).Sum(target => target.Count);
            int files = targets.Where(target => target.IsFiles).Sum(target => target.Count);
            lblChecked.Text = targets.Count == 0
                ? Lang.T("Tick to patch several")
                : Lang.T("{0} row(s)/key(s) + {1} file(s) ticked", rows, files);
            btnPatchThisWins.Enabled = targets.Count > 0 && PatchRequested != null;
            btnPatchOthersWin.Enabled = btnPatchThisWins.Enabled;
            if (displayName != null)
            {
                toolTip.SetToolTip(btnPatchThisWins, Lang.T("Every ticked conflict: {0} wins. All copied into the compatibility patch in one go.", displayName(modId)));
            }
        }

        private void btnPatchThisWins_Click(object sender, EventArgs e)
        {
            PatchChecked(true);
        }

        private void btnPatchOthersWin_Click(object sender, EventArgs e)
        {
            PatchChecked(false);
        }

        /// <summary>The legend behind "How conflicts work", in HelpForm's little markup (see there). One text per line, each translated on its own.</summary>
        private static string LegendText
        {
            get
            {
                return string.Join("\n", new[]
                {
                    Lang.T("# How conflicts work"),
                    Lang.T("## Colours"),
                    Lang.T("- [g]■ Green[/] | this mod [g]wins[/]: the game uses its version."),
                    Lang.T("- [o]■ Orange[/] | this mod [o]loses[/]: the game uses the other mod's version and ignores this one."),
                    Lang.T("- [x]■ Grey[/] | nothing is lost: same values in both mods, or tables that simply merge."),
                    Lang.T("## The game has two different rules"),
                    Lang.T("That's what confuses everybody: files and rows are decided in two different ways."),
                    Lang.T("## 1.  Whole files"),
                    Lang.T("Two packs contain a file with the [b]same path and name[/]: a script, a texture, an xml, an animation, or a table file with the very same name. The game loads only [b]one[/] of them."),
                    Lang.T("- [a]Who wins[/] | the pack that is [b]higher in the load order[/]. Movie packs always come before everything."),
                    Lang.T("- [a]How to fix[/] | move the mod up or down, or copy the file you want into a compatibility patch."),
                    Lang.T("## 2.  DB rows"),
                    Lang.T("Two mods add their own file to the same table ([b]different file names[/]) and both files contain a row with the same key. The game loads [b]both[/] files and merges them, but that one row can only come from one."),
                    Lang.T("- [a]Who wins[/] | the file whose [b]name comes first in alphabetical order[/]:   !   before   @   before   _   before letters."),
                    Lang.T("- [o]Careful[/] | the load order does [b]not[/] matter here. A mod at the bottom of the list can beat one at the top."),
                    Lang.T("- [a]How to fix[/] | a compatibility patch, or \"Fix inside this mod\"."),
                    Lang.T("## 3.  Loc keys (texts)"),
                    Lang.T("Same rule as DB rows: the loc file whose name sorts first wins the key."),
                    Lang.T("## Not real conflicts"),
                    Lang.T("- [x]Decided by your compatibility patch[/] | when you make a patch, the mod you chose wins and stops showing those items as lost. The other mod now gives them up to the patch: that was your choice, so it's grey and not counted as lost either."),
                    Lang.T("- [x]Identical in both mods[/] | both mods have the row or text with exactly the same values. Whoever wins, the game sees the same thing."),
                    Lang.T("- [x]Shared tables without collisions[/] | both mods add rows to the same table, but different rows. They merge fine."),
                    Lang.T("## What you can do in this window"),
                    Lang.T("- Click anything | the panel at the bottom shows the [g]winning value[/] next to the [o]losing one[/], column by column."),
                    Lang.T("- Double-click a file | opens both versions side by side: pictures, scripts, xml."),
                    Lang.T("- Right click | \"make this mod win\" or \"make the other win\": copies those rows or files into a new compatibility patch pack. The mods themselves aren't changed."),
                    Lang.T("- Tick + patch buttons | the same for many conflicts at once. \"Tick all lost\" ticks everything [o]orange[/]."),
                    Lang.T("- Fix inside this mod | no patch pack: renames this mod's own table and loc files inside its pack, with ! in front, so they sort first and win their rows against every mod. Only the names change and a copy of the pack is kept. It can't fix whole files (rule 1), and it skips files that replace a whole table on purpose."),
                    });
                }
            }

        private void btnLegend_Click(object sender, EventArgs e)
        {
            HelpForm.ShowPage(this, Lang.T("How conflicts work"), LegendText);
        }

        private void btnFixInMod_Click(object sender, EventArgs e)
        {
            if (InPackFixRequested != null && InPackFixRequested(modId))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void btnCheckLost_Click(object sender, EventArgs e)
        {
            // Only what this mod loses. A group that's all orange gets ticked whole (that also covers rows past the
            // 2000 shown); in mixed groups we tick the orange rows one by one and leave the green ones alone.
            checkingFromCode = true;
            try
            {
                foreach (TreeNode node in AllNodes(treeConflicts.Nodes))
                {
                    node.Checked = false;
                }

                foreach (TreeNode modNode in treeConflicts.Nodes)
                {
                    foreach (TreeNode group in modNode.Nodes)
                    {
                        var target = group.Tag as PatchTarget;
                        if (target == null)
                        {
                            continue;
                        }

                        if (target.AllLost)
                        {
                            group.Checked = true;
                            foreach (TreeNode leaf in group.Nodes)
                            {
                                leaf.Checked = true;
                            }

                            continue;
                        }

                        foreach (TreeNode leaf in group.Nodes)
                        {
                            var leafTarget = leaf.Tag as PatchTarget;
                            leaf.Checked = leafTarget != null && leafTarget.AllLost;
                        }
                    }
                }
            }
            finally
            {
                checkingFromCode = false;
            }

            UpdateCheckedInfo();
        }

        private void btnClearChecks_Click(object sender, EventArgs e)
        {
            checkingFromCode = true;
            try
            {
                foreach (TreeNode node in AllNodes(treeConflicts.Nodes).Where(node => node.Checked))
                {
                    node.Checked = false;
                }
            }
            finally
            {
                checkingFromCode = false;
            }

            UpdateCheckedInfo();
        }

        /// <summary>Everything ticked goes into the patch in one go, with one rescan at the end.</summary>
        private void PatchChecked(bool thisWins)
        {
            List<PatchTarget> targets = CheckedTargets();
            if (targets.Count == 0 || PatchRequested == null)
            {
                return;
            }

            var skipped = new List<string>();
            var usable = new List<PatchTarget>();
            foreach (PatchTarget target in targets)
            {
                string reason = CantPatch(target, thisWins);
                if (reason != null)
                {
                    skipped.Add((target.IsFiles ? target.Count + " " + Lang.T("file(s)") : target.Table ?? Lang.T("loc keys")) + " vs " + displayName(target.OtherId) + ": " + reason);
                }
                else
                {
                    usable.Add(target);
                }
            }

            if (usable.Count == 0)
            {
                MessageBox.Show(this, Lang.T("None of the ticked conflicts can be patched that way:") + "\n\n" + string.Join("\n", skipped.Take(15)), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // One request per winner + table (or per winner for files), so each patch file is written once.
            List<PatchRequest> requests = usable
                .Select(target => BuildRequest(target, thisWins))
                .GroupBy(request => (request.WinnerId + "|" + (request.Files != null ? "<files>" : request.Table ?? "<loc>")).ToLowerInvariant())
                .Select(group => new PatchRequest
                {
                    WinnerId = group.First().WinnerId,
                    Table = group.First().Table,
                    Files = group.First().Files != null ? group.SelectMany(request => request.Files).Distinct(StringComparer.OrdinalIgnoreCase).ToList() : null,
                    Rows = group.First().Rows != null ? group.SelectMany(request => request.Rows).GroupBy(row => row.Key + "|" + row.SourceFile).Select(same => same.First()).ToList() : null,
                })
                .ToList();

            int rows = requests.Where(request => request.Rows != null).Sum(request => request.Rows.Count);
            int files = requests.Where(request => request.Files != null).Sum(request => request.Files.Count);
            string winners = thisWins ? displayName(modId) : string.Join(", ", requests.Select(request => request.WinnerId).Distinct(StringComparer.OrdinalIgnoreCase).Select(displayName));
            string question = Lang.T("Copy {0} row(s)/key(s) and {1} file(s) into the compatibility patch?", rows, files) + "\n\n" + Lang.T("Winner: {0}", winners)
                    + (skipped.Count > 0 ? "\n\n" + Lang.T("Skipped ({0}):", skipped.Count) + "\n" + string.Join("\n", skipped.Take(10)) + (skipped.Count > 10 ? "\n…" : string.Empty) : string.Empty);
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return;
            }

            if (PatchRequested(requests))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void txtFilter_TextChanged(object sender, EventArgs e)
        {
            filterTimer.Stop();
            filterTimer.Start();
        }

        private void filterTimer_Tick(object sender, EventArgs e)
        {
            filterTimer.Stop();
            BuildTree(txtFilter.Text.Trim());
        }

        private void btnExpandAll_Click(object sender, EventArgs e)
        {
            treeConflicts.ExpandAll();
            if (treeConflicts.Nodes.Count > 0) treeConflicts.Nodes[0].EnsureVisible();
        }

        private void btnCollapseAll_Click(object sender, EventArgs e)
        {
            treeConflicts.CollapseAll();
        }

        private void btnCopyReport_Click(object sender, EventArgs e)
        {
            Clipboard.SetText(BuildReport());
            btnCopyReport.Text = Lang.T("Copied!");
        }

        /// <summary>The full report as plain text, no caps, for pasting in Discord or wherever.</summary>
        private string BuildReport()
        {
            string thisName = displayName(modId);
            var report = new StringBuilder();
            report.AppendLine("Conflicts report: " + thisName);
            report.AppendLine("Rules: overwritten files -> pack higher in the load order wins (movie packs first). DB rows / loc keys -> table file whose name sorts first wins.");
            foreach (string error in analysis.Errors)
            {
                report.AppendLine("Skipped: " + error);
            }

            foreach (ConflictSummary summary in analysis.Summaries(modId, order))
            {
                bool swapped;
                PairData data = analysis.Pair(modId, summary.OtherId, out swapped);
                if (data == null)
                {
                    continue;
                }

                string otherName = displayName(summary.OtherId);
                report.AppendLine();
                report.AppendLine("=== " + otherName + " ===");
                report.AppendLine("files: " + summary.Files + " | DB rows: " + summary.DbRows + " (" + summary.TablesWithCollisions + " tables) | loc keys: " + summary.LocKeys
                    + " | identical (harmless): " + summary.Identical + " | shared tables without collisions: " + summary.CleanSharedTables + " | wins: " + summary.Wins + " | loses: " + summary.Losses);

                if (data.Files.Count > 0)
                {
                    string winner = analysis.FileWinner(modId, summary.OtherId, order) == Winner.This ? thisName : otherName;
                    report.AppendLine("-- Overwritten files (used by the game: " + winner + ")");
                    foreach (string path in data.Files)
                    {
                        report.AppendLine("   " + path);
                    }
                }

                foreach (KeyValuePair<string, TableOverlap> table in data.Tables)
                {
                    if (table.Value.Collisions.Count == 0)
                    {
                        report.AppendLine("-- Shared table without collisions: " + table.Key + " [" + FilesVs(table.Value, swapped) + "]");
                        continue;
                    }

                    report.AppendLine("-- DB table " + table.Key + ": " + table.Value.Collisions.Count + " colliding rows [" + FilesVs(table.Value, swapped) + "]");
                    foreach (KeyCollision collision in table.Value.Collisions)
                    {
                        string winner = analysis.KeyWinner(modId, summary.OtherId, collision, swapped, order) == Winner.This ? thisName : otherName;
                        report.AppendLine("   " + collision.Key + " -> " + winner);
                    }
                }

                if (data.Locs.Count > 0)
                {
                    report.AppendLine("-- Loc keys: " + data.Locs.Count);
                    foreach (KeyCollision collision in data.Locs)
                    {
                        string fileThis;
                        string fileOther;
                        ConflictAnalysis.CollisionFiles(collision, swapped, out fileThis, out fileOther);
                        string winner = analysis.KeyWinner(modId, summary.OtherId, collision, swapped, order) == Winner.This ? thisName : otherName;
                        report.AppendLine("   " + collision.Key + " [" + fileThis + " <-> " + fileOther + "] -> " + winner);
                    }
                }
            }

            return report.ToString();
        }
    }
}
