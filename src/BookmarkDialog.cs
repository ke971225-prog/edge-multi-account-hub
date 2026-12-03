using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace EdgeHub
{
    public class BookmarkDialog : Form
    {
        private readonly AppConfig _config;
        private readonly WindowHost _host;
        private readonly List<WorkspaceItem> _chromiumItems = new List<WorkspaceItem>();

        private SegmentedToggle _sourceModeToggle;
        private DarkComboBox _sourceItemCombo;
        private DarkInputBox _customSourceDirBox;
        private ModernButton _browseSourceBtn;

        private DarkComboBox _targetItemCombo;
        private Label _previewCountLabel;

        public BookmarkDialog(AppConfig config, WindowHost host, WorkspaceItem preselectedSource)
        {
            _config = config;
            _host = host;

            foreach (WorkspaceItem it in _config.Items)
            {
                if (string.Equals(it.ProfileType, "edge_profile", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(it.ProfileType, "chrome_profile", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(it.ProfileType, "custom_dir", StringComparison.OrdinalIgnoreCase))
                {
                    _chromiumItems.Add(it);
                }
            }

            InitializeUi(preselectedSource);
        }

        private void InitializeUi(WorkspaceItem preselectedSource)
        {
            Text = "书签导出与跨浏览器迁移";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 420);
            BackColor = Theme.BgDialog;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            int y = 20;
            AddLabel("1. 选择书签来源（支持 Edge / Chrome / 指纹浏览器或自定义目录）", 24, y);
            y += 24;

            _sourceModeToggle = new SegmentedToggle();
            _sourceModeToggle.Location = new Point(24, y);
            _sourceModeToggle.Size = new Size(512, 34);
            _sourceModeToggle.SetOptions("从工作台已有账号读取", "指定指纹浏览器 / 本地目录");
            _sourceModeToggle.SelectedIndexChanged += delegate(object s, EventArgs e)
            {
                UpdateSourceVisibility();
                UpdatePreviewCount();
            };
            Controls.Add(_sourceModeToggle);

            y += 44;
            _sourceItemCombo = new DarkComboBox();
            _sourceItemCombo.Location = new Point(24, y);
            _sourceItemCombo.Size = new Size(512, 30);
            int selIdx = 0;
            for (int i = 0; i < _chromiumItems.Count; i++)
            {
                WorkspaceItem it = _chromiumItems[i];
                _sourceItemCombo.Items.Add("[" + it.BrowserKind.ToUpperInvariant() + "] " + it.Name);
                if (preselectedSource != null && string.Equals(it.Id, preselectedSource.Id, StringComparison.OrdinalIgnoreCase))
                {
                    selIdx = i;
                }
            }
            if (_sourceItemCombo.Items.Count > 0) _sourceItemCombo.SelectedIndex = selIdx;
            _sourceItemCombo.SelectedIndexChanged += delegate(object s, EventArgs e) { UpdatePreviewCount(); };
            Controls.Add(_sourceItemCombo);

            _customSourceDirBox = new DarkInputBox();
            _customSourceDirBox.Location = new Point(24, y);
            _customSourceDirBox.Size = new Size(414, 34);
            _customSourceDirBox.TextChanged += delegate(object s, EventArgs e) { UpdatePreviewCount(); };
            Controls.Add(_customSourceDirBox);

            _browseSourceBtn = new ModernButton();
            _browseSourceBtn.Text = "浏览...";
            _browseSourceBtn.Location = new Point(448, y + 1);
            _browseSourceBtn.Size = new Size(88, 32);
            _browseSourceBtn.Click += OnBrowseSourceDir;
            Controls.Add(_browseSourceBtn);

            y += 42;
            _previewCountLabel = new Label();
            _previewCountLabel.Text = "正在检测书签数量...";
            _previewCountLabel.ForeColor = Theme.AccentBlue;
            _previewCountLabel.Font = new Font("Microsoft YaHei UI", 8.5f);
            _previewCountLabel.Location = new Point(24, y);
            _previewCountLabel.Size = new Size(512, 22);
            Controls.Add(_previewCountLabel);

            y += 38;
            AddLabel("2. 一键导出通用 HTML（兼容 Edge / Chrome / Firefox / 指纹浏览器）", 24, y);
            y += 28;
            ModernButton exportHtmlBtn = new ModernButton();
            exportHtmlBtn.Text = "导出为标准 bookmarks.html 文件";
            exportHtmlBtn.Size = new Size(256, 36);
            exportHtmlBtn.Location = new Point(24, y);
            exportHtmlBtn.Click += OnExportHtmlClicked;
            Controls.Add(exportHtmlBtn);

            y += 54;
            AddLabel("3. 或直接合并导入到目标账号（自动备份原书签为 .bak）", 24, y);
            y += 26;
            _targetItemCombo = new DarkComboBox();
            _targetItemCombo.Location = new Point(24, y);
            _targetItemCombo.Size = new Size(374, 30);
            foreach (WorkspaceItem it in _chromiumItems)
            {
                _targetItemCombo.Items.Add("[" + it.BrowserKind.ToUpperInvariant() + "] " + it.Name);
            }
            if (_targetItemCombo.Items.Count > 0) _targetItemCombo.SelectedIndex = 0;
            Controls.Add(_targetItemCombo);

            ModernButton mergeBtn = new ModernButton();
            mergeBtn.Text = "一键导入目标";
            mergeBtn.BgColor = Theme.AccentBlue;
            mergeBtn.HoverColor = Theme.AccentBlueHover;
            mergeBtn.BorderColor = Color.Transparent;
            mergeBtn.ForeColor = Color.White;
            mergeBtn.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            mergeBtn.Size = new Size(128, 34);
            mergeBtn.Location = new Point(408, y - 2);
            mergeBtn.Click += OnMergeIntoTargetClicked;
            Controls.Add(mergeBtn);

            ModernButton closeBtn = new ModernButton();
            closeBtn.Text = "关闭";
            closeBtn.Size = new Size(92, 34);
            closeBtn.Location = new Point(444, 368);
            closeBtn.DialogResult = DialogResult.OK;
            Controls.Add(closeBtn);

            UpdateSourceVisibility();
            UpdatePreviewCount();
        }

        private void UpdateSourceVisibility()
        {
            bool useItem = (_sourceModeToggle.SelectedIndex == 0);
            _sourceItemCombo.Visible = useItem;
            _customSourceDirBox.Visible = !useItem;
            _browseSourceBtn.Visible = !useItem;
        }

        private string ResolveSourceBookmarksFile()
        {
            if (_sourceModeToggle.SelectedIndex == 0)
            {
                int idx = _sourceItemCombo.SelectedIndex;
                if (idx >= 0 && idx < _chromiumItems.Count)
                {
                    return BookmarkService.ResolveChromiumBookmarksFile(_chromiumItems[idx]);
                }
                return null;
            }
            return BookmarkService.ResolveBookmarksFileInCustomFolder(_customSourceDirBox.Text.Trim());
        }

        private void UpdatePreviewCount()
        {
            string file = ResolveSourceBookmarksFile();
            if (string.IsNullOrEmpty(file) || !File.Exists(file))
            {
                _previewCountLabel.Text = "未检测到 Bookmarks 文件（该账号可能尚未收藏书签，或目录选择有误）";
                _previewCountLabel.ForeColor = Theme.TextSecondary;
                return;
            }

            try
            {
                int count;
                BookmarkService.ReadChromiumBookmarks(file, out count);
                _previewCountLabel.Text = "已检测到 " + count + " 条书签记录  (" + file + ")";
                _previewCountLabel.ForeColor = Theme.LiveGreen;
            }
            catch
            {
                _previewCountLabel.Text = "读取书签文件失败";
                _previewCountLabel.ForeColor = Theme.DangerRed;
            }
        }

        private void OnBrowseSourceDir(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "选择包含 Bookmarks 文件的浏览器数据目录";
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    _customSourceDirBox.Text = fbd.SelectedPath;
                }
            }
        }

        private void OnExportHtmlClicked(object sender, EventArgs e)
        {
            string srcFile = ResolveSourceBookmarksFile();
            if (string.IsNullOrEmpty(srcFile) || !File.Exists(srcFile))
            {
                DarkMessageDialog.Show(this, "当前来源没有可导出的书签文件。", "提示", false);
                return;
            }

            int count;
            List<BookmarkNode> roots = BookmarkService.ReadChromiumBookmarks(srcFile, out count);
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "HTML 书签文件 (*.html)|*.html";
                sfd.FileName = "bookmarks_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".html";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    BookmarkService.ExportToNetscapeHtml(roots, sfd.FileName);
                    DarkMessageDialog.Show(this, "已成功导出 " + count + " 条书签到：\n" + sfd.FileName, "导出完成", false);
                }
            }
        }

        private void OnMergeIntoTargetClicked(object sender, EventArgs e)
        {
            string srcFile = ResolveSourceBookmarksFile();
            if (string.IsNullOrEmpty(srcFile) || !File.Exists(srcFile))
            {
                DarkMessageDialog.Show(this, "当前来源没有可导入的书签文件。", "提示", false);
                return;
            }

            int idx = _targetItemCombo.SelectedIndex;
            if (idx < 0 || idx >= _chromiumItems.Count) return;
            WorkspaceItem target = _chromiumItems[idx];

            if (_host != null && _host.IsRunning(target.Id))
            {
                DialogResult ans = DarkMessageDialog.Show(
                    this,
                    "目标账号 [" + target.Name + "] 当前正在工作台里运行。为防止浏览器内存覆盖写入的书签，需要先释放关闭该窗口再写入，是否继续？",
                    "写入前释放确认",
                    true);
                if (ans != DialogResult.Yes) return;
                _host.CloseHosted(target.Id);
                System.Threading.Thread.Sleep(500);
            }

            string targetFile = BookmarkService.ResolveChromiumBookmarksFile(target);
            int srcCount;
            List<BookmarkNode> roots = BookmarkService.ReadChromiumBookmarks(srcFile, out srcCount);
            string folderName = "导入书签_" + DateTime.Now.ToString("MMdd_HHmm");
            int imported = BookmarkService.MergeBookmarksIntoTarget(roots, targetFile, folderName);

            DarkMessageDialog.Show(
                this,
                "已成功将 " + imported + " 条书签合并导入到 [" + target.Name + "] 的书签栏（文件夹：" + folderName + "）。\n重新打开该账号即可在书签栏看到！",
                "跨浏览器导入完成",
                false);
        }

        private void AddLabel(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Location = new Point(x, y);
            lbl.AutoSize = true;
            lbl.ForeColor = Theme.TextSecondary;
            Controls.Add(lbl);
        }
    }
}
