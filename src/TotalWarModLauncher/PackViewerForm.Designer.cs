namespace TotalWarModLauncher
{
    partial class PackViewerForm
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
            System.Windows.Forms.DataGridViewCellStyle gridDataStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle gridDataStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle gridDataStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle gridDataStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            this.components = new System.ComponentModel.Container();
            this.splitViewer = new System.Windows.Forms.SplitContainer();
            this.treeFiles = new System.Windows.Forms.TreeView();
            this.txtFilter = new System.Windows.Forms.TextBox();
            this.lblPackInfo = new System.Windows.Forms.Label();
            this.gridData = new System.Windows.Forms.DataGridView();
            this.txtPreview = new System.Windows.Forms.TextBox();
            this.lblFileInfo = new System.Windows.Forms.Label();
            this.filterTimer = new System.Windows.Forms.Timer(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.splitViewer)).BeginInit();
            this.splitViewer.Panel1.SuspendLayout();
            this.splitViewer.Panel2.SuspendLayout();
            this.splitViewer.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridData)).BeginInit();
            this.SuspendLayout();
            //
            // splitViewer
            //
            this.splitViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitViewer.Location = new System.Drawing.Point(0, 0);
            this.splitViewer.Name = "splitViewer";
            this.splitViewer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // splitViewer.Panel1
            //
            this.splitViewer.Panel1.Controls.Add(this.treeFiles);
            this.splitViewer.Panel1.Controls.Add(this.txtFilter);
            this.splitViewer.Panel1.Controls.Add(this.lblPackInfo);
            this.splitViewer.Panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // splitViewer.Panel2
            //
            this.splitViewer.Panel2.Controls.Add(this.gridData);
            this.splitViewer.Panel2.Controls.Add(this.txtPreview);
            this.splitViewer.Panel2.Controls.Add(this.lblFileInfo);
            this.splitViewer.Size = new System.Drawing.Size(1184, 661);
            this.splitViewer.SplitterDistance = 380;
            this.splitViewer.TabIndex = 0;
            this.splitViewer.Panel2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // treeFiles
            //
            this.treeFiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeFiles.HideSelection = false;
            this.treeFiles.Location = new System.Drawing.Point(0, 23);
            this.treeFiles.Name = "treeFiles";
            this.treeFiles.PathSeparator = "/";
            this.treeFiles.Size = new System.Drawing.Size(380, 598);
            this.treeFiles.TabIndex = 1;
            this.treeFiles.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.treeFiles_AfterSelect);
            this.treeFiles.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.treeFiles.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.treeFiles.LineColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.treeFiles.BorderStyle = System.Windows.Forms.BorderStyle.None;
            //
            // txtFilter
            //
            this.txtFilter.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtFilter.Location = new System.Drawing.Point(0, 0);
            this.txtFilter.Name = "txtFilter";
            this.txtFilter.Size = new System.Drawing.Size(380, 23);
            this.txtFilter.TabIndex = 0;
            this.txtFilter.TextChanged += new System.EventHandler(this.txtFilter_TextChanged);
            this.txtFilter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.txtFilter.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.txtFilter.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            //
            // lblPackInfo
            //
            this.lblPackInfo.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblPackInfo.Location = new System.Drawing.Point(0, 621);
            this.lblPackInfo.Name = "lblPackInfo";
            this.lblPackInfo.Padding = new System.Windows.Forms.Padding(2);
            this.lblPackInfo.Size = new System.Drawing.Size(380, 40);
            this.lblPackInfo.TabIndex = 2;
            this.lblPackInfo.Text = "Pack info";
            this.lblPackInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblPackInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            //
            // gridData
            //
            this.gridData.AllowUserToAddRows = false;
            this.gridData.AllowUserToDeleteRows = false;
            this.gridData.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.gridData.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridData.Location = new System.Drawing.Point(0, 40);
            this.gridData.Name = "gridData";
            this.gridData.ReadOnly = true;
            this.gridData.RowHeadersWidth = 60;
            this.gridData.Size = new System.Drawing.Size(800, 621);
            this.gridData.TabIndex = 1;
            this.gridData.VirtualMode = true;
            this.gridData.CellValueNeeded += new System.Windows.Forms.DataGridViewCellValueEventHandler(this.gridData_CellValueNeeded);
            this.gridData.EnableHeadersVisualStyles = false;
            gridDataStyle1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            gridDataStyle1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            gridDataStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            gridDataStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.gridData.DefaultCellStyle = gridDataStyle1;
            gridDataStyle2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(33)))), ((int)(((byte)(36)))), ((int)(((byte)(42)))));
            this.gridData.AlternatingRowsDefaultCellStyle = gridDataStyle2;
            gridDataStyle3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            gridDataStyle3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            gridDataStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.gridData.ColumnHeadersDefaultCellStyle = gridDataStyle3;
            gridDataStyle4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            gridDataStyle4.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            gridDataStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(45)))), ((int)(((byte)(50)))), ((int)(((byte)(58)))));
            this.gridData.RowHeadersDefaultCellStyle = gridDataStyle4;
            this.gridData.BackgroundColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.gridData.GridColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            this.gridData.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridData.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            //
            // txtPreview
            //
            this.txtPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtPreview.Font = new System.Drawing.Font("Consolas", 9.75F);
            this.txtPreview.Location = new System.Drawing.Point(0, 40);
            this.txtPreview.MaxLength = 0;
            this.txtPreview.Multiline = true;
            this.txtPreview.Name = "txtPreview";
            this.txtPreview.ReadOnly = true;
            this.txtPreview.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txtPreview.Size = new System.Drawing.Size(800, 621);
            this.txtPreview.TabIndex = 2;
            this.txtPreview.Visible = false;
            this.txtPreview.WordWrap = false;
            this.txtPreview.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.txtPreview.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.txtPreview.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            //
            // lblFileInfo
            //
            this.lblFileInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblFileInfo.Location = new System.Drawing.Point(0, 0);
            this.lblFileInfo.Name = "lblFileInfo";
            this.lblFileInfo.Padding = new System.Windows.Forms.Padding(4);
            this.lblFileInfo.Size = new System.Drawing.Size(800, 40);
            this.lblFileInfo.TabIndex = 0;
            this.lblFileInfo.Text = "Select a file to see its contents. DB tables and loc files are shown as tables, text files as text.";
            this.lblFileInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblFileInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // filterTimer
            //
            this.filterTimer.Interval = 400;
            this.filterTimer.Tick += new System.EventHandler(this.filterTimer_Tick);
            //
            // PackViewerForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1184, 661);
            this.Controls.Add(this.splitViewer);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimumSize = new System.Drawing.Size(700, 400);
            this.Name = "PackViewerForm";
            this.ShowIcon = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Pack Contents";
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.splitViewer.Panel1.ResumeLayout(false);
            this.splitViewer.Panel1.PerformLayout();
            this.splitViewer.Panel2.ResumeLayout(false);
            this.splitViewer.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitViewer)).EndInit();
            this.splitViewer.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridData)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitViewer;
        private System.Windows.Forms.TreeView treeFiles;
        private System.Windows.Forms.TextBox txtFilter;
        private System.Windows.Forms.Label lblPackInfo;
        private System.Windows.Forms.DataGridView gridData;
        private System.Windows.Forms.TextBox txtPreview;
        private System.Windows.Forms.Label lblFileInfo;
        private System.Windows.Forms.Timer filterTimer;
    }
}
