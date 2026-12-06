using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TotalWarModLauncher.Core.Data;
using TotalWarModLauncher.Core.Packs;
using TotalWarModLauncher.Core.Localization;

namespace TotalWarModLauncher
{
    /// <summary>Peek inside a pack (read only). DB tables and locs show as tables, text files as text.</summary>
    public partial class PackViewerForm : Form
    {
        private static readonly HashSet<string> TextExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".lua", ".txt", ".xml", ".csv", ".tsv", ".json", ".battle_script", ".variantmeshdefinition", ".wsmodel",
            ".material", ".xml_temp", ".environment", ".htm", ".html", ".css", ".js", ".md", ".bob", ".fx", ".hlsl",
        };

        private PackFile pack;

        // The grid runs in virtual mode, these are its rows. Some tables have tens of thousands of them.
        private List<object[]> rows = new List<object[]>();

        /// <summary>Table layouts of the game the pack is for (Rome II if not set).</summary>
        public Schema GameSchema { get; set; }

        public PackViewerForm()
        {
            InitializeComponent();
            NativeMethods.SetCueBanner(txtFilter, Lang.T("Filter files…"));
            Theme.Apply(this);
            UiText.Attach(this);
        }

        public void LoadPack(string path)
        {
            pack = PackFile.Read(path);
            Text = Lang.T("Pack Contents: {0}", Path.GetFileName(path));
            lblPackInfo.Text = pack.Version + " · " + pack.FileType + " · " + Lang.T("{0} files", pack.Entries.Count)
                    + (pack.Dependencies.Count > 0 ? " · " + Lang.T("requires: {0}", string.Join(", ", pack.Dependencies)) : string.Empty);
            BuildTree(string.Empty);
        }

        private void BuildTree(string filter)
        {
            treeFiles.BeginUpdate();
            treeFiles.Nodes.Clear();

            var folders = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
            foreach (PackEntry entry in pack.Entries.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase))
            {
                if (filter.Length > 0 && entry.Path.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                string[] parts = entry.Path.Split('/');
                TreeNodeCollection parent = treeFiles.Nodes;
                string folderPath = string.Empty;
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    folderPath += parts[i] + "/";
                    TreeNode folder;
                    if (!folders.TryGetValue(folderPath, out folder))
                    {
                        folder = new TreeNode(parts[i]);
                        folders[folderPath] = folder;
                        parent.Add(folder);
                    }

                    parent = folder.Nodes;
                }

                parent.Add(new TreeNode(parts[parts.Length - 1]) { Tag = entry, ToolTipText = entry.Path });
            }

            if (filter.Length > 0)
            {
                treeFiles.ExpandAll();
            }
            else
            {
                foreach (TreeNode node in treeFiles.Nodes)
                {
                    node.Expand();
                }
            }

            treeFiles.EndUpdate();
        }

        private void treeFiles_AfterSelect(object sender, TreeViewEventArgs e)
        {
            var entry = e.Node.Tag as PackEntry;
            if (entry == null)
            {
                return;
            }

            string info = entry.Path + "   ·   " + Lang.T("{0} bytes", entry.Size.ToString("N0", CultureInfo.InvariantCulture));
            try
            {
                byte[] data = pack.ReadEntryData(entry);
                string table = DbTable.TableNameFromPath(entry.Path);

                if (table != null)
                {
                    DbTable db = DbTable.Decode(data, table, GameSchema ?? Schema.Rome2);
                    ShowGrid(db.Definition.Fields.Select(field => field.Name + (field.IsKey ? " " + Lang.T("[key]") : string.Empty) + "\n" + field.Type).ToArray(), db.Rows);
                    ShowKeyColumnsFirst(db.Definition.KeyColumns());
                    info += "   ·   " + Lang.T("DB table {0}, version {1}, {2} rows", table, db.Version, db.Rows.Count);
                }
                else if (LocFile.IsLocPath(entry.Path))
                {
                    LocFile loc = LocFile.Decode(data);
                    ShowGrid(new[] { Lang.T("Key") + " " + Lang.T("[key]"), Lang.T("Text"), Lang.T("Tooltip") }, loc.Entries.Select(item => new object[] { item.Key, item.Text, item.Tooltip }).ToList());
                    info += "   ·   " + Lang.T("Loc file, {0} entries", loc.Entries.Count);
                }
                else if (TextExtensions.Contains(Path.GetExtension(entry.Path)))
                {
                    ShowText(DecodeText(data));
                }
                else
                {
                    ShowText(Lang.T("Binary file. First bytes:") + "\r\n\r\n" + HexDump(data, 1024));
                }
            }
            catch (Exception error)
            {
                ShowText(Lang.T("Could not decode this file: {0}", error.Message));
            }

            lblFileInfo.Text = info;
        }

        private void ShowGrid(string[] headers, List<object[]> data)
        {
            rows = data;
            gridData.Rows.Clear();
            gridData.Columns.Clear();
            foreach (string header in headers)
            {
                gridData.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, SortMode = DataGridViewColumnSortMode.NotSortable, Width = 140 });
            }

            gridData.RowCount = rows.Count;
            txtPreview.Visible = false;
            gridData.Visible = true;
        }

        /// <summary>Key columns first, so you see what identifies a row right away. Data order stays the same.</summary>
        private void ShowKeyColumnsFirst(int[] keyColumns)
        {
            for (int i = 0; i < keyColumns.Length; i++)
            {
                gridData.Columns[keyColumns[i]].DisplayIndex = i;
                gridData.Columns[keyColumns[i]].Frozen = true;
            }
        }

        private void ShowText(string text)
        {
            rows = new List<object[]>();
            gridData.RowCount = 0;
            gridData.Visible = false;
            txtPreview.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
            txtPreview.Visible = true;
        }

        private void gridData_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (e.RowIndex < rows.Count && e.ColumnIndex < rows[e.RowIndex].Length)
            {
                e.Value = DbTable.ValueToString(rows[e.RowIndex][e.ColumnIndex]);
            }
        }

        private static string DecodeText(byte[] data)
        {
            if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(data, 2, data.Length - 2);
            }

            if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF)
            {
                return Encoding.UTF8.GetString(data, 3, data.Length - 3);
            }

            return Encoding.UTF8.GetString(data);
        }

        private static string HexDump(byte[] data, int max)
        {
            var builder = new StringBuilder();
            int length = Math.Min(data.Length, max);
            for (int offset = 0; offset < length; offset += 16)
            {
                builder.Append(offset.ToString("X8", CultureInfo.InvariantCulture)).Append("  ");
                for (int i = 0; i < 16; i++)
                {
                    builder.Append(offset + i < length ? data[offset + i].ToString("X2", CultureInfo.InvariantCulture) + " " : "   ");
                }

                builder.Append(' ');
                for (int i = 0; i < 16 && offset + i < length; i++)
                {
                    byte value = data[offset + i];
                    builder.Append(value >= 32 && value < 127 ? (char)value : '.');
                }

                builder.Append("\r\n");
            }

            return builder.ToString();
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
    }
}
