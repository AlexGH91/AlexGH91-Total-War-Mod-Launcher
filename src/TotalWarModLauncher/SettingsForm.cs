using System;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Game;
using TotalWarModLauncher.Core.Mods;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    public partial class SettingsForm : Form
    {
        // The game these settings are for; the folder check and the texts follow it.
        private GameInfo game = GameInfo.Rome2;

        public SettingsForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            UiText.Attach(this);
        }

        public void LoadSettings(LauncherSettings settings, GameInfo forGame)
        {
            game = forGame ?? GameInfo.Rome2;
            Text = Lang.T("Settings") + "  —  " + game.Name;
            lblGamePath.Text = Lang.T("{0} folder (the one with {1}):", game.Name, game.ExecutableName);
            txtGamePath.Text = settings.GamePath ?? string.Empty;
            chkSteamAppId.Checked = settings.CreateSteamAppIdFile;
            chkCloseOnLaunch.Checked = settings.CloseOnLaunch;
            UpdateStatus();
        }

        public void ApplyTo(LauncherSettings settings)
        {
            settings.GamePath = txtGamePath.Text.Trim();
            settings.CreateSteamAppIdFile = chkSteamAppId.Checked;
            settings.CloseOnLaunch = chkCloseOnLaunch.Checked;
        }

        private void UpdateStatus()
        {
            bool valid = GameInstall.IsValid(txtGamePath.Text.Trim(), game);
            lblGamePathStatus.Text = valid ? "✔ " + Lang.T("{0} found.", game.Name) : Lang.T("{0} and the data folder were not found in this folder.", game.ExecutableName);
            lblGamePathStatus.ForeColor = valid ? Theme.Current.Win : Theme.Current.Lose;
        }

        private void txtGamePath_TextChanged(object sender, EventArgs e)
        {
            UpdateStatus();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = Lang.T("Select the {0} folder (the one with {1})", game.Name, game.ExecutableName);
                dialog.SelectedPath = txtGamePath.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    txtGamePath.Text = dialog.SelectedPath;
                }
            }
        }

        private void btnDetect_Click(object sender, EventArgs e)
        {
            string detected = GameInstall.Detect(game);
            if (detected != null)
            {
                txtGamePath.Text = detected;
            }
            else
            {
                MessageBox.Show(this, Lang.T("{0} was not found in the Steam libraries of this computer.", game.Name), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (!GameInstall.IsValid(txtGamePath.Text.Trim(), game))
            {
                MessageBox.Show(this, Lang.T("Select the folder that contains {0} and the data folder.", game.ExecutableName), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        }
    }
}
