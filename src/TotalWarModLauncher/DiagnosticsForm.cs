using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Diagnostics;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    /// <summary>
    /// Results of the mod check: one branch per mod with problems, worst first, each problem with the why and a few
    /// concrete examples. Read only, the fixing happens elsewhere (update the mod, deactivate it, ask the author).
    /// </summary>
    public partial class DiagnosticsForm : Form
    {
        private DiagnosticsResult result;
        private IList<string> order;
        private Func<string, string> displayName;

        public DiagnosticsForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            UiText.Attach(this);
        }

        /// <param name="order">Active mods in load order, so the tree follows the same order as the main list.</param>
        public void ShowResult(DiagnosticsResult result, IList<string> order, Func<string, string> displayName, string focusModId)
        {
            this.result = result;
            this.order = order;
            this.displayName = displayName;

            int errors = result.Issues.Count(issue => issue.Severity == Severity.Error);
            int warnings = result.Issues.Count(issue => issue.Severity == Severity.Warning);
            int mods = result.Issues.Where(issue => issue.Severity != Severity.Info).Select(issue => issue.ModId).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            lblSummary.Text = errors + warnings == 0
                ? Lang.T("No crash risks found in the {0} active mod(s).", order.Count)
                : Lang.T("{0} likely crash(es) and {1} possible problem(s) in {2} of the {3} active mod(s).", errors, warnings, mods, order.Count);
            lblSummary.ForeColor = errors > 0 ? Theme.Current.Danger : warnings > 0 ? Theme.Current.Lose : Theme.Current.Win;

            BuildTree();

            if (focusModId != null)
            {
                TreeNode node = treeIssues.Nodes.Cast<TreeNode>().FirstOrDefault(item => string.Equals(item.Tag as string, focusModId, StringComparison.OrdinalIgnoreCase));
                if (node != null)
                {
                    node.ExpandAll();
                    treeIssues.SelectedNode = node;
                    node.EnsureVisible();
                }
            }
        }

        private void BuildTree()
        {
            treeIssues.BeginUpdate();
            treeIssues.Nodes.Clear();
            var bold = new Font(treeIssues.Font, FontStyle.Bold);
            bool showInfo = chkShowInfo.Checked;

            foreach (IGrouping<string, ModIssue> mod in result.Issues
                .Where(issue => showInfo || issue.Severity != Severity.Info)
                .GroupBy(issue => issue.ModId, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Max(issue => issue.Severity))
                .ThenBy(group => Position(group.Key)))
            {
                Severity worst = mod.Max(issue => issue.Severity);
                int position = Position(mod.Key);
                var modNode = new TreeNode((position < int.MaxValue ? "#" + (position + 1) + "  " : string.Empty) + displayName(mod.Key) + "   —   " + Count(mod))
                {
                    Tag = mod.Key,
                    NodeFont = bold,
                    ForeColor = ColorOf(worst),
                };

                // Same kind of problem in many tables (an old mod has lots of outdated tables): group them so the
                // tree stays readable.
                foreach (IGrouping<string, ModIssue> kind in mod.GroupBy(issue => issue.Kind).OrderByDescending(group => group.Max(issue => issue.Severity)))
                {
                    List<ModIssue> issues = kind.ToList();
                    TreeNode parent = modNode;
                    if (issues.Count > 1)
                    {
                        parent = new TreeNode(kind.Key + " (" + issues.Count + ")   —   " + issues[0].Detail)
                        {
                            ForeColor = ColorOf(kind.Max(issue => issue.Severity)),
                            ToolTipText = issues[0].Detail,
                        };
                        modNode.Nodes.Add(parent);
                    }

                    foreach (ModIssue issue in issues)
                    {
                        var node = new TreeNode((issues.Count > 1 ? string.Empty : issue.Kind + ":  ") + issue.Title)
                        {
                            ForeColor = ColorOf(issue.Severity),
                            ToolTipText = issue.Detail,
                        };

                        if (issues.Count == 1)
                        {
                            node.Nodes.Add(new TreeNode(Lang.T("Why it matters: {0}", issue.Detail)) { ForeColor = Theme.Current.SubText, ToolTipText = issue.Detail });
                        }

                        if (!string.IsNullOrEmpty(issue.FilePath))
                        {
                            node.Nodes.Add(new TreeNode(Lang.T("File: {0}", issue.FilePath)) { ForeColor = Theme.Current.SubText });
                        }

                        foreach (string example in issue.Examples)
                        {
                            node.Nodes.Add(new TreeNode(example) { ForeColor = Theme.Current.SubText });
                        }

                        parent.Nodes.Add(node);
                    }
                }

                treeIssues.Nodes.Add(modNode);
                modNode.Expand();
            }

            if (result.Notes.Count > 0)
            {
                var notes = new TreeNode(Lang.T("Couldn't check everything ({0})", result.Notes.Count)) { ForeColor = Theme.Current.SubText };
                foreach (string note in result.Notes)
                {
                    notes.Nodes.Add(new TreeNode(note) { ForeColor = Theme.Current.SubText });
                }

                treeIssues.Nodes.Add(notes);
            }

            if (treeIssues.Nodes.Count == 0)
            {
                treeIssues.Nodes.Add(new TreeNode(Lang.T("Nothing to report. If the game still crashes, it's probably something these checks can't see: scripts, models, or simply too many big mods together.")) { ForeColor = Theme.Current.Win });
            }

            if (treeIssues.Nodes.Count > 0)
            {
                treeIssues.Nodes[0].EnsureVisible();
            }

            treeIssues.EndUpdate();
        }

        private int Position(string modId)
        {
            int index = order.ToList().FindIndex(id => string.Equals(id, modId, StringComparison.OrdinalIgnoreCase));
            return index < 0 ? int.MaxValue : index;
        }

        private static string Count(IEnumerable<ModIssue> issues)
        {
            int errors = issues.Count(issue => issue.Severity == Severity.Error);
            int warnings = issues.Count(issue => issue.Severity == Severity.Warning);
            int infos = issues.Count(issue => issue.Severity == Severity.Info);
            var parts = new List<string>();
            if (errors > 0) parts.Add(Lang.T("{0} likely crash(es)", errors));
            if (warnings > 0) parts.Add(Lang.T("{0} possible problem(s)", warnings));
            if (infos > 0) parts.Add(Lang.T("{0} note(s)", infos));
            return string.Join(", ", parts);
        }

        private static Color ColorOf(Severity severity)
        {
            return severity == Severity.Error ? Theme.Current.Danger : severity == Severity.Warning ? Theme.Current.Lose : Theme.Current.SubText;
        }

        private void chkShowInfo_CheckedChanged(object sender, EventArgs e)
        {
            if (result != null)
            {
                BuildTree();
            }
        }

        private void btnExpandAll_Click(object sender, EventArgs e)
        {
            treeIssues.ExpandAll();
            if (treeIssues.Nodes.Count > 0) treeIssues.Nodes[0].EnsureVisible();
        }

        private void btnCollapseAll_Click(object sender, EventArgs e)
        {
            treeIssues.CollapseAll();
        }

        private void btnCopyReport_Click(object sender, EventArgs e)
        {
            Clipboard.SetText(BuildReport());
            btnCopyReport.Text = Lang.T("Copied!");
        }

        /// <summary>Plain text, everything included, for asking for help somewhere.</summary>
        private string BuildReport()
        {
            var report = new StringBuilder();
            report.AppendLine("Mod check: " + lblSummary.Text);
            report.AppendLine();
            foreach (IGrouping<string, ModIssue> mod in result.Issues.GroupBy(issue => issue.ModId, StringComparer.OrdinalIgnoreCase).OrderBy(group => Position(group.Key)))
            {
                report.AppendLine("== " + displayName(mod.Key) + " (" + mod.Key + ")");
                foreach (ModIssue issue in mod)
                {
                    report.AppendLine("  [" + issue.Severity + "] " + issue.Kind + ": " + issue.Title + (issue.FilePath != null ? "  (" + issue.FilePath + ")" : string.Empty));
                    foreach (string example in issue.Examples)
                    {
                        report.AppendLine("      " + example);
                    }
                }

                report.AppendLine();
            }

            foreach (string note in result.Notes)
            {
                report.AppendLine("Note: " + note);
            }

            return report.ToString();
        }
    }
}
