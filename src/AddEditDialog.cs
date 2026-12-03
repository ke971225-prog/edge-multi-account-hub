using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace EdgeHub
{
    public class AddEditDialog : Form
    {
        private DarkInputBox _nameBox;
        private SegmentedToggle _sectionToggle;
        private SegmentedToggle _modeToggle;
        private SegmentedToggle _sourceToggle;
        private DarkComboBox _profileCombo;
        private DarkInputBox _customDirBox;
        private ModernButton _browseDirBtn;
        private Label _newIsolatedHint;
        private DarkInputBox _urlBox;
        private DarkComboBox _badgeBox;
        private DarkComboBox _proxyNodeCombo;

        private readonly List<DiscoveredEdgeProfile> _edgeProfiles;
        private readonly List<DiscoveredEdgeProfile> _chromeProfiles;
        private readonly List<DiscoveredEdgeProfile> _firefoxProfiles;
        private readonly AppConfig _config;
        public WorkspaceItem ResultItem { get; private set; }

        public AddEditDialog(
            WorkspaceItem existing,
            List<DiscoveredEdgeProfile> edgeProfiles,
            List<DiscoveredEdgeProfile> chromeProfiles,
            List<DiscoveredEdgeProfile> firefoxProfiles,
            AppConfig config)
        {
            _edgeProfiles = edgeProfiles ?? new List<DiscoveredEdgeProfile>();
            _chromeProfiles = chromeProfiles ?? new List<DiscoveredEdgeProfile>();
            _firefoxProfiles = firefoxProfiles ?? new List<DiscoveredEdgeProfile>();
            _config = config;
            ResultItem = existing != null ? existing.Clone() : new WorkspaceItem();
            if (string.IsNullOrEmpty(ResultItem.Id))
            {
                ResultItem.Id = "item_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            }

            InitializeUi(existing != null);
            LoadValues(existing);
        }

        private void InitializeUi(bool isEdit)
        {
            Text = isEdit ? "编辑工作区入口" : "新增账号 / 应用入口";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(600, 620);
            BackColor = Theme.BgDialog;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            int y = 18;
            AddLabel("显示名称", 24, y);
            _nameBox = new DarkInputBox();
            _nameBox.Location = new Point(24, y + 24);
            _nameBox.Size = new Size(552, 34);
            Controls.Add(_nameBox);

            y += 70;
            AddLabel("分组位置", 24, y);
            AddLabel("窗口模式", 312, y);

            _sectionToggle = new SegmentedToggle();
            _sectionToggle.Location = new Point(24, y + 24);
            _sectionToggle.Size = new Size(264, 34);
            _sectionToggle.SetOptions("收藏置顶", "常规列表");
            Controls.Add(_sectionToggle);

            _modeToggle = new SegmentedToggle();
            _modeToggle.Location = new Point(312, y + 24);
            _modeToggle.Size = new Size(264, 34);
            _modeToggle.SetOptions("应用模式", "完整浏览器");
            Controls.Add(_modeToggle);

            y += 72;
            AddLabel("浏览器内核与账号来源", 24, y);
            _sourceToggle = new SegmentedToggle();
            _sourceToggle.Location = new Point(24, y + 24);
            _sourceToggle.Size = new Size(552, 34);
            _sourceToggle.SetOptions("Edge 账号", "Chrome 账号", "Firefox", "新建隔离", "指定目录");
            _sourceToggle.SelectedIndexChanged += delegate(object s, EventArgs e)
            {
                PopulateProfileCombo();
                UpdateSourceVisibility();
            };
            Controls.Add(_sourceToggle);

            y += 66;
            _profileCombo = new DarkComboBox();
            _profileCombo.Location = new Point(24, y);
            _profileCombo.Size = new Size(552, 30);
            Controls.Add(_profileCombo);

            _customDirBox = new DarkInputBox();
            _customDirBox.Location = new Point(24, y);
            _customDirBox.Size = new Size(452, 34);
            Controls.Add(_customDirBox);

            _browseDirBtn = new ModernButton();
            _browseDirBtn.Text = "浏览...";
            _browseDirBtn.Location = new Point(486, y + 1);
            _browseDirBtn.Size = new Size(90, 32);
            _browseDirBtn.Click += OnBrowseDir;
            Controls.Add(_browseDirBtn);

            _newIsolatedHint = new Label();
            _newIsolatedHint.Text = "将自动在 IsolatedProfiles\\ 下创建全新独立目录，与原浏览器完全隔离、可配独立代理。";
            _newIsolatedHint.ForeColor = Theme.TextSecondary;
            _newIsolatedHint.Font = new Font("Microsoft YaHei UI", 8.5f);
            _newIsolatedHint.Location = new Point(24, y + 6);
            _newIsolatedHint.Size = new Size(552, 24);
            Controls.Add(_newIsolatedHint);

            y += 46;
            AddLabel("快速填入常用网址", 24, y);

            FlowLayoutPanel presetFlow = new FlowLayoutPanel();
            presetFlow.Location = new Point(24, y + 24);
            presetFlow.Size = new Size(552, 72);
            presetFlow.BackColor = Theme.BgDialog;
            presetFlow.WrapContents = true;

            List<PresetSite> presets = PresetSite.All();
            for (int i = 0; i < presets.Count; i++)
            {
                PresetSite site = presets[i];
                ModernButton b = new ModernButton();
                b.Text = site.Label;
                b.Font = new Font("Microsoft YaHei UI", 8.5f);
                b.Padding = new Padding(6, 0, 6, 0);
                b.AutoWidth = true;
                b.Height = 28;
                b.Margin = new Padding(0, 0, 6, 6);
                b.Tag = site;
                b.Click += OnPresetClicked;
                presetFlow.Controls.Add(b);
            }
            Controls.Add(presetFlow);

            y += 104;
            AddLabel("目标网址", 24, y);
            _urlBox = new DarkInputBox();
            _urlBox.Location = new Point(24, y + 24);
            _urlBox.Size = new Size(412, 34);
            Controls.Add(_urlBox);

            AddLabel("标签徽章", 448, y);
            _badgeBox = new DarkComboBox();
            _badgeBox.Location = new Point(448, y + 25);
            _badgeBox.Size = new Size(128, 30);
            _badgeBox.Items.AddRange(new object[] { "Gemini", "Flow", "Colab", "ChatGPT", "Muse", "Claude", "NotebookLM", "AI Studio", "Edge", "Chrome", "Firefox", "指纹" });
            Controls.Add(_badgeBox);

            y += 70;
            AddLabel("代理节点（仅独立隔离目录生效，其他走系统/软路由）", 24, y);

            _proxyNodeCombo = new DarkComboBox();
            _proxyNodeCombo.Location = new Point(24, y + 25);
            _proxyNodeCombo.Size = new Size(444, 30);
            Controls.Add(_proxyNodeCombo);

            ModernButton manageProxyBtn = new ModernButton();
            manageProxyBtn.Text = "🌐 节点池";
            manageProxyBtn.Location = new Point(478, y + 23);
            manageProxyBtn.Size = new Size(98, 32);
            manageProxyBtn.Click += OnManageProxiesClicked;
            Controls.Add(manageProxyBtn);

            y += 72;
            ModernButton cancelBtn = new ModernButton();
            cancelBtn.Text = "取消";
            cancelBtn.Size = new Size(96, 34);
            cancelBtn.Location = new Point(374, y);
            cancelBtn.DialogResult = DialogResult.Cancel;
            Controls.Add(cancelBtn);

            ModernButton okBtn = new ModernButton();
            okBtn.Text = "保存";
            okBtn.BgColor = Theme.AccentBlue;
            okBtn.HoverColor = Theme.AccentBlueHover;
            okBtn.BorderColor = Color.Transparent;
            okBtn.ForeColor = Color.White;
            okBtn.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            okBtn.Size = new Size(96, 34);
            okBtn.Location = new Point(480, y);
            okBtn.Click += OnSaveClicked;
            Controls.Add(okBtn);
        }

        private List<DiscoveredEdgeProfile> CurrentProfileList()
        {
            if (_sourceToggle.SelectedIndex == 1) return _chromeProfiles;
            if (_sourceToggle.SelectedIndex == 2) return _firefoxProfiles;
            return _edgeProfiles;
        }

        private void PopulateProfileCombo()
        {
            _profileCombo.Items.Clear();
            List<DiscoveredEdgeProfile> list = CurrentProfileList();
            foreach (DiscoveredEdgeProfile p in list)
            {
                _profileCombo.Items.Add(p.FriendlyLabel());
            }
            if (_profileCombo.Items.Count == 0)
            {
                _profileCombo.Items.Add("Default");
            }
            _profileCombo.SelectedIndex = 0;
        }

        private void RebuildProxyDropdown(string selectProxyUrl)
        {
            _proxyNodeCombo.Items.Clear();
            _proxyNodeCombo.Items.Add("跟随系统 / 软路由默认（推荐）");
            int selectedIdx = 0;

            if (_config != null && _config.ProxyNodes != null)
            {
                for (int i = 0; i < _config.ProxyNodes.Count; i++)
                {
                    ProxyNode node = _config.ProxyNodes[i];
                    _proxyNodeCombo.Items.Add(node.DisplayLabel());
                    if (!string.IsNullOrEmpty(selectProxyUrl) &&
                        string.Equals(node.ProxyUrl, selectProxyUrl, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIdx = i + 1;
                    }
                }
            }

            if (!string.IsNullOrEmpty(selectProxyUrl) && selectedIdx == 0)
            {
                _proxyNodeCombo.Items.Add("自定义: " + selectProxyUrl);
                selectedIdx = _proxyNodeCombo.Items.Count - 1;
            }

            _proxyNodeCombo.SelectedIndex = selectedIdx;
        }

        private void LoadValues(WorkspaceItem existing)
        {
            if (existing == null)
            {
                _nameBox.Text = "新账号入口";
                _sectionToggle.SelectedIndex = 0;
                _modeToggle.SelectedIndex = 1;
                _sourceToggle.SelectedIndex = 0;
                PopulateProfileCombo();
                _urlBox.Text = "https://gemini.google.com/app";
                _badgeBox.SelectedIndex = 0;
                RebuildProxyDropdown("");
            }
            else
            {
                _nameBox.Text = existing.Name;
                _sectionToggle.SelectedIndex = string.Equals(existing.Section, "pinned", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                _modeToggle.SelectedIndex = string.Equals(existing.Mode, "app", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                _urlBox.Text = existing.Url;

                string targetBadge = string.IsNullOrEmpty(existing.Badge) ? "Edge" : existing.Badge;
                int bIdx = _badgeBox.Items.IndexOf(targetBadge);
                _badgeBox.SelectedIndex = bIdx >= 0 ? bIdx : _badgeBox.Items.Count - 1;

                if (string.Equals(existing.ProfileType, "custom_dir", StringComparison.OrdinalIgnoreCase))
                {
                    _sourceToggle.SelectedIndex = 4;
                    _customDirBox.Text = existing.ProfileDirectory;
                }
                else
                {
                    if (string.Equals(existing.ProfileType, "chrome_profile", StringComparison.OrdinalIgnoreCase)) _sourceToggle.SelectedIndex = 1;
                    else if (string.Equals(existing.ProfileType, "firefox_profile", StringComparison.OrdinalIgnoreCase)) _sourceToggle.SelectedIndex = 2;
                    else _sourceToggle.SelectedIndex = 0;

                    PopulateProfileCombo();
                    List<DiscoveredEdgeProfile> list = CurrentProfileList();
                    int idx = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (string.Equals(list[i].ProfileDirectory, existing.ProfileDirectory, StringComparison.OrdinalIgnoreCase))
                        {
                            idx = i;
                            break;
                        }
                    }
                    if (_profileCombo.Items.Count > idx) _profileCombo.SelectedIndex = idx;
                }
                RebuildProxyDropdown(existing.ProxyServer);
            }

            UpdateSourceVisibility();
        }

        private void UpdateSourceVisibility()
        {
            int src = _sourceToggle.SelectedIndex;
            _profileCombo.Visible = (src == 0 || src == 1 || src == 2);
            _newIsolatedHint.Visible = (src == 3);
            _customDirBox.Visible = (src == 4);
            _browseDirBtn.Visible = (src == 4);
        }

        private void OnManageProxiesClicked(object sender, EventArgs e)
        {
            if (_config == null) return;
            string currentSelected = ResolveSelectedProxyUrl();
            using (ProxyManagerDialog dlg = new ProxyManagerDialog(_config))
            {
                dlg.ShowDialog(this);
                RebuildProxyDropdown(currentSelected);
            }
        }

        private void OnBrowseDir(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "选择独立的浏览器用户数据目录（如 O:\\Gemini_Profiles\\Profile1）";
                if (!string.IsNullOrEmpty(_customDirBox.Text) && Directory.Exists(_customDirBox.Text))
                {
                    fbd.SelectedPath = _customDirBox.Text;
                }
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    _customDirBox.Text = fbd.SelectedPath;
                }
            }
        }

        private void OnPresetClicked(object sender, EventArgs e)
        {
            Control b = sender as Control;
            if (b == null) return;
            PresetSite site = b.Tag as PresetSite;
            if (site == null) return;

            _urlBox.Text = site.Url;
            int idx = _badgeBox.Items.IndexOf(site.Badge);
            if (idx >= 0) _badgeBox.SelectedIndex = idx;
            if (string.IsNullOrEmpty(_nameBox.Text) || _nameBox.Text.StartsWith("新账号入口", StringComparison.Ordinal))
            {
                _nameBox.Text = site.Label;
            }
        }

        private string ResolveSelectedProxyUrl()
        {
            int idx = _proxyNodeCombo.SelectedIndex;
            if (idx <= 0) return "";
            if (_config != null && _config.ProxyNodes != null && (idx - 1) < _config.ProxyNodes.Count)
            {
                return _config.ProxyNodes[idx - 1].ProxyUrl;
            }
            string txt = _proxyNodeCombo.SelectedItem != null ? _proxyNodeCombo.SelectedItem.ToString() : "";
            if (txt.StartsWith("自定义: ", StringComparison.Ordinal))
            {
                return txt.Substring("自定义: ".Length).Trim();
            }
            return "";
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            string name = _nameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                DarkMessageDialog.Show(this, "请填写显示名称。", "提示", false);
                return;
            }

            string url = _urlBox.Text.Trim();
            if (string.IsNullOrEmpty(url))
            {
                url = "edge://newtab";
            }
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("edge://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("chrome://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }

            ResultItem.Name = name;
            ResultItem.Section = _sectionToggle.SelectedIndex == 0 ? "pinned" : "profile";
            ResultItem.Mode = _modeToggle.SelectedIndex == 0 ? "app" : "browser";
            ResultItem.Url = url;
            ResultItem.Badge = _badgeBox.SelectedItem != null ? _badgeBox.SelectedItem.ToString() : "Edge";
            ResultItem.ProxyServer = ResolveSelectedProxyUrl();

            int src = _sourceToggle.SelectedIndex;
            if (src == 0 || src == 1 || src == 2)
            {
                List<DiscoveredEdgeProfile> list = CurrentProfileList();
                int idx = _profileCombo.SelectedIndex;
                ResultItem.BrowserKind = src == 1 ? "chrome" : (src == 2 ? "firefox" : "edge");
                ResultItem.ProfileType = src == 1 ? "chrome_profile" : (src == 2 ? "firefox_profile" : "edge_profile");
                ResultItem.ProfileDirectory = (idx >= 0 && idx < list.Count) ? list[idx].ProfileDirectory : "Default";
            }
            else if (src == 3)
            {
                ResultItem.BrowserKind = "edge";
                ResultItem.ProfileType = "custom_dir";
                string folderName = "Profile_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string dir = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IsolatedProfiles"), folderName);
                Directory.CreateDirectory(dir);
                ResultItem.ProfileDirectory = dir;
            }
            else
            {
                string customPath = _customDirBox.Text.Trim();
                if (string.IsNullOrEmpty(customPath))
                {
                    DarkMessageDialog.Show(this, "请选择或填写本地目录路径。", "提示", false);
                    return;
                }
                Directory.CreateDirectory(customPath);
                ResultItem.BrowserKind = "edge";
                ResultItem.ProfileType = "custom_dir";
                ResultItem.ProfileDirectory = customPath;
            }

            DialogResult = DialogResult.OK;
            Close();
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
