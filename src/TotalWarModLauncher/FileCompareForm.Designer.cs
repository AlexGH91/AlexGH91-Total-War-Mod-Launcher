namespace TotalWarModLauncher
{
    partial class FileCompareForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblPath = new System.Windows.Forms.Label();
            this.splitSides = new System.Windows.Forms.SplitContainer();
            this.txtWinner = new System.Windows.Forms.RichTextBox();
            this.picWinner = new System.Windows.Forms.PictureBox();
            this.lblWinner = new System.Windows.Forms.Label();
            this.txtLoser = new System.Windows.Forms.RichTextBox();
            this.picLoser = new System.Windows.Forms.PictureBox();
            this.lblLoser = new System.Windows.Forms.Label();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.lblResult = new System.Windows.Forms.Label();
            this.chkActualSize = new System.Windows.Forms.CheckBox();
            this.btnClose = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.splitSides)).BeginInit();
            this.splitSides.Panel1.SuspendLayout();
            this.splitSides.Panel2.SuspendLayout();
            this.splitSides.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picWinner)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.picLoser)).BeginInit();
            this.panelBottom.SuspendLayout();
            this.SuspendLayout();
            //
            // lblPath
            //
            this.lblPath.AutoEllipsis = true;
            this.lblPath.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPath.Location = new System.Drawing.Point(6, 6);
            this.lblPath.Name = "lblPath";
            this.lblPath.Size = new System.Drawing.Size(1088, 24);
            this.lblPath.TabIndex = 0;
            this.lblPath.Text = "file";
            this.lblPath.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblPath.BackColor = System.Drawing.Color.Transparent;
            this.lblPath.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(139)))), ((int)(((byte)(144)))), ((int)(((byte)(153)))));
            //
            // splitSides
            //
            this.splitSides.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitSides.Location = new System.Drawing.Point(6, 30);
            this.splitSides.Name = "splitSides";
            //
            // splitSides.Panel1
            //
            this.splitSides.Panel1.Controls.Add(this.txtWinner);
            this.splitSides.Panel1.Controls.Add(this.picWinner);
            this.splitSides.Panel1.Controls.Add(this.lblWinner);
            //
            // splitSides.Panel2
            //
            this.splitSides.Panel2.Controls.Add(this.txtLoser);
            this.splitSides.Panel2.Controls.Add(this.picLoser);
            this.splitSides.Panel2.Controls.Add(this.lblLoser);
            this.splitSides.Size = new System.Drawing.Size(1088, 586);
            this.splitSides.SplitterDistance = 542;
            this.splitSides.TabIndex = 1;
            this.splitSides.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // lblWinner
            //
            this.lblWinner.AutoEllipsis = true;
            this.lblWinner.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWinner.Location = new System.Drawing.Point(0, 0);
            this.lblWinner.Name = "lblWinner";
            this.lblWinner.Padding = new System.Windows.Forms.Padding(4, 0, 0, 0);
            this.lblWinner.Size = new System.Drawing.Size(540, 26);
            this.lblWinner.TabIndex = 0;
            this.lblWinner.Text = "WINNER (used by the game)";
            this.lblWinner.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblWinner.BackColor = System.Drawing.Color.Transparent;
            this.lblWinner.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // picWinner
            //
            this.picWinner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.picWinner.Location = new System.Drawing.Point(0, 26);
            this.picWinner.Name = "picWinner";
            this.picWinner.Size = new System.Drawing.Size(540, 560);
            this.picWinner.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picWinner.TabIndex = 1;
            this.picWinner.TabStop = false;
            this.picWinner.Visible = false;
            this.picWinner.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // txtWinner
            //
            this.txtWinner.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtWinner.DetectUrls = false;
            this.txtWinner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtWinner.Font = new System.Drawing.Font("Consolas", 9F);
            this.txtWinner.HideSelection = false;
            this.txtWinner.Location = new System.Drawing.Point(0, 26);
            this.txtWinner.Name = "txtWinner";
            this.txtWinner.ReadOnly = true;
            this.txtWinner.Size = new System.Drawing.Size(540, 560);
            this.txtWinner.TabIndex = 2;
            this.txtWinner.Text = "";
            this.txtWinner.WordWrap = false;
            this.txtWinner.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.txtWinner.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // lblLoser
            //
            this.lblLoser.AutoEllipsis = true;
            this.lblLoser.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblLoser.Location = new System.Drawing.Point(0, 0);
            this.lblLoser.Name = "lblLoser";
            this.lblLoser.Padding = new System.Windows.Forms.Padding(4, 0, 0, 0);
            this.lblLoser.Size = new System.Drawing.Size(540, 26);
            this.lblLoser.TabIndex = 0;
            this.lblLoser.Text = "LOSER (ignored)";
            this.lblLoser.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblLoser.BackColor = System.Drawing.Color.Transparent;
            this.lblLoser.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // picLoser
            //
            this.picLoser.Dock = System.Windows.Forms.DockStyle.Fill;
            this.picLoser.Location = new System.Drawing.Point(0, 26);
            this.picLoser.Name = "picLoser";
            this.picLoser.Size = new System.Drawing.Size(540, 560);
            this.picLoser.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picLoser.TabIndex = 1;
            this.picLoser.TabStop = false;
            this.picLoser.Visible = false;
            this.picLoser.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(57)))), ((int)(((byte)(65)))));
            //
            // txtLoser
            //
            this.txtLoser.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtLoser.DetectUrls = false;
            this.txtLoser.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLoser.Font = new System.Drawing.Font("Consolas", 9F);
            this.txtLoser.HideSelection = false;
            this.txtLoser.Location = new System.Drawing.Point(0, 26);
            this.txtLoser.Name = "txtLoser";
            this.txtLoser.ReadOnly = true;
            this.txtLoser.Size = new System.Drawing.Size(540, 560);
            this.txtLoser.TabIndex = 2;
            this.txtLoser.Text = "";
            this.txtLoser.WordWrap = false;
            this.txtLoser.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(32)))), ((int)(((byte)(37)))));
            this.txtLoser.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // panelBottom
            //
            this.panelBottom.Controls.Add(this.lblResult);
            this.panelBottom.Controls.Add(this.chkActualSize);
            this.panelBottom.Controls.Add(this.btnClose);
            this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.Location = new System.Drawing.Point(6, 616);
            this.panelBottom.Name = "panelBottom";
            this.panelBottom.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.panelBottom.Size = new System.Drawing.Size(1088, 38);
            this.panelBottom.TabIndex = 2;
            this.panelBottom.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            //
            // lblResult
            //
            this.lblResult.AutoEllipsis = true;
            this.lblResult.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblResult.Location = new System.Drawing.Point(0, 6);
            this.lblResult.Name = "lblResult";
            this.lblResult.Size = new System.Drawing.Size(768, 32);
            this.lblResult.TabIndex = 0;
            this.lblResult.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblResult.BackColor = System.Drawing.Color.Transparent;
            this.lblResult.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            //
            // chkActualSize
            //
            this.chkActualSize.Dock = System.Windows.Forms.DockStyle.Right;
            this.chkActualSize.Location = new System.Drawing.Point(768, 6);
            this.chkActualSize.Name = "chkActualSize";
            this.chkActualSize.Size = new System.Drawing.Size(220, 32);
            this.chkActualSize.TabIndex = 1;
            this.chkActualSize.Text = "Pictures at actual size (no zoom)";
            this.chkActualSize.CheckedChanged += new System.EventHandler(this.chkActualSize_CheckedChanged);
            this.chkActualSize.BackColor = System.Drawing.Color.Transparent;
            this.chkActualSize.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.chkActualSize.UseVisualStyleBackColor = false;
            //
            // btnClose
            //
            this.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnClose.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnClose.Location = new System.Drawing.Point(988, 6);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(100, 32);
            this.btnClose.TabIndex = 2;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            //
            // FileCompareForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1100, 660);
            this.Controls.Add(this.splitSides);
            this.Controls.Add(this.lblPath);
            this.Controls.Add(this.panelBottom);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(600, 300);
            this.Name = "FileCompareForm";
            this.Padding = new System.Windows.Forms.Padding(6);
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Compare";
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(22)))), ((int)(((byte)(26)))));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(230)))), ((int)(((byte)(227)))));
            this.splitSides.Panel1.ResumeLayout(false);
            this.splitSides.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitSides)).EndInit();
            this.splitSides.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picWinner)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.picLoser)).EndInit();
            this.panelBottom.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Label lblPath;
        private System.Windows.Forms.SplitContainer splitSides;
        private System.Windows.Forms.Label lblWinner;
        private System.Windows.Forms.PictureBox picWinner;
        private System.Windows.Forms.RichTextBox txtWinner;
        private System.Windows.Forms.Label lblLoser;
        private System.Windows.Forms.PictureBox picLoser;
        private System.Windows.Forms.RichTextBox txtLoser;
        private System.Windows.Forms.Panel panelBottom;
        private System.Windows.Forms.Label lblResult;
        private System.Windows.Forms.CheckBox chkActualSize;
        private System.Windows.Forms.Button btnClose;
    }
}
