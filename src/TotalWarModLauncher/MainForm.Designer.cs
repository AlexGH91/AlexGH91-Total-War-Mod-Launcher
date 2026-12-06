namespace TotalWarModLauncher
{
    partial class MainForm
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
            if (disposing)
            {
                icons.Dispose();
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
            this.panelHeader = new System.Windows.Forms.Panel();
            this.lblCounts = new System.Windows.Forms.Label();
            this.flowHeader = new System.Windows.Forms.FlowLayoutPanel();
            this.lblGame = new System.Windows.Forms.Label();
            this.cmbGame = new System.Windows.Forms.ComboBox();
            this.lblPreset = new System.Windows.Forms.Label();
            this.cmbPreset = new System.Windows.Forms.ComboBox();
            this.btnSavePreset = new System.Windows.Forms.Button();
            this.btnSaveAsPreset = new System.Windows.Forms.Button();
            this.btnDeletePreset = new System.Windows.Forms.Button();
            this.panelSearch = new System.Windows.Forms.Panel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.flowFilters = new System.Windows.Forms.FlowLayoutPanel();
            this.rbAll = new System.Windows.Forms.RadioButton();
            this.rbActive = new System.Windows.Forms.RadioButton();
            this.rbNotActive = new System.Windows.Forms.RadioButton();
            this.panelRight = new System.Windows.Forms.Panel();
            this.lblConflictsHeader = new System.Windows.Forms.Label();
            this.panelWorkshop = new System.Windows.Forms.Panel();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.lblWorkshopInfo = new System.Windows.Forms.Label();
            this.linkWorkshop = new System.Windows.Forms.LinkLabel();
            this.panelCard = new System.Windows.Forms.Panel();
            this.flowCardButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOpenFolder = new System.Windows.Forms.Button();
            this.btnViewPack = new System.Windows.Forms.Button();
            this.btnConflictDetails = new System.Windows.Forms.Button();
            this.btnMoveUp = new System.Windows.Forms.Button();
            this.btnMoveDown = new System.Windows.Forms.Button();
            this.btnConvertType = new System.Windows.Forms.Button();
            this.lblModConflicts = new System.Windows.Forms.Label();
            this.lblModPosition = new System.Windows.Forms.Label();
            this.lblModSize = new System.Windows.Forms.Label();
            this.lblModSource = new System.Windows.Forms.Label();
            this.lblModName = new System.Windows.Forms.Label();
            this.picMod = new System.Windows.Forms.PictureBox();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.lblStatus = new System.Windows.Forms.Label();
            this.progressAnalysis = new System.Windows.Forms.ProgressBar();
            this.btnPlay = new System.Windows.Forms.Button();
            this.flowBottom = new System.Windows.Forms.FlowLayoutPanel();
            this.lblTheme = new System.Windows.Forms.Label();
            this.cmbTheme = new System.Windows.Forms.ComboBox();
            this.lblLanguage = new System.Windows.Forms.Label();
            this.cmbLanguage = new System.Windows.Forms.ComboBox();
            this.btnSettings = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.btnSort = new System.Windows.Forms.Button();
            this.btnCheckMods = new System.Windows.Forms.Button();
            this.btnFiles = new System.Windows.Forms.Button();
            this.contextFiles = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.menuOpenLauncherFolder = new System.Windows.Forms.ToolStripMenuItem();
            this.menuOpenPresetsFolder = new System.Windows.Forms.ToolStripMenuItem();
            this.menuOpenLanguagesFolder = new System.Windows.Forms.ToolStripMenuItem();
            this.menuFilesSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.menuSaveBackup = new System.Windows.Forms.ToolStripMenuItem();
            this.menuRestoreBackup = new System.Windows.Forms.ToolStripMenuItem();
            this.menuFilesSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.menuOpenGameFolder = new System.Windows.Forms.ToolStripMenuItem();
            this.panelList = new System.Windows.Forms.Panel();
            this.contextMods = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.menuActivate = new System.Windows.Forms.ToolStripMenuItem();
            this.menuDeactivate = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.menuRename = new System.Windows.Forms.ToolStripMenuItem();
            this.menuDelete = new System.Windows.Forms.ToolStripMenuItem();
            this.menuOpenWorkshop = new System.Windows.Forms.ToolStripMenuItem();
            this.menuConflicts = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSeparatorRename = new System.Windows.Forms.ToolStripSeparator();
            this.menuMoveTop = new System.Windows.Forms.ToolStripMenuItem();
            this.menuMoveUp = new System.Windows.Forms.ToolStripMenuItem();
            this.menuMoveDown = new System.Windows.Forms.ToolStripMenuItem();
            this.menuMoveBottom = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.menuSelectAll = new System.Windows.Forms.ToolStripMenuItem();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.listMods = new TotalWarModLauncher.Controls.ModListBox();
            this.listConflicts = new TotalWarModLauncher.Controls.ConflictListBox();
            this.panelHeader.SuspendLayout();
            this.flowHeader.SuspendLayout();
            this.panelSearch.SuspendLayout();
            this.flowFilters.SuspendLayout();
            this.panelRight.SuspendLayout();
            this.panelWorkshop.SuspendLayout();
            this.panelCard.SuspendLayout();
            this.flowCardButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picMod)).BeginInit();
            this.panelBottom.SuspendLayout();
            this.flowBottom.SuspendLayout();
            this.contextFiles.SuspendLayout();
            this.panelList.SuspendLayout();
            this.contextMods.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelHeader.Controls.Add(this.lblCounts);
            this.panelHeader.Controls.Add(this.flowHeader);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Padding = new System.Windows.Forms.Padding(12, 10, 12, 6);
            this.panelHeader.Size = new System.Drawing.Size(1280, 52);
            this.panelHeader.TabIndex = 0;
            this.panelHeader.Paint += new System.Windows.Forms.PaintEventHandler(this.panelHeader_Paint);
            // 
            // lblCounts
            // 
            this.lblCounts.BackColor = System.Drawing.Color.Transparent;
            this.lblCounts.Dock = System.Windows.Forms.DockStyle.Right;
            this.lblCounts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblCounts.Location = new System.Drawing.Point(868, 10);
            this.lblCounts.Name = "lblCounts";
            this.lblCounts.Size = new System.Drawing.Size(400, 36);
            this.lblCounts.TabIndex = 1;
            this.lblCounts.Text = "0 mods";
            this.lblCounts.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // flowHeader
            // 
            this.flowHeader.AutoSize = true;
            this.flowHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.flowHeader.Controls.Add(this.lblGame);
            this.flowHeader.Controls.Add(this.cmbGame);
            this.flowHeader.Controls.Add(this.lblPreset);
            this.flowHeader.Controls.Add(this.cmbPreset);
            this.flowHeader.Controls.Add(this.btnSavePreset);
            this.flowHeader.Controls.Add(this.btnSaveAsPreset);
            this.flowHeader.Controls.Add(this.btnDeletePreset);
            this.flowHeader.Dock = System.Windows.Forms.DockStyle.Left;
            this.flowHeader.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.flowHeader.Location = new System.Drawing.Point(12, 10);
            this.flowHeader.Name = "flowHeader";
            this.flowHeader.Size = new System.Drawing.Size(521, 36);
            this.flowHeader.TabIndex = 0;
            this.flowHeader.WrapContents = false;
            // 
            // lblGame
            // 
            this.lblGame.AutoSize = true;
            this.lblGame.BackColor = System.Drawing.Color.Transparent;
            this.lblGame.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblGame.Location = new System.Drawing.Point(0, 8);
            this.lblGame.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblGame.Name = "lblGame";
            this.lblGame.Size = new System.Drawing.Size(38, 15);
            this.lblGame.TabIndex = 5;
            this.lblGame.Text = "Game";
            // 
            // cmbGame
            // 
            this.cmbGame.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.cmbGame.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbGame.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbGame.DropDownWidth = 300;
            this.cmbGame.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cmbGame.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.cmbGame.ItemHeight = 22;
            this.cmbGame.Location = new System.Drawing.Point(44, 2);
            this.cmbGame.Margin = new System.Windows.Forms.Padding(0, 2, 18, 0);
            this.cmbGame.Name = "cmbGame";
            this.cmbGame.Size = new System.Drawing.Size(250, 28);
            this.cmbGame.TabIndex = 6;
            this.toolTip.SetToolTip(this.cmbGame, "The game whose mods you are managing. Every game keeps its own load order, presets and patches.");
            this.cmbGame.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.cmbGame_DrawItem);
            this.cmbGame.SelectionChangeCommitted += new System.EventHandler(this.cmbGame_SelectionChangeCommitted);
            // 
            // lblPreset
            // 
            this.lblPreset.AutoSize = true;
            this.lblPreset.BackColor = System.Drawing.Color.Transparent;
            this.lblPreset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblPreset.Location = new System.Drawing.Point(0, 8);
            this.lblPreset.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblPreset.Name = "lblPreset";
            this.lblPreset.Size = new System.Drawing.Size(39, 15);
            this.lblPreset.TabIndex = 0;
            this.lblPreset.Text = "Preset";
            // 
            // cmbPreset
            // 
            this.cmbPreset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.cmbPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbPreset.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cmbPreset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.cmbPreset.Location = new System.Drawing.Point(45, 4);
            this.cmbPreset.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.cmbPreset.Name = "cmbPreset";
            this.cmbPreset.Size = new System.Drawing.Size(230, 23);
            this.cmbPreset.TabIndex = 1;
            this.toolTip.SetToolTip(this.cmbPreset, "Choose a preset to load its mods and load order");
            this.cmbPreset.SelectionChangeCommitted += new System.EventHandler(this.cmbPreset_SelectionChangeCommitted);
            // 
            // btnSavePreset
            // 
            this.btnSavePreset.AutoSize = true;
            this.btnSavePreset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnSavePreset.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSavePreset.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSavePreset.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnSavePreset.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSavePreset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnSavePreset.Location = new System.Drawing.Point(283, 2);
            this.btnSavePreset.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnSavePreset.Name = "btnSavePreset";
            this.btnSavePreset.Size = new System.Drawing.Size(70, 28);
            this.btnSavePreset.TabIndex = 2;
            this.btnSavePreset.Text = "Save";
            this.toolTip.SetToolTip(this.btnSavePreset, "Save the current mods and load order in the selected preset");
            this.btnSavePreset.UseVisualStyleBackColor = false;
            this.btnSavePreset.Click += new System.EventHandler(this.btnSavePreset_Click);
            // 
            // btnSaveAsPreset
            // 
            this.btnSaveAsPreset.AutoSize = true;
            this.btnSaveAsPreset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnSaveAsPreset.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSaveAsPreset.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSaveAsPreset.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnSaveAsPreset.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSaveAsPreset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnSaveAsPreset.Location = new System.Drawing.Point(359, 2);
            this.btnSaveAsPreset.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnSaveAsPreset.Name = "btnSaveAsPreset";
            this.btnSaveAsPreset.Size = new System.Drawing.Size(80, 28);
            this.btnSaveAsPreset.TabIndex = 3;
            this.btnSaveAsPreset.Text = "Save as…";
            this.toolTip.SetToolTip(this.btnSaveAsPreset, "Save the current mods and load order as a new preset");
            this.btnSaveAsPreset.UseVisualStyleBackColor = false;
            this.btnSaveAsPreset.Click += new System.EventHandler(this.btnSaveAsPreset_Click);
            // 
            // btnDeletePreset
            // 
            this.btnDeletePreset.AutoSize = true;
            this.btnDeletePreset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnDeletePreset.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnDeletePreset.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnDeletePreset.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnDeletePreset.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeletePreset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnDeletePreset.Location = new System.Drawing.Point(445, 2);
            this.btnDeletePreset.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnDeletePreset.Name = "btnDeletePreset";
            this.btnDeletePreset.Size = new System.Drawing.Size(70, 28);
            this.btnDeletePreset.TabIndex = 4;
            this.btnDeletePreset.Text = "Delete";
            this.btnDeletePreset.UseVisualStyleBackColor = false;
            this.btnDeletePreset.Click += new System.EventHandler(this.btnDeletePreset_Click);
            // 
            // panelSearch
            // 
            this.panelSearch.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelSearch.Controls.Add(this.txtSearch);
            this.panelSearch.Controls.Add(this.flowFilters);
            this.panelSearch.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelSearch.Location = new System.Drawing.Point(0, 52);
            this.panelSearch.Name = "panelSearch";
            this.panelSearch.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.panelSearch.Size = new System.Drawing.Size(900, 44);
            this.panelSearch.TabIndex = 1;
            // 
            // txtSearch
            // 
            this.txtSearch.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.txtSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtSearch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.txtSearch.Location = new System.Drawing.Point(12, 8);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(702, 23);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.TextChanged += new System.EventHandler(this.txtSearch_TextChanged);
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);
            // 
            // flowFilters
            // 
            this.flowFilters.AutoSize = true;
            this.flowFilters.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.flowFilters.Controls.Add(this.rbAll);
            this.flowFilters.Controls.Add(this.rbActive);
            this.flowFilters.Controls.Add(this.rbNotActive);
            this.flowFilters.Dock = System.Windows.Forms.DockStyle.Right;
            this.flowFilters.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.flowFilters.Location = new System.Drawing.Point(714, 8);
            this.flowFilters.Name = "flowFilters";
            this.flowFilters.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.flowFilters.Size = new System.Drawing.Size(174, 28);
            this.flowFilters.TabIndex = 1;
            this.flowFilters.WrapContents = false;
            // 
            // rbAll
            // 
            this.rbAll.Appearance = System.Windows.Forms.Appearance.Button;
            this.rbAll.AutoSize = true;
            this.rbAll.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.rbAll.Checked = true;
            this.rbAll.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.rbAll.FlatAppearance.CheckedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.rbAll.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(39)))), ((int)(((byte)(45)))));
            this.rbAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.rbAll.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.rbAll.Location = new System.Drawing.Point(8, 0);
            this.rbAll.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.rbAll.Name = "rbAll";
            this.rbAll.Size = new System.Drawing.Size(33, 27);
            this.rbAll.TabIndex = 0;
            this.rbAll.TabStop = true;
            this.rbAll.Text = "All";
            this.rbAll.UseVisualStyleBackColor = false;
            this.rbAll.CheckedChanged += new System.EventHandler(this.filter_CheckedChanged);
            // 
            // rbActive
            // 
            this.rbActive.Appearance = System.Windows.Forms.Appearance.Button;
            this.rbActive.AutoSize = true;
            this.rbActive.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.rbActive.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.rbActive.FlatAppearance.CheckedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.rbActive.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(39)))), ((int)(((byte)(45)))));
            this.rbActive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.rbActive.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.rbActive.Location = new System.Drawing.Point(45, 0);
            this.rbActive.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.rbActive.Name = "rbActive";
            this.rbActive.Size = new System.Drawing.Size(52, 27);
            this.rbActive.TabIndex = 1;
            this.rbActive.Text = "Active";
            this.rbActive.UseVisualStyleBackColor = false;
            this.rbActive.CheckedChanged += new System.EventHandler(this.filter_CheckedChanged);
            // 
            // rbNotActive
            // 
            this.rbNotActive.Appearance = System.Windows.Forms.Appearance.Button;
            this.rbNotActive.AutoSize = true;
            this.rbNotActive.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.rbNotActive.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.rbNotActive.FlatAppearance.CheckedBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.rbNotActive.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(39)))), ((int)(((byte)(45)))));
            this.rbNotActive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.rbNotActive.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.rbNotActive.Location = new System.Drawing.Point(101, 0);
            this.rbNotActive.Margin = new System.Windows.Forms.Padding(0);
            this.rbNotActive.Name = "rbNotActive";
            this.rbNotActive.Size = new System.Drawing.Size(73, 27);
            this.rbNotActive.TabIndex = 2;
            this.rbNotActive.Text = "Not active";
            this.rbNotActive.UseVisualStyleBackColor = false;
            this.rbNotActive.CheckedChanged += new System.EventHandler(this.filter_CheckedChanged);
            // 
            // panelRight
            // 
            this.panelRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelRight.Controls.Add(this.listConflicts);
            this.panelRight.Controls.Add(this.lblConflictsHeader);
            this.panelRight.Controls.Add(this.panelWorkshop);
            this.panelRight.Controls.Add(this.panelCard);
            this.panelRight.Dock = System.Windows.Forms.DockStyle.Right;
            this.panelRight.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelRight.Location = new System.Drawing.Point(900, 52);
            this.panelRight.Name = "panelRight";
            this.panelRight.Padding = new System.Windows.Forms.Padding(0, 8, 12, 12);
            this.panelRight.Size = new System.Drawing.Size(380, 600);
            this.panelRight.TabIndex = 2;
            // 
            // lblConflictsHeader
            // 
            this.lblConflictsHeader.BackColor = System.Drawing.Color.Transparent;
            this.lblConflictsHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblConflictsHeader.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold);
            this.lblConflictsHeader.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblConflictsHeader.Location = new System.Drawing.Point(0, 470);
            this.lblConflictsHeader.Name = "lblConflictsHeader";
            this.lblConflictsHeader.Padding = new System.Windows.Forms.Padding(4, 0, 0, 0);
            this.lblConflictsHeader.Size = new System.Drawing.Size(368, 30);
            this.lblConflictsHeader.TabIndex = 1;
            this.lblConflictsHeader.Text = "CONFLICTS";
            this.lblConflictsHeader.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // panelWorkshop
            // 
            this.panelWorkshop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelWorkshop.Controls.Add(this.txtDescription);
            this.panelWorkshop.Controls.Add(this.lblWorkshopInfo);
            this.panelWorkshop.Controls.Add(this.linkWorkshop);
            this.panelWorkshop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelWorkshop.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelWorkshop.Location = new System.Drawing.Point(0, 300);
            this.panelWorkshop.Name = "panelWorkshop";
            this.panelWorkshop.Padding = new System.Windows.Forms.Padding(4, 10, 0, 0);
            this.panelWorkshop.Size = new System.Drawing.Size(368, 170);
            this.panelWorkshop.TabIndex = 3;
            this.panelWorkshop.Visible = false;
            // 
            // txtDescription
            // 
            this.txtDescription.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.txtDescription.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtDescription.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtDescription.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.txtDescription.Location = new System.Drawing.Point(4, 52);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.ReadOnly = true;
            this.txtDescription.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtDescription.Size = new System.Drawing.Size(364, 118);
            this.txtDescription.TabIndex = 2;
            this.txtDescription.TabStop = false;
            // 
            // lblWorkshopInfo
            // 
            this.lblWorkshopInfo.AutoEllipsis = true;
            this.lblWorkshopInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblWorkshopInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWorkshopInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblWorkshopInfo.Location = new System.Drawing.Point(4, 32);
            this.lblWorkshopInfo.Name = "lblWorkshopInfo";
            this.lblWorkshopInfo.Size = new System.Drawing.Size(364, 20);
            this.lblWorkshopInfo.TabIndex = 1;
            // 
            // linkWorkshop
            // 
            this.linkWorkshop.ActiveLinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(187)))), ((int)(((byte)(106)))));
            this.linkWorkshop.BackColor = System.Drawing.Color.Transparent;
            this.linkWorkshop.Dock = System.Windows.Forms.DockStyle.Top;
            this.linkWorkshop.LinkBehavior = System.Windows.Forms.LinkBehavior.HoverUnderline;
            this.linkWorkshop.LinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(164)))), ((int)(((byte)(58)))));
            this.linkWorkshop.Location = new System.Drawing.Point(4, 10);
            this.linkWorkshop.Name = "linkWorkshop";
            this.linkWorkshop.Size = new System.Drawing.Size(364, 22);
            this.linkWorkshop.TabIndex = 0;
            this.linkWorkshop.TabStop = true;
            this.linkWorkshop.Text = "Open in Steam Workshop";
            this.toolTip.SetToolTip(this.linkWorkshop, "Opens the page in Steam. Ctrl+click or right click: in the browser.");
            this.linkWorkshop.VisitedLinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(164)))), ((int)(((byte)(58)))));
            this.linkWorkshop.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.linkWorkshop_LinkClicked);
            // 
            // panelCard
            // 
            this.panelCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.panelCard.Controls.Add(this.flowCardButtons);
            this.panelCard.Controls.Add(this.btnConvertType);
            this.panelCard.Controls.Add(this.lblModConflicts);
            this.panelCard.Controls.Add(this.lblModPosition);
            this.panelCard.Controls.Add(this.lblModSize);
            this.panelCard.Controls.Add(this.lblModSource);
            this.panelCard.Controls.Add(this.lblModName);
            this.panelCard.Controls.Add(this.picMod);
            this.panelCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelCard.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelCard.Location = new System.Drawing.Point(0, 8);
            this.panelCard.Name = "panelCard";
            this.panelCard.Padding = new System.Windows.Forms.Padding(12);
            this.panelCard.Size = new System.Drawing.Size(368, 292);
            this.panelCard.TabIndex = 0;
            // 
            // flowCardButtons
            // 
            this.flowCardButtons.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.flowCardButtons.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.flowCardButtons.Controls.Add(this.btnOpenFolder);
            this.flowCardButtons.Controls.Add(this.btnViewPack);
            this.flowCardButtons.Controls.Add(this.btnConflictDetails);
            this.flowCardButtons.Controls.Add(this.btnMoveUp);
            this.flowCardButtons.Controls.Add(this.btnMoveDown);
            this.flowCardButtons.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.flowCardButtons.Location = new System.Drawing.Point(12, 248);
            this.flowCardButtons.Name = "flowCardButtons";
            this.flowCardButtons.Size = new System.Drawing.Size(344, 32);
            this.flowCardButtons.TabIndex = 6;
            this.flowCardButtons.WrapContents = false;
            // 
            // btnOpenFolder
            // 
            this.btnOpenFolder.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnOpenFolder.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnOpenFolder.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnOpenFolder.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnOpenFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOpenFolder.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnOpenFolder.Location = new System.Drawing.Point(0, 0);
            this.btnOpenFolder.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.btnOpenFolder.Name = "btnOpenFolder";
            this.btnOpenFolder.Size = new System.Drawing.Size(66, 28);
            this.btnOpenFolder.TabIndex = 0;
            this.btnOpenFolder.Text = "Folder";
            this.toolTip.SetToolTip(this.btnOpenFolder, "Show the pack in Explorer");
            this.btnOpenFolder.UseVisualStyleBackColor = false;
            this.btnOpenFolder.Click += new System.EventHandler(this.btnOpenFolder_Click);
            // 
            // btnViewPack
            // 
            this.btnViewPack.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnViewPack.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnViewPack.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnViewPack.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnViewPack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnViewPack.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnViewPack.Location = new System.Drawing.Point(70, 0);
            this.btnViewPack.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.btnViewPack.Name = "btnViewPack";
            this.btnViewPack.Size = new System.Drawing.Size(80, 28);
            this.btnViewPack.TabIndex = 1;
            this.btnViewPack.Text = "Contents";
            this.toolTip.SetToolTip(this.btnViewPack, "Browse the files, tables and texts inside the pack");
            this.btnViewPack.UseVisualStyleBackColor = false;
            this.btnViewPack.Click += new System.EventHandler(this.btnViewPack_Click);
            // 
            // btnConflictDetails
            // 
            this.btnConflictDetails.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnConflictDetails.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnConflictDetails.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnConflictDetails.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnConflictDetails.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConflictDetails.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnConflictDetails.Location = new System.Drawing.Point(154, 0);
            this.btnConflictDetails.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.btnConflictDetails.Name = "btnConflictDetails";
            this.btnConflictDetails.Size = new System.Drawing.Size(86, 28);
            this.btnConflictDetails.TabIndex = 2;
            this.btnConflictDetails.Text = "Conflicts…";
            this.toolTip.SetToolTip(this.btnConflictDetails, "Every overwritten file, DB row and loc key, with the mod that wins");
            this.btnConflictDetails.UseVisualStyleBackColor = false;
            this.btnConflictDetails.Click += new System.EventHandler(this.btnConflictDetails_Click);
            // 
            // btnMoveUp
            // 
            this.btnMoveUp.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnMoveUp.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnMoveUp.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnMoveUp.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnMoveUp.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMoveUp.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnMoveUp.Location = new System.Drawing.Point(244, 0);
            this.btnMoveUp.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.btnMoveUp.Name = "btnMoveUp";
            this.btnMoveUp.Size = new System.Drawing.Size(36, 28);
            this.btnMoveUp.TabIndex = 3;
            this.btnMoveUp.Text = "▲";
            this.toolTip.SetToolTip(this.btnMoveUp, "Move up: higher priority (Alt+Up)");
            this.btnMoveUp.UseVisualStyleBackColor = false;
            this.btnMoveUp.Click += new System.EventHandler(this.btnMoveUp_Click);
            // 
            // btnMoveDown
            // 
            this.btnMoveDown.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnMoveDown.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnMoveDown.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnMoveDown.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnMoveDown.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMoveDown.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnMoveDown.Location = new System.Drawing.Point(284, 0);
            this.btnMoveDown.Margin = new System.Windows.Forms.Padding(0);
            this.btnMoveDown.Name = "btnMoveDown";
            this.btnMoveDown.Size = new System.Drawing.Size(36, 28);
            this.btnMoveDown.TabIndex = 4;
            this.btnMoveDown.Text = "▼";
            this.toolTip.SetToolTip(this.btnMoveDown, "Move down: lower priority (Alt+Down)");
            this.btnMoveDown.UseVisualStyleBackColor = false;
            this.btnMoveDown.Click += new System.EventHandler(this.btnMoveDown_Click);
            // 
            // btnConvertType
            // 
            this.btnConvertType.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnConvertType.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnConvertType.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnConvertType.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnConvertType.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnConvertType.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConvertType.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnConvertType.Location = new System.Drawing.Point(12, 200);
            this.btnConvertType.Name = "btnConvertType";
            this.btnConvertType.Size = new System.Drawing.Size(344, 30);
            this.btnConvertType.TabIndex = 7;
            this.btnConvertType.Text = "Make it a normal mod (orderable)";
            this.toolTip.SetToolTip(this.btnConvertType, "Movie packs always win over every mod. As a mod pack it can be ordered and deacti" +
        "vated like the others.");
            this.btnConvertType.UseVisualStyleBackColor = false;
            this.btnConvertType.Visible = false;
            this.btnConvertType.Click += new System.EventHandler(this.btnConvertType_Click);
            // 
            // lblModConflicts
            // 
            this.lblModConflicts.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblModConflicts.BackColor = System.Drawing.Color.Transparent;
            this.lblModConflicts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.lblModConflicts.Location = new System.Drawing.Point(12, 142);
            this.lblModConflicts.Name = "lblModConflicts";
            this.lblModConflicts.Size = new System.Drawing.Size(344, 50);
            this.lblModConflicts.TabIndex = 5;
            // 
            // lblModPosition
            // 
            this.lblModPosition.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblModPosition.AutoEllipsis = true;
            this.lblModPosition.BackColor = System.Drawing.Color.Transparent;
            this.lblModPosition.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblModPosition.Location = new System.Drawing.Point(144, 112);
            this.lblModPosition.Name = "lblModPosition";
            this.lblModPosition.Size = new System.Drawing.Size(212, 18);
            this.lblModPosition.TabIndex = 4;
            // 
            // lblModSize
            // 
            this.lblModSize.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblModSize.AutoEllipsis = true;
            this.lblModSize.BackColor = System.Drawing.Color.Transparent;
            this.lblModSize.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblModSize.Location = new System.Drawing.Point(144, 92);
            this.lblModSize.Name = "lblModSize";
            this.lblModSize.Size = new System.Drawing.Size(212, 18);
            this.lblModSize.TabIndex = 3;
            // 
            // lblModSource
            // 
            this.lblModSource.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblModSource.AutoEllipsis = true;
            this.lblModSource.BackColor = System.Drawing.Color.Transparent;
            this.lblModSource.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblModSource.Location = new System.Drawing.Point(144, 72);
            this.lblModSource.Name = "lblModSource";
            this.lblModSource.Size = new System.Drawing.Size(212, 18);
            this.lblModSource.TabIndex = 2;
            // 
            // lblModName
            // 
            this.lblModName.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblModName.AutoEllipsis = true;
            this.lblModName.BackColor = System.Drawing.Color.Transparent;
            this.lblModName.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblModName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.lblModName.Location = new System.Drawing.Point(144, 12);
            this.lblModName.Name = "lblModName";
            this.lblModName.Size = new System.Drawing.Size(212, 58);
            this.lblModName.TabIndex = 1;
            this.lblModName.Text = "Select a mod";
            // 
            // picMod
            // 
            this.picMod.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.picMod.Location = new System.Drawing.Point(12, 12);
            this.picMod.Name = "picMod";
            this.picMod.Size = new System.Drawing.Size(120, 120);
            this.picMod.TabIndex = 0;
            this.picMod.TabStop = false;
            this.picMod.Paint += new System.Windows.Forms.PaintEventHandler(this.picMod_Paint);
            // 
            // panelBottom
            // 
            this.panelBottom.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelBottom.Controls.Add(this.lblStatus);
            this.panelBottom.Controls.Add(this.progressAnalysis);
            this.panelBottom.Controls.Add(this.btnPlay);
            this.panelBottom.Controls.Add(this.flowBottom);
            this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelBottom.Location = new System.Drawing.Point(0, 652);
            this.panelBottom.Name = "panelBottom";
            this.panelBottom.Padding = new System.Windows.Forms.Padding(12, 8, 12, 12);
            this.panelBottom.Size = new System.Drawing.Size(1280, 60);
            this.panelBottom.TabIndex = 4;
            // 
            // lblStatus
            // 
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.BackColor = System.Drawing.Color.Transparent;
            this.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStatus.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblStatus.Location = new System.Drawing.Point(634, 8);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.lblStatus.Size = new System.Drawing.Size(354, 40);
            this.lblStatus.TabIndex = 1;
            this.lblStatus.Text = "Ready.";
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // progressAnalysis
            // 
            this.progressAnalysis.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.progressAnalysis.Dock = System.Windows.Forms.DockStyle.Right;
            this.progressAnalysis.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(164)))), ((int)(((byte)(58)))));
            this.progressAnalysis.Location = new System.Drawing.Point(988, 8);
            this.progressAnalysis.MarqueeAnimationSpeed = 30;
            this.progressAnalysis.Name = "progressAnalysis";
            this.progressAnalysis.Size = new System.Drawing.Size(110, 40);
            this.progressAnalysis.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.progressAnalysis.TabIndex = 2;
            this.progressAnalysis.Visible = false;
            // 
            // btnPlay
            // 
            this.btnPlay.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(57)))), ((int)(((byte)(43)))));
            this.btnPlay.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnPlay.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(99)))), ((int)(((byte)(87)))));
            this.btnPlay.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(118)))), ((int)(((byte)(35)))), ((int)(((byte)(26)))));
            this.btnPlay.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(210)))), ((int)(((byte)(67)))), ((int)(((byte)(52)))));
            this.btnPlay.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPlay.Font = new System.Drawing.Font("Segoe UI", 11.25F, System.Drawing.FontStyle.Bold);
            this.btnPlay.ForeColor = System.Drawing.Color.White;
            this.btnPlay.Location = new System.Drawing.Point(1098, 8);
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(170, 40);
            this.btnPlay.TabIndex = 3;
            this.btnPlay.Text = "▶  Play";
            this.toolTip.SetToolTip(this.btnPlay, "Write mod_list.txt with the active mods and start the game (Enter)");
            this.btnPlay.UseVisualStyleBackColor = false;
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
            // 
            // flowBottom
            // 
            this.flowBottom.AutoSize = true;
            this.flowBottom.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.flowBottom.Controls.Add(this.lblTheme);
            this.flowBottom.Controls.Add(this.cmbTheme);
            this.flowBottom.Controls.Add(this.lblLanguage);
            this.flowBottom.Controls.Add(this.cmbLanguage);
            this.flowBottom.Controls.Add(this.btnSettings);
            this.flowBottom.Controls.Add(this.btnRefresh);
            this.flowBottom.Controls.Add(this.btnSort);
            this.flowBottom.Controls.Add(this.btnCheckMods);
            this.flowBottom.Controls.Add(this.btnFiles);
            this.flowBottom.Dock = System.Windows.Forms.DockStyle.Left;
            this.flowBottom.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.flowBottom.Location = new System.Drawing.Point(12, 8);
            this.flowBottom.Name = "flowBottom";
            this.flowBottom.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flowBottom.Size = new System.Drawing.Size(622, 40);
            this.flowBottom.TabIndex = 0;
            this.flowBottom.WrapContents = false;
            // 
            // lblTheme
            // 
            this.lblTheme.AutoSize = true;
            this.lblTheme.BackColor = System.Drawing.Color.Transparent;
            this.lblTheme.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblTheme.Location = new System.Drawing.Point(0, 12);
            this.lblTheme.Margin = new System.Windows.Forms.Padding(0, 6, 6, 0);
            this.lblTheme.Name = "lblTheme";
            this.lblTheme.Size = new System.Drawing.Size(44, 15);
            this.lblTheme.TabIndex = 0;
            this.lblTheme.Text = "Theme";
            // 
            // cmbTheme
            // 
            this.cmbTheme.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.cmbTheme.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTheme.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cmbTheme.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.cmbTheme.Items.AddRange(new object[] {
            "Dark",
            "Light"});
            this.cmbTheme.Location = new System.Drawing.Point(50, 8);
            this.cmbTheme.Margin = new System.Windows.Forms.Padding(0, 2, 12, 0);
            this.cmbTheme.Name = "cmbTheme";
            this.cmbTheme.Size = new System.Drawing.Size(80, 23);
            this.cmbTheme.TabIndex = 1;
            this.cmbTheme.SelectionChangeCommitted += new System.EventHandler(this.cmbTheme_SelectionChangeCommitted);
            // 
            // lblLanguage
            // 
            this.lblLanguage.AutoSize = true;
            this.lblLanguage.BackColor = System.Drawing.Color.Transparent;
            this.lblLanguage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            this.lblLanguage.Location = new System.Drawing.Point(142, 12);
            this.lblLanguage.Margin = new System.Windows.Forms.Padding(0, 6, 6, 0);
            this.lblLanguage.Name = "lblLanguage";
            this.lblLanguage.Size = new System.Drawing.Size(59, 15);
            this.lblLanguage.TabIndex = 7;
            this.lblLanguage.Text = "Language";
            // 
            // cmbLanguage
            // 
            this.cmbLanguage.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.cmbLanguage.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbLanguage.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cmbLanguage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.cmbLanguage.Location = new System.Drawing.Point(207, 8);
            this.cmbLanguage.Margin = new System.Windows.Forms.Padding(0, 2, 12, 0);
            this.cmbLanguage.Name = "cmbLanguage";
            this.cmbLanguage.Size = new System.Drawing.Size(110, 23);
            this.cmbLanguage.TabIndex = 8;
            this.toolTip.SetToolTip(this.cmbLanguage, "Language of the launcher. Every .json file in the Languages folder is a language.");
            this.cmbLanguage.DropDown += new System.EventHandler(this.cmbLanguage_DropDown);
            this.cmbLanguage.SelectionChangeCommitted += new System.EventHandler(this.cmbLanguage_SelectionChangeCommitted);
            // 
            // btnSettings
            // 
            this.btnSettings.AutoSize = true;
            this.btnSettings.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnSettings.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSettings.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSettings.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSettings.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnSettings.Location = new System.Drawing.Point(142, 6);
            this.btnSettings.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Size = new System.Drawing.Size(80, 28);
            this.btnSettings.TabIndex = 2;
            this.btnSettings.Text = "Settings…";
            this.btnSettings.UseVisualStyleBackColor = false;
            this.btnSettings.Click += new System.EventHandler(this.btnSettings_Click);
            // 
            // btnRefresh
            // 
            this.btnRefresh.AutoSize = true;
            this.btnRefresh.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnRefresh.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnRefresh.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnRefresh.Location = new System.Drawing.Point(228, 6);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(80, 28);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = "Refresh";
            this.toolTip.SetToolTip(this.btnRefresh, "Scan the mod folders again (F5)");
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // btnSort
            // 
            this.btnSort.AutoSize = true;
            this.btnSort.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnSort.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSort.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnSort.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnSort.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSort.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnSort.Location = new System.Drawing.Point(314, 6);
            this.btnSort.Margin = new System.Windows.Forms.Padding(0);
            this.btnSort.Name = "btnSort";
            this.btnSort.Size = new System.Drawing.Size(80, 28);
            this.btnSort.TabIndex = 4;
            this.btnSort.Text = "Sort A-Z";
            this.toolTip.SetToolTip(this.btnSort, "Sort the load order by pack name, like the game does by default");
            this.btnSort.UseVisualStyleBackColor = false;
            this.btnSort.Click += new System.EventHandler(this.btnSort_Click);
            // 
            // btnCheckMods
            // 
            this.btnCheckMods.AutoSize = true;
            this.btnCheckMods.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnCheckMods.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnCheckMods.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnCheckMods.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnCheckMods.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCheckMods.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnCheckMods.Location = new System.Drawing.Point(400, 6);
            this.btnCheckMods.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.btnCheckMods.Name = "btnCheckMods";
            this.btnCheckMods.Size = new System.Drawing.Size(100, 28);
            this.btnCheckMods.TabIndex = 6;
            this.btnCheckMods.Text = "Check mods";
            this.toolTip.SetToolTip(this.btnCheckMods, "Looks for things that make the game crash: outdated or broken tables, references " +
        "to things that don\'t exist, game tables replaced");
            this.btnCheckMods.UseVisualStyleBackColor = false;
            this.btnCheckMods.Click += new System.EventHandler(this.btnCheckMods_Click);
            // 
            // btnFiles
            // 
            this.btnFiles.AutoSize = true;
            this.btnFiles.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnFiles.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnFiles.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.btnFiles.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.btnFiles.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnFiles.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.btnFiles.Location = new System.Drawing.Point(506, 6);
            this.btnFiles.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.btnFiles.Name = "btnFiles";
            this.btnFiles.Size = new System.Drawing.Size(110, 28);
            this.btnFiles.TabIndex = 5;
            this.btnFiles.Text = "Launcher files ▾";
            this.toolTip.SetToolTip(this.btnFiles, "Presets, settings and backups of the launcher");
            this.btnFiles.UseVisualStyleBackColor = false;
            this.btnFiles.Click += new System.EventHandler(this.btnFiles_Click);
            // 
            // contextFiles
            // 
            this.contextFiles.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menuOpenLauncherFolder,
            this.menuOpenPresetsFolder,
            this.menuOpenLanguagesFolder,
            this.menuFilesSeparator1,
            this.menuSaveBackup,
            this.menuRestoreBackup,
            this.menuFilesSeparator2,
            this.menuOpenGameFolder});
            this.contextFiles.Name = "contextFiles";
            this.contextFiles.Size = new System.Drawing.Size(243, 148);
            // 
            // menuOpenLauncherFolder
            // 
            this.menuOpenLauncherFolder.Name = "menuOpenLauncherFolder";
            this.menuOpenLauncherFolder.Size = new System.Drawing.Size(242, 22);
            this.menuOpenLauncherFolder.Text = "Open launcher folder";
            this.menuOpenLauncherFolder.ToolTipText = "Settings, presets, movie pack backups and Workshop cache (%APPDATA%\\TotalWarModLauncher" +
    ")";
            this.menuOpenLauncherFolder.Click += new System.EventHandler(this.menuOpenLauncherFolder_Click);
            // 
            // menuOpenPresetsFolder
            // 
            this.menuOpenPresetsFolder.Name = "menuOpenPresetsFolder";
            this.menuOpenPresetsFolder.Size = new System.Drawing.Size(242, 22);
            this.menuOpenPresetsFolder.Text = "Open presets folder";
            this.menuOpenPresetsFolder.ToolTipText = "One .json file for each preset";
            this.menuOpenPresetsFolder.Click += new System.EventHandler(this.menuOpenPresetsFolder_Click);
            // 
            // menuOpenLanguagesFolder
            // 
            this.menuOpenLanguagesFolder.Name = "menuOpenLanguagesFolder";
            this.menuOpenLanguagesFolder.Size = new System.Drawing.Size(242, 22);
            this.menuOpenLanguagesFolder.Text = "Open languages folder";
            this.menuOpenLanguagesFolder.ToolTipText = "Writes the language files next to the exe, to translate or add one (copy en.json)";
            this.menuOpenLanguagesFolder.Click += new System.EventHandler(this.menuOpenLanguagesFolder_Click);
            // 
            // menuFilesSeparator1
            // 
            this.menuFilesSeparator1.Name = "menuFilesSeparator1";
            this.menuFilesSeparator1.Size = new System.Drawing.Size(239, 6);
            // 
            // menuSaveBackup
            // 
            this.menuSaveBackup.Name = "menuSaveBackup";
            this.menuSaveBackup.Size = new System.Drawing.Size(242, 22);
            this.menuSaveBackup.Text = "Save a backup (.zip)...";
            this.menuSaveBackup.ToolTipText = "Settings, load order, presets and original movie packs in one zip file";
            this.menuSaveBackup.Click += new System.EventHandler(this.menuSaveBackup_Click);
            // 
            // menuRestoreBackup
            // 
            this.menuRestoreBackup.Name = "menuRestoreBackup";
            this.menuRestoreBackup.Size = new System.Drawing.Size(242, 22);
            this.menuRestoreBackup.Text = "Restore a backup...";
            this.menuRestoreBackup.ToolTipText = "Puts back settings, load order and presets from a backup zip";
            this.menuRestoreBackup.Click += new System.EventHandler(this.menuRestoreBackup_Click);
            // 
            // menuFilesSeparator2
            // 
            this.menuFilesSeparator2.Name = "menuFilesSeparator2";
            this.menuFilesSeparator2.Size = new System.Drawing.Size(239, 6);
            // 
            // menuOpenGameFolder
            // 
            this.menuOpenGameFolder.Name = "menuOpenGameFolder";
            this.menuOpenGameFolder.Size = new System.Drawing.Size(242, 22);
            this.menuOpenGameFolder.Text = "Open game folder (mod_list.txt)";
            this.menuOpenGameFolder.Click += new System.EventHandler(this.menuOpenGameFolder_Click);
            // 
            // panelList
            // 
            this.panelList.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.panelList.Controls.Add(this.listMods);
            this.panelList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelList.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.panelList.Location = new System.Drawing.Point(0, 96);
            this.panelList.Name = "panelList";
            this.panelList.Padding = new System.Windows.Forms.Padding(12, 0, 12, 12);
            this.panelList.Size = new System.Drawing.Size(900, 556);
            this.panelList.TabIndex = 3;
            // 
            // contextMods
            // 
            this.contextMods.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menuActivate,
            this.menuDeactivate,
            this.menuConflicts,
            this.menuSeparator1,
            this.menuRename,
            this.menuDelete,
            this.menuOpenWorkshop,
            this.menuSeparatorRename,
            this.menuMoveTop,
            this.menuMoveUp,
            this.menuMoveDown,
            this.menuMoveBottom,
            this.menuSeparator2,
            this.menuSelectAll});
            this.contextMods.Name = "contextMods";
            this.contextMods.Size = new System.Drawing.Size(210, 242);
            this.contextMods.Opening += new System.ComponentModel.CancelEventHandler(this.contextMods_Opening);
            // 
            // menuActivate
            // 
            this.menuActivate.Name = "menuActivate";
            this.menuActivate.Size = new System.Drawing.Size(209, 22);
            this.menuActivate.Text = "Activate";
            this.menuActivate.Click += new System.EventHandler(this.menuActivate_Click);
            // 
            // menuDeactivate
            // 
            this.menuDeactivate.Name = "menuDeactivate";
            this.menuDeactivate.Size = new System.Drawing.Size(209, 22);
            this.menuDeactivate.Text = "Deactivate";
            this.menuDeactivate.Click += new System.EventHandler(this.menuDeactivate_Click);
            // 
            // menuSeparator1
            // 
            this.menuSeparator1.Name = "menuSeparator1";
            this.menuSeparator1.Size = new System.Drawing.Size(206, 6);
            // 
            // menuRename
            // 
            this.menuRename.Name = "menuRename";
            this.menuRename.ShortcutKeyDisplayString = "F2";
            this.menuRename.Size = new System.Drawing.Size(209, 22);
            this.menuRename.Text = "Rename...";
            this.menuRename.ToolTipText = "Renames the .pack file in the data folder (Workshop packs are managed by Steam)";
            this.menuRename.Click += new System.EventHandler(this.menuRename_Click);
            // 
            // menuDelete
            // 
            this.menuDelete.Name = "menuDelete";
            this.menuDelete.ShortcutKeyDisplayString = "Del";
            this.menuDelete.Size = new System.Drawing.Size(209, 22);
            this.menuDelete.Text = "Delete...";
            this.menuDelete.ToolTipText = "Moves the .pack (and its picture) from the data folder to the Recycle Bin";
            this.menuDelete.Click += new System.EventHandler(this.menuDelete_Click);
            // 
            // menuConflicts
            // 
            this.menuConflicts.Name = "menuConflicts";
            this.menuConflicts.Size = new System.Drawing.Size(201, 22);
            this.menuConflicts.Text = "Conflicts...";
            this.menuConflicts.ToolTipText = "Every file, DB row and text this mod wins or loses against the other active mods";
            this.menuConflicts.Click += new System.EventHandler(this.menuConflicts_Click);
            // 
            // menuOpenWorkshop
            // 
            this.menuOpenWorkshop.Name = "menuOpenWorkshop";
            this.menuOpenWorkshop.Size = new System.Drawing.Size(209, 22);
            this.menuOpenWorkshop.Text = "Open in Steam Workshop";
            this.menuOpenWorkshop.ToolTipText = "Opens the mod page in Steam (hold Ctrl to open it in the browser)";
            this.menuOpenWorkshop.Click += new System.EventHandler(this.menuOpenWorkshop_Click);
            // 
            // menuSeparatorRename
            // 
            this.menuSeparatorRename.Name = "menuSeparatorRename";
            this.menuSeparatorRename.Size = new System.Drawing.Size(206, 6);
            // 
            // menuMoveTop
            // 
            this.menuMoveTop.Name = "menuMoveTop";
            this.menuMoveTop.Size = new System.Drawing.Size(209, 22);
            this.menuMoveTop.Text = "Move to top";
            this.menuMoveTop.Click += new System.EventHandler(this.menuMoveTop_Click);
            // 
            // menuMoveUp
            // 
            this.menuMoveUp.Name = "menuMoveUp";
            this.menuMoveUp.ShortcutKeyDisplayString = "Alt+Up";
            this.menuMoveUp.Size = new System.Drawing.Size(209, 22);
            this.menuMoveUp.Text = "Move up";
            this.menuMoveUp.Click += new System.EventHandler(this.btnMoveUp_Click);
            // 
            // menuMoveDown
            // 
            this.menuMoveDown.Name = "menuMoveDown";
            this.menuMoveDown.ShortcutKeyDisplayString = "Alt+Down";
            this.menuMoveDown.Size = new System.Drawing.Size(209, 22);
            this.menuMoveDown.Text = "Move down";
            this.menuMoveDown.Click += new System.EventHandler(this.btnMoveDown_Click);
            // 
            // menuMoveBottom
            // 
            this.menuMoveBottom.Name = "menuMoveBottom";
            this.menuMoveBottom.Size = new System.Drawing.Size(209, 22);
            this.menuMoveBottom.Text = "Move to bottom";
            this.menuMoveBottom.Click += new System.EventHandler(this.menuMoveBottom_Click);
            // 
            // menuSeparator2
            // 
            this.menuSeparator2.Name = "menuSeparator2";
            this.menuSeparator2.Size = new System.Drawing.Size(206, 6);
            // 
            // menuSelectAll
            // 
            this.menuSelectAll.Name = "menuSelectAll";
            this.menuSelectAll.ShortcutKeyDisplayString = "Ctrl+A";
            this.menuSelectAll.Size = new System.Drawing.Size(209, 22);
            this.menuSelectAll.Text = "Select all";
            this.menuSelectAll.Click += new System.EventHandler(this.menuSelectAll_Click);
            // 
            // listMods
            // 
            this.listMods.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.listMods.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.listMods.ContextMenuStrip = this.contextMods;
            this.listMods.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listMods.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawVariable;
            this.listMods.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.listMods.IntegralHeight = false;
            this.listMods.Location = new System.Drawing.Point(12, 0);
            this.listMods.Name = "listMods";
            this.listMods.SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended;
            this.listMods.Size = new System.Drawing.Size(876, 544);
            this.listMods.TabIndex = 0;
            this.listMods.SelectedIndexChanged += new System.EventHandler(this.listMods_SelectedIndexChanged);
            this.listMods.DoubleClick += new System.EventHandler(this.listMods_DoubleClick);
            this.listMods.KeyDown += new System.Windows.Forms.KeyEventHandler(this.listMods_KeyDown);
            // 
            // listConflicts
            // 
            this.listConflicts.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.listConflicts.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.listConflicts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listConflicts.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.listConflicts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.listConflicts.IntegralHeight = false;
            this.listConflicts.ItemHeight = 46;
            this.listConflicts.Location = new System.Drawing.Point(0, 500);
            this.listConflicts.Name = "listConflicts";
            this.listConflicts.Size = new System.Drawing.Size(368, 88);
            this.listConflicts.TabIndex = 2;
            this.toolTip.SetToolTip(this.listConflicts, "Double-click a mod to see every conflict with it");
            this.listConflicts.DoubleClick += new System.EventHandler(this.listConflicts_DoubleClick);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.ClientSize = new System.Drawing.Size(1280, 712);
            this.Controls.Add(this.panelList);
            this.Controls.Add(this.panelSearch);
            this.Controls.Add(this.panelRight);
            this.Controls.Add(this.panelHeader);
            this.Controls.Add(this.panelBottom);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.KeyPreview = true;
            this.MinimumSize = new System.Drawing.Size(960, 540);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "AlexGH91 Total War Mod Launcher";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Shown += new System.EventHandler(this.MainForm_Shown);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.MainForm_KeyDown);
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.flowHeader.ResumeLayout(false);
            this.flowHeader.PerformLayout();
            this.panelSearch.ResumeLayout(false);
            this.panelSearch.PerformLayout();
            this.flowFilters.ResumeLayout(false);
            this.flowFilters.PerformLayout();
            this.panelRight.ResumeLayout(false);
            this.panelWorkshop.ResumeLayout(false);
            this.panelWorkshop.PerformLayout();
            this.panelCard.ResumeLayout(false);
            this.flowCardButtons.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picMod)).EndInit();
            this.panelBottom.ResumeLayout(false);
            this.panelBottom.PerformLayout();
            this.flowBottom.ResumeLayout(false);
            this.flowBottom.PerformLayout();
            this.contextFiles.ResumeLayout(false);
            this.panelList.ResumeLayout(false);
            this.contextMods.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.FlowLayoutPanel flowHeader;
        private System.Windows.Forms.Label lblGame;
        private System.Windows.Forms.ComboBox cmbGame;
        private System.Windows.Forms.Label lblPreset;
        private System.Windows.Forms.ComboBox cmbPreset;
        private System.Windows.Forms.Button btnSavePreset;
        private System.Windows.Forms.Button btnSaveAsPreset;
        private System.Windows.Forms.Button btnDeletePreset;
        private System.Windows.Forms.Label lblCounts;
        private System.Windows.Forms.Panel panelSearch;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.FlowLayoutPanel flowFilters;
        private System.Windows.Forms.RadioButton rbAll;
        private System.Windows.Forms.RadioButton rbActive;
        private System.Windows.Forms.RadioButton rbNotActive;
        private System.Windows.Forms.Panel panelRight;
        private TotalWarModLauncher.Controls.ConflictListBox listConflicts;
        private System.Windows.Forms.Label lblConflictsHeader;
        private System.Windows.Forms.Panel panelCard;
        private System.Windows.Forms.Panel panelWorkshop;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblWorkshopInfo;
        private System.Windows.Forms.LinkLabel linkWorkshop;
        private System.Windows.Forms.FlowLayoutPanel flowCardButtons;
        private System.Windows.Forms.Button btnOpenFolder;
        private System.Windows.Forms.Button btnViewPack;
        private System.Windows.Forms.Button btnConflictDetails;
        private System.Windows.Forms.Button btnMoveUp;
        private System.Windows.Forms.Button btnMoveDown;
        private System.Windows.Forms.Label lblModConflicts;
        private System.Windows.Forms.Button btnConvertType;
        private System.Windows.Forms.Label lblModPosition;
        private System.Windows.Forms.Label lblModSize;
        private System.Windows.Forms.Label lblModSource;
        private System.Windows.Forms.Label lblModName;
        private System.Windows.Forms.PictureBox picMod;
        private System.Windows.Forms.Panel panelBottom;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.ProgressBar progressAnalysis;
        private System.Windows.Forms.Button btnPlay;
        private System.Windows.Forms.FlowLayoutPanel flowBottom;
        private System.Windows.Forms.Label lblTheme;
        private System.Windows.Forms.ComboBox cmbTheme;
        private System.Windows.Forms.Label lblLanguage;
        private System.Windows.Forms.ComboBox cmbLanguage;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Button btnSort;
        private System.Windows.Forms.Panel panelList;
        private TotalWarModLauncher.Controls.ModListBox listMods;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.ContextMenuStrip contextMods;
        private System.Windows.Forms.Button btnFiles;
        private System.Windows.Forms.Button btnCheckMods;
        private System.Windows.Forms.ContextMenuStrip contextFiles;
        private System.Windows.Forms.ToolStripMenuItem menuOpenLauncherFolder;
        private System.Windows.Forms.ToolStripMenuItem menuOpenPresetsFolder;
        private System.Windows.Forms.ToolStripMenuItem menuOpenLanguagesFolder;
        private System.Windows.Forms.ToolStripSeparator menuFilesSeparator1;
        private System.Windows.Forms.ToolStripMenuItem menuSaveBackup;
        private System.Windows.Forms.ToolStripMenuItem menuRestoreBackup;
        private System.Windows.Forms.ToolStripSeparator menuFilesSeparator2;
        private System.Windows.Forms.ToolStripMenuItem menuOpenGameFolder;
        private System.Windows.Forms.ToolStripMenuItem menuActivate;
        private System.Windows.Forms.ToolStripMenuItem menuDeactivate;
        private System.Windows.Forms.ToolStripSeparator menuSeparator1;
        private System.Windows.Forms.ToolStripMenuItem menuRename;
        private System.Windows.Forms.ToolStripMenuItem menuDelete;
        private System.Windows.Forms.ToolStripMenuItem menuOpenWorkshop;
        private System.Windows.Forms.ToolStripMenuItem menuConflicts;
        private System.Windows.Forms.ToolStripSeparator menuSeparatorRename;
        private System.Windows.Forms.ToolStripMenuItem menuMoveTop;
        private System.Windows.Forms.ToolStripMenuItem menuMoveUp;
        private System.Windows.Forms.ToolStripMenuItem menuMoveDown;
        private System.Windows.Forms.ToolStripMenuItem menuMoveBottom;
        private System.Windows.Forms.ToolStripSeparator menuSeparator2;
        private System.Windows.Forms.ToolStripMenuItem menuSelectAll;
    }
}
