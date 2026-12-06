namespace TotalWarModLauncher
{
    partial class ConflictsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.Windows.Forms.DataGridViewCellStyle gridDetailStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle gridDetailStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle gridDetailStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            this.lblSummary = new System.Windows.Forms.Label();
            this.lblRules = new System.Windows.Forms.Label();
            this.txtFilter = new System.Windows.Forms.TextBox();
            this.treeConflicts = new System.Windows.Forms.TreeView();
            this.panelButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnClose = new System.Windows.Forms.Button();
            this.btnCopyReport = new System.Windows.Forms.Button();
            this.btnCollapseAll = new System.Windows.Forms.Button();
            this.btnExpandAll = new System.Windows.Forms.Button();
            this.filterTimer = new System.Windows.Forms.Timer(this.components);
            this.contextTree = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.btnPatchThisWins = new System.Windows.Forms.Button();
            this.btnPatchOthersWin = new System.Windows.Forms.Button();
            this.btnClearChecks = new System.Windows.Forms.Button();
            this.btnCheckLost = new System.Windows.Forms.Button();
            this.btnFixInMod = new System.Windows.Forms.Button();
            this.btnLegend = new System.Windows.Forms.Button();
            this.lblChecked = new System.Windows.Forms.Label();
            this.menuMakeThisWin = new System.Windows.Forms.ToolStripMenuItem();
            this.menuMakeOtherWin = new System.Windows.Forms.ToolStripMenuItem();
            this.menuRemoveFromPatch = new System.Windows.Forms.ToolStripMenuItem();
            this.splitterDetail = new System.Windows.Forms.Splitter();
            this.panelDetail = new System.Windows.Forms.Panel();
            this.gridDetail = new System.Windows.Forms.DataGridView();
            this.colDetailKey = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailWinner = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailWinnerValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDetailLoserValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.panelDetailTop = new System.Windows.Forms.Panel();
            this.lblDetail = new System.Windows.Forms.Label();
            this.chkOnlyDifferences = new System.Windows.Forms.CheckBox();
            this.btnViewFile = new System.Windows.Forms.Button();
            this.contextTree.SuspendLayout();
            this.panelButtons.SuspendLayout();
            this.panelDetail.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridDetail)).BeginInit();
            this.panelDetailTop.SuspendLayout();
            this.SuspendLayout();
            //
            // lblSummary
            //
            this.lblSummary.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSummary.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblSummary.Location = new System.Drawing.Point(6, 6);
            this.lblSummary.Name = "lblSummary";
            this.lblSummary.Size = new System.Drawing.Size(972, 26);
            this.lblSummary.TabIndex = 0;
            this.lblSummary.Text = "Summary";
            this.lblSummary.BackColor = System.Drawing.Color.Transparent;
            this.lblSummary.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // lblRules
            //
            this.lblRules.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblRules.Location = new System.Drawing.Point(6, 32);
            this.lblRules.Name = "lblRules";
            this.lblRules.Size = new System.Drawing.Size(972, 64);
            this.lblRules.TabIndex = 1;
            this.lblRules.Text = "Winner rules: for overwritten files, the pack higher in the load order wins (movie packs always come first). " +
    "For DB rows and loc keys, the row in the table file whose name sorts first alphabetically wins, whatever the pack order. " +
    "Rename a table file (for example with a \"!\" prefix) to make its rows win.\r\nRight-click a table, a row or a fil" +
    "e and choose who wins: the launcher copies it into a separate compatibility patch, without changing the mods.";
            this.lblRules.BackColor = System.Drawing.Color.Transparent;
            this.lblRules.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            //
            // txtFilter
            //
            this.txtFilter.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtFilter.Location = new System.Drawing.Point(6, 80);
            this.txtFilter.Name = "txtFilter";
            this.txtFilter.Size = new System.Drawing.Size(972, 23);
            this.txtFilter.TabIndex = 2;
            this.txtFilter.TextChanged += new System.EventHandler(this.txtFilter_TextChanged);
            this.txtFilter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.txtFilter.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.txtFilter.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            //
            // treeConflicts
            //
            this.treeConflicts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeConflicts.CheckBoxes = true;
            this.treeConflicts.FullRowSelect = true;
            this.treeConflicts.NodeMouseDoubleClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.treeConflicts_NodeMouseDoubleClick);
            this.treeConflicts.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.treeConflicts_AfterSelect);
            this.treeConflicts.AfterCheck += new System.Windows.Forms.TreeViewEventHandler(this.treeConflicts_AfterCheck);
            this.treeConflicts.HideSelection = false;
            this.treeConflicts.Location = new System.Drawing.Point(6, 103);
            this.treeConflicts.Name = "treeConflicts";
            this.treeConflicts.ShowNodeToolTips = true;
            this.treeConflicts.ContextMenuStrip = this.contextTree;
            this.treeConflicts.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.treeConflicts_NodeMouseClick);
            this.treeConflicts.Size = new System.Drawing.Size(972, 416);
            this.treeConflicts.TabIndex = 3;
            this.treeConflicts.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.treeConflicts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.treeConflicts.LineColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.treeConflicts.BorderStyle = System.Windows.Forms.BorderStyle.None;
            //
            // panelButtons
            //
            this.panelButtons.AutoSize = true;
            this.panelButtons.Controls.Add(this.btnClose);
            this.panelButtons.Controls.Add(this.btnCopyReport);
            this.panelButtons.Controls.Add(this.btnCollapseAll);
            this.panelButtons.Controls.Add(this.btnExpandAll);
            this.panelButtons.Controls.Add(this.btnPatchOthersWin);
            this.panelButtons.Controls.Add(this.btnPatchThisWins);
            this.panelButtons.Controls.Add(this.btnClearChecks);
            this.panelButtons.Controls.Add(this.btnCheckLost);
            this.panelButtons.Controls.Add(this.btnFixInMod);
            this.panelButtons.Controls.Add(this.btnLegend);
            this.panelButtons.Controls.Add(this.lblChecked);
            this.panelButtons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.panelButtons.Location = new System.Drawing.Point(6, 519);
            this.panelButtons.Name = "panelButtons";
            this.panelButtons.Size = new System.Drawing.Size(972, 36);
            this.panelButtons.TabIndex = 4;
            this.panelButtons.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelButtons.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // btnPatchThisWins
            //
            this.btnPatchThisWins.AutoSize = true;
            this.btnPatchThisWins.Enabled = false;
            this.btnPatchThisWins.Name = "btnPatchThisWins";
            this.btnPatchThisWins.Size = new System.Drawing.Size(110, 28);
            this.btnPatchThisWins.TabIndex = 5;
            this.btnPatchThisWins.Text = "This mod wins";
            this.toolTip.SetToolTip(this.btnPatchThisWins, "Copy every checked conflict from this mod into the compatibility patch, in one go");
            this.btnPatchThisWins.Click += new System.EventHandler(this.btnPatchThisWins_Click);
            this.btnPatchThisWins.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPatchThisWins.UseVisualStyleBackColor = false;
            this.btnPatchThisWins.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnPatchThisWins.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnPatchThisWins.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnPatchThisWins.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnPatchThisWins.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnPatchOthersWin
            //
            this.btnPatchOthersWin.AutoSize = true;
            this.btnPatchOthersWin.Enabled = false;
            this.btnPatchOthersWin.Name = "btnPatchOthersWin";
            this.btnPatchOthersWin.Size = new System.Drawing.Size(110, 28);
            this.btnPatchOthersWin.TabIndex = 6;
            this.btnPatchOthersWin.Text = "Other mods win";
            this.toolTip.SetToolTip(this.btnPatchOthersWin, "Copy every checked conflict from the other mod of each line into the compatibility patch, in one go");
            this.btnPatchOthersWin.Click += new System.EventHandler(this.btnPatchOthersWin_Click);
            this.btnPatchOthersWin.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPatchOthersWin.UseVisualStyleBackColor = false;
            this.btnPatchOthersWin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnPatchOthersWin.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnPatchOthersWin.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnPatchOthersWin.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnPatchOthersWin.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnClearChecks
            //
            this.btnClearChecks.AutoSize = true;
            this.btnClearChecks.Enabled = true;
            this.btnClearChecks.Name = "btnClearChecks";
            this.btnClearChecks.Size = new System.Drawing.Size(90, 28);
            this.btnClearChecks.TabIndex = 7;
            this.btnClearChecks.Text = "Uncheck all";
            this.toolTip.SetToolTip(this.btnClearChecks, "Remove all the checks");
            this.btnClearChecks.Click += new System.EventHandler(this.btnClearChecks_Click);
            this.btnClearChecks.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClearChecks.UseVisualStyleBackColor = false;
            this.btnClearChecks.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnClearChecks.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnClearChecks.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnClearChecks.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnClearChecks.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnCheckLost
            //
            this.btnCheckLost.AutoSize = true;
            this.btnCheckLost.Name = "btnCheckLost";
            this.btnCheckLost.Size = new System.Drawing.Size(100, 28);
            this.btnCheckLost.TabIndex = 9;
            this.btnCheckLost.Text = "Tick all lost";
            this.toolTip.SetToolTip(this.btnCheckLost, "Ticks every conflict this mod loses (orange). The ones it already wins (green) are left alone.");
            this.btnCheckLost.Click += new System.EventHandler(this.btnCheckLost_Click);
            this.btnCheckLost.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCheckLost.UseVisualStyleBackColor = false;
            this.btnCheckLost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnCheckLost.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnCheckLost.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnCheckLost.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnCheckLost.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // lblChecked
            // btnFixInMod
            //
            this.btnFixInMod.AutoSize = true;
            this.btnFixInMod.Name = "btnFixInMod";
            this.btnFixInMod.Size = new System.Drawing.Size(190, 28);
            this.btnFixInMod.TabIndex = 10;
            this.btnFixInMod.Text = "Fix inside this mod...";
            this.toolTip.SetToolTip(this.btnFixInMod, "Renames this mod's own table and loc files inside its pack so its rows win against every other mod, without a patch pack. A copy of the pack is kept.");
            this.btnFixInMod.Click += new System.EventHandler(this.btnFixInMod_Click);
            this.btnFixInMod.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFixInMod.UseVisualStyleBackColor = false;
            this.btnFixInMod.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnFixInMod.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnFixInMod.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnFixInMod.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnFixInMod.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // lblChecked
            // btnLegend
            //
            this.btnLegend.AutoSize = true;
            this.btnLegend.Name = "btnLegend";
            this.btnLegend.Size = new System.Drawing.Size(150, 28);
            this.btnLegend.TabIndex = 11;
            this.btnLegend.Text = "How conflicts work";
            this.toolTip.SetToolTip(this.btnLegend, "Legend: what the colours mean, who wins a file or a row and why, and the ways to fix it");
            this.btnLegend.Click += new System.EventHandler(this.btnLegend_Click);
            this.btnLegend.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLegend.UseVisualStyleBackColor = false;
            this.btnLegend.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnLegend.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnLegend.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnLegend.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnLegend.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // lblChecked
            //
            this.lblChecked.AutoSize = true;
            this.lblChecked.BackColor = System.Drawing.Color.Transparent;
            this.lblChecked.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblChecked.Margin = new System.Windows.Forms.Padding(3, 8, 12, 0);
            this.lblChecked.Name = "lblChecked";
            this.lblChecked.Size = new System.Drawing.Size(220, 15);
            this.lblChecked.TabIndex = 8;
            this.lblChecked.Text = "Tick to patch several";
            //
            // btnClose
            //
            this.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(90, 28);
            this.btnClose.TabIndex = 3;
            this.btnClose.Text = "Close";
            this.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClose.UseVisualStyleBackColor = false;
            this.btnClose.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnClose.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnClose.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnClose.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnClose.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnCopyReport
            //
            this.btnCopyReport.Name = "btnCopyReport";
            this.btnCopyReport.Size = new System.Drawing.Size(110, 28);
            this.btnCopyReport.TabIndex = 2;
            this.btnCopyReport.Text = "Copy Report";
            this.btnCopyReport.Click += new System.EventHandler(this.btnCopyReport_Click);
            this.btnCopyReport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCopyReport.UseVisualStyleBackColor = false;
            this.btnCopyReport.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnCopyReport.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnCopyReport.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnCopyReport.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnCopyReport.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnCollapseAll
            //
            this.btnCollapseAll.Name = "btnCollapseAll";
            this.btnCollapseAll.Size = new System.Drawing.Size(100, 28);
            this.btnCollapseAll.TabIndex = 1;
            this.btnCollapseAll.Text = "Collapse All";
            this.btnCollapseAll.Click += new System.EventHandler(this.btnCollapseAll_Click);
            this.btnCollapseAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCollapseAll.UseVisualStyleBackColor = false;
            this.btnCollapseAll.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnCollapseAll.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnCollapseAll.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnCollapseAll.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnCollapseAll.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // btnExpandAll
            //
            this.btnExpandAll.Name = "btnExpandAll";
            this.btnExpandAll.Size = new System.Drawing.Size(100, 28);
            this.btnExpandAll.TabIndex = 0;
            this.btnExpandAll.Text = "Expand All";
            this.btnExpandAll.Click += new System.EventHandler(this.btnExpandAll_Click);
            this.btnExpandAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExpandAll.UseVisualStyleBackColor = false;
            this.btnExpandAll.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnExpandAll.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnExpandAll.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnExpandAll.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnExpandAll.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // filterTimer
            //
            this.filterTimer.Interval = 400;
            this.filterTimer.Tick += new System.EventHandler(this.filterTimer_Tick);
            //
            // contextTree
            //
            this.contextTree.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menuMakeThisWin,
            this.menuMakeOtherWin,
            this.menuRemoveFromPatch});
            this.contextTree.Name = "contextTree";
            this.contextTree.Size = new System.Drawing.Size(260, 48);
            this.contextTree.Opening += new System.ComponentModel.CancelEventHandler(this.contextTree_Opening);
            //
            // menuMakeThisWin
            //
            this.menuMakeThisWin.Name = "menuMakeThisWin";
            this.menuMakeThisWin.Size = new System.Drawing.Size(259, 22);
            this.menuMakeThisWin.Text = "Make this mod win";
            this.menuMakeThisWin.Click += new System.EventHandler(this.menuMakeThisWin_Click);
            //
            // menuMakeOtherWin
            //
            this.menuMakeOtherWin.Name = "menuMakeOtherWin";
            this.menuMakeOtherWin.Size = new System.Drawing.Size(259, 22);
            this.menuMakeOtherWin.Text = "Make the other mod win";
            this.menuMakeOtherWin.Click += new System.EventHandler(this.menuMakeOtherWin_Click);
            //
            // menuRemoveFromPatch
            //
            this.menuRemoveFromPatch.Name = "menuRemoveFromPatch";
            this.menuRemoveFromPatch.Size = new System.Drawing.Size(259, 22);
            this.menuRemoveFromPatch.Text = "Remove from the compatibility patch";
            this.menuRemoveFromPatch.Click += new System.EventHandler(this.menuRemoveFromPatch_Click);
            //
            // splitterDetail
            //
            this.splitterDetail.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.splitterDetail.Location = new System.Drawing.Point(6, 295);
            this.splitterDetail.MinExtra = 120;
            this.splitterDetail.MinSize = 80;
            this.splitterDetail.Name = "splitterDetail";
            this.splitterDetail.Size = new System.Drawing.Size(972, 4);
            this.splitterDetail.TabIndex = 5;
            this.splitterDetail.TabStop = false;
            this.splitterDetail.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // panelDetail
            //
            this.panelDetail.Controls.Add(this.gridDetail);
            this.panelDetail.Controls.Add(this.panelDetailTop);
            this.panelDetail.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelDetail.Location = new System.Drawing.Point(6, 299);
            this.panelDetail.Name = "panelDetail";
            this.panelDetail.Size = new System.Drawing.Size(972, 220);
            this.panelDetail.TabIndex = 6;
            this.panelDetail.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // gridDetail
            //
            this.gridDetail.AllowUserToAddRows = false;
            this.gridDetail.AllowUserToDeleteRows = false;
            this.gridDetail.AllowUserToResizeRows = false;
            this.gridDetail.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridDetail.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.gridDetail.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colDetailKey,
            this.colDetailColumn,
            this.colDetailWinner,
            this.colDetailWinnerValue,
            this.colDetailLoserValue});
            this.gridDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridDetail.Location = new System.Drawing.Point(0, 26);
            this.gridDetail.Name = "gridDetail";
            this.gridDetail.ReadOnly = true;
            this.gridDetail.RowHeadersVisible = false;
            this.gridDetail.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridDetail.Size = new System.Drawing.Size(972, 194);
            this.gridDetail.TabIndex = 1;
            this.gridDetail.EnableHeadersVisualStyles = false;
            gridDetailStyle1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            gridDetailStyle1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            gridDetailStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            gridDetailStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            gridDetailStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.gridDetail.DefaultCellStyle = gridDetailStyle1;
            gridDetailStyle2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(33)))), ((int)(((byte)(36)))), ((int)(((byte)(42)))));
            this.gridDetail.AlternatingRowsDefaultCellStyle = gridDetailStyle2;
            gridDetailStyle3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            gridDetailStyle3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            gridDetailStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.gridDetail.ColumnHeadersDefaultCellStyle = gridDetailStyle3;
            this.gridDetail.BackgroundColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.gridDetail.GridColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.gridDetail.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridDetail.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            //
            // colDetailKey
            //
            this.colDetailKey.FillWeight = 26F;
            this.colDetailKey.HeaderText = "Row / key / file";
            this.colDetailKey.Name = "colDetailKey";
            this.colDetailKey.ReadOnly = true;
            //
            // colDetailColumn
            //
            this.colDetailColumn.FillWeight = 18F;
            this.colDetailColumn.HeaderText = "Column";
            this.colDetailColumn.Name = "colDetailColumn";
            this.colDetailColumn.ReadOnly = true;
            //
            // colDetailWinner
            //
            this.colDetailWinner.FillWeight = 16F;
            this.colDetailWinner.HeaderText = "Winner";
            this.colDetailWinner.Name = "colDetailWinner";
            this.colDetailWinner.ReadOnly = true;
            //
            // colDetailWinnerValue
            //
            this.colDetailWinnerValue.FillWeight = 20F;
            this.colDetailWinnerValue.HeaderText = "Winning value (used by the game)";
            this.colDetailWinnerValue.Name = "colDetailWinnerValue";
            this.colDetailWinnerValue.ReadOnly = true;
            //
            // colDetailLoserValue
            //
            this.colDetailLoserValue.FillWeight = 20F;
            this.colDetailLoserValue.HeaderText = "Losing value (ignored)";
            this.colDetailLoserValue.Name = "colDetailLoserValue";
            this.colDetailLoserValue.ReadOnly = true;
            //
            // panelDetailTop
            //
            this.panelDetailTop.Controls.Add(this.lblDetail);
            this.panelDetailTop.Controls.Add(this.chkOnlyDifferences);
            this.panelDetailTop.Controls.Add(this.btnViewFile);
            this.panelDetailTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelDetailTop.Location = new System.Drawing.Point(0, 0);
            this.panelDetailTop.Name = "panelDetailTop";
            this.panelDetailTop.Size = new System.Drawing.Size(972, 26);
            this.panelDetailTop.TabIndex = 0;
            this.panelDetailTop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // lblDetail
            //
            this.lblDetail.AutoEllipsis = true;
            this.lblDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblDetail.Location = new System.Drawing.Point(0, 0);
            this.lblDetail.Name = "lblDetail";
            this.lblDetail.Size = new System.Drawing.Size(782, 26);
            this.lblDetail.TabIndex = 0;
            this.lblDetail.Text = "Select a row, a table, loc keys or a file above to see what each mod puts there.";
            this.lblDetail.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblDetail.BackColor = System.Drawing.Color.Transparent;
            this.lblDetail.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            //
            // chkOnlyDifferences
            //
            this.chkOnlyDifferences.Checked = true;
            this.chkOnlyDifferences.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkOnlyDifferences.Dock = System.Windows.Forms.DockStyle.Right;
            this.chkOnlyDifferences.Location = new System.Drawing.Point(782, 0);
            this.chkOnlyDifferences.Name = "chkOnlyDifferences";
            this.chkOnlyDifferences.Size = new System.Drawing.Size(190, 26);
            this.chkOnlyDifferences.TabIndex = 1;
            this.chkOnlyDifferences.Text = "Only values that differ";
            this.chkOnlyDifferences.CheckedChanged += new System.EventHandler(this.chkOnlyDifferences_CheckedChanged);
            this.chkOnlyDifferences.BackColor = System.Drawing.Color.Transparent;
            this.chkOnlyDifferences.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.chkOnlyDifferences.UseVisualStyleBackColor = false;
            //
            // btnViewFile
            //
            this.btnViewFile.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnViewFile.Enabled = false;
            this.btnViewFile.Location = new System.Drawing.Point(812, 0);
            this.btnViewFile.Name = "btnViewFile";
            this.btnViewFile.Size = new System.Drawing.Size(160, 26);
            this.btnViewFile.TabIndex = 2;
            this.btnViewFile.Text = "View both files...";
            this.toolTip.SetToolTip(this.btnViewFile, "Opens the two versions of the selected file side by side: pictures (dds, png, jpg), scripts, xml... You can also double-click the file.");
            this.btnViewFile.Click += new System.EventHandler(this.btnViewFile_Click);
            //
            // ConflictsForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1084, 721);
            this.Controls.Add(this.treeConflicts);
            this.Controls.Add(this.splitterDetail);
            this.Controls.Add(this.panelDetail);
            this.Controls.Add(this.txtFilter);
            this.Controls.Add(this.lblRules);
            this.Controls.Add(this.lblSummary);
            this.Controls.Add(this.panelButtons);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(600, 400);
            this.Name = "ConflictsForm";
            this.Padding = new System.Windows.Forms.Padding(6);
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Conflicts";
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelButtons.ResumeLayout(false);
            this.contextTree.ResumeLayout(false);
            this.panelDetail.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridDetail)).EndInit();
            this.panelDetailTop.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblSummary;
        private System.Windows.Forms.Label lblRules;
        private System.Windows.Forms.TextBox txtFilter;
        private System.Windows.Forms.TreeView treeConflicts;
        private System.Windows.Forms.FlowLayoutPanel panelButtons;
        private System.Windows.Forms.Button btnClose;
        private System.Windows.Forms.Button btnCopyReport;
        private System.Windows.Forms.Button btnCollapseAll;
        private System.Windows.Forms.Button btnExpandAll;
        private System.Windows.Forms.Timer filterTimer;
        private System.Windows.Forms.ContextMenuStrip contextTree;
        private System.Windows.Forms.ToolStripMenuItem menuMakeThisWin;
        private System.Windows.Forms.ToolStripMenuItem menuMakeOtherWin;
        private System.Windows.Forms.ToolStripMenuItem menuRemoveFromPatch;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.Button btnPatchThisWins;
        private System.Windows.Forms.Button btnPatchOthersWin;
        private System.Windows.Forms.Button btnClearChecks;
        private System.Windows.Forms.Button btnCheckLost;
        private System.Windows.Forms.Button btnFixInMod;
        private System.Windows.Forms.Button btnLegend;
        private System.Windows.Forms.Label lblChecked;
        private System.Windows.Forms.Splitter splitterDetail;
        private System.Windows.Forms.Panel panelDetail;
        private System.Windows.Forms.Panel panelDetailTop;
        private System.Windows.Forms.Label lblDetail;
        private System.Windows.Forms.CheckBox chkOnlyDifferences;
        private System.Windows.Forms.Button btnViewFile;
        private System.Windows.Forms.DataGridView gridDetail;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetailKey;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetailColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetailWinner;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetailWinnerValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDetailLoserValue;
    }
}
