using System;
using System.Windows.Forms;

namespace TotalWarModLauncher
{
    public partial class ProfileNameForm : Form
    {
        public ProfileNameForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            UiText.Attach(this);
        }

        public string ProfileName
        {
            get { return txtName.Text.Trim(); }
            set { txtName.Text = value; }
        }

        /// <summary>Label above the box, so the same little dialog works for presets and for renaming mods.</summary>
        public string Prompt
        {
            get { return lblName.Text; }
            set { lblName.Text = value; }
        }

        public string OkText
        {
            get { return btnOk.Text; }
            set { btnOk.Text = value; }
        }

        private void txtName_TextChanged(object sender, EventArgs e)
        {
            btnOk.Enabled = ProfileName.Length > 0;
        }
    }
}
