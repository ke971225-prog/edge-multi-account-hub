using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace EdgeHub
{
    public class ProxyManagerDialog : Form
    {
        private readonly AppConfig _config;
        private ListBox _listBox;
        private ModernButton _testAllBtn;
        private Label _statusLabel;
        private bool _testing = false;

        public ProxyManagerDialog(AppConfig config)
        {
            _config = config;
            InitializeUi();
            RefreshList();
        }

        private void InitializeUi()
        {
            Text = "代理节点池管理与测速";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 460);
            BackColor = Theme.BgDialog;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            Label headerLbl = new Label();
            headerLbl.Text = "保存常用局域网代理节点，一键测试延迟与 Gemini 连通性";
            headerLbl.ForeColor = Theme.TextSecondary;
            headerLbl.Location = new Point(20, 16);
            headerLbl.AutoSize = true;
            Controls.Add(headerLbl);

            _testAllBtn = new ModernButton();
            _testAllBtn.Text = "⚡ 一键测速";
            _testAllBtn.BgColor = Theme.AccentBlue;
            _testAllBtn.HoverColor = Theme.AccentBlueHover;
            _testAllBtn.BorderColor = Color.Transparent;
            _testAllBtn.ForeColor = Color.White;
            _testAllBtn.Size = new Size(108, 30);
            _testAllBtn.Location = new Point(512, 12);
            _testAllBtn.Click += OnTestAllClicked;
            Controls.Add(_testAllBtn);

            Panel listBorder = new Panel();
            listBorder.Location = new Point(20, 52);
            listBorder.Size = new Size(600, 326);
            listBorder.BackColor = Theme.BgRoot;
            listBorder.Padding = new Padding(1);
            listBorder.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, listBorder.Width - 1, listBorder.Height - 1);
                }
            };

            _listBox = new ListBox();
            _listBox.Dock = DockStyle.Fill;
            _listBox.BackColor = Theme.BgRoot;
            _listBox.ForeColor = Theme.TextPrimary;
            _listBox.BorderStyle = BorderStyle.None;
            _listBox.DrawMode = DrawMode.OwnerDrawFixed;
            _listBox.ItemHeight = 56;
            _listBox.DrawItem += OnDrawNodeItem;
            listBorder.Controls.Add(_listBox);
            Controls.Add(listBorder);

            _statusLabel = new Label();
            _statusLabel.Text = "提示：新建或编辑账号时可直接下拉选择这里的节点";
            _statusLabel.ForeColor = Theme.TextSecondary;
            _statusLabel.Font = new Font("Microsoft YaHei UI", 8.5f);
            _statusLabel.Location = new Point(20, 392);
            _statusLabel.Size = new Size(600, 20);
            Controls.Add(_statusLabel);

            ModernButton addBtn = new ModernButton();
            addBtn.Text = "+ 添加节点";
            addBtn.Size = new Size(98, 34);
            addBtn.Location = new Point(20, 416);
            addBtn.Click += OnAddNodeClicked;
            Controls.Add(addBtn);

            ModernButton editBtn = new ModernButton();
            editBtn.Text = "✎ 编辑";
            editBtn.Size = new Size(82, 34);
            editBtn.Location = new Point(126, 416);
            editBtn.Click += OnEditNodeClicked;
            Controls.Add(editBtn);

            ModernButton delBtn = new ModernButton();
            delBtn.Text = "删除";
            delBtn.Size = new Size(76, 34);
            delBtn.Location = new Point(216, 416);
            delBtn.Click += OnDeleteNodeClicked;
            Controls.Add(delBtn);

            ModernButton doneBtn = new ModernButton();
            doneBtn.Text = "完成";
            doneBtn.BgColor = Theme.AccentBlue;
            doneBtn.HoverColor = Theme.AccentBlueHover;
            doneBtn.BorderColor = Color.Transparent;
            doneBtn.ForeColor = Color.White;
            doneBtn.Size = new Size(96, 34);
            doneBtn.Location = new Point(524, 416);
            doneBtn.DialogResult = DialogResult.OK;
            Controls.Add(doneBtn);
        }

        private void RefreshList()
        {
            int sel = _listBox.SelectedIndex;
            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            foreach (ProxyNode node in _config.ProxyNodes)
            {
                _listBox.Items.Add(node);
            }
            if (_listBox.Items.Count > 0)
            {
                _listBox.SelectedIndex = (sel >= 0 && sel < _listBox.Items.Count) ? sel : 0;
            }
            _listBox.EndUpdate();
        }

        private void OnDrawNodeItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _listBox.Items.Count) return;
            ProxyNode node = _listBox.Items[e.Index] as ProxyNode;
            if (node == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush bg = new SolidBrush(Theme.BgRoot))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle card = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top + 4, e.Bounds.Width - 16, e.Bounds.Height - 8);
            using (GraphicsPath gp = Theme.RoundedRect(card, 8))
            using (SolidBrush cb = new SolidBrush(selected ? Theme.BgCardActive : Theme.BgSidebar))
            using (Pen cp = new Pen(selected ? Theme.BorderFocus : Theme.Border))
            {
                g.FillPath(cb, gp);
                g.DrawPath(cp, gp);
            }

            using (Font nf = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
            using (SolidBrush nb = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString(node.Name, nf, nb, card.Left + 14, card.Top + 7);
            }

            string sub = node.ProxyUrl + (string.IsNullOrEmpty(node.LastExitIp) ? "" : ("   |   出口 IP: " + node.LastExitIp));
            using (Font sf = new Font("Microsoft YaHei UI", 8f))
            using (SolidBrush sb = new SolidBrush(Theme.TextSecondary))
            {
                g.DrawString(sub, sf, sb, card.Left + 14, card.Top + 28);
            }

            string pillText = "未测速";
            Color pillBg = Theme.BgInput;
            Color pillFg = Theme.TextSecondary;
            if (node.LastLatencyMs >= 0)
            {
                if (node.GeminiOk)
                {
                    pillText = node.LastLatencyMs + " ms · Gemini 正常";
                    pillBg = Color.FromArgb(24, 66, 54);
                    pillFg = Color.FromArgb(110, 231, 183);
                }
                else
                {
                    pillText = node.LastLatencyMs + " ms · 异常/受限";
                    pillBg = Color.FromArgb(74, 34, 34);
                    pillFg = Color.FromArgb(252, 165, 165);
                }
            }

            using (Font pf = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(pillText, pf);
                int pw = Math.Max(74, (int)sz.Width + 16);
                Rectangle pr = new Rectangle(card.Right - pw - 12, card.Top + (card.Height - 24) / 2, pw, 24);
                using (GraphicsPath pgp = Theme.RoundedRect(pr, 6))
                using (SolidBrush pb = new SolidBrush(pillBg))
                {
                    g.FillPath(pb, pgp);
                }
                using (SolidBrush ptb = new SolidBrush(pillFg))
                {
                    StringFormat fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    fmt.LineAlignment = StringAlignment.Center;
                    g.DrawString(pillText, pf, ptb, pr, fmt);
                }
            }
        }

        private void OnAddNodeClicked(object sender, EventArgs e)
        {
            ProxyNode created = ShowNodeEditPrompt(null);
            if (created == null) return;
            _config.ProxyNodes.Add(created);
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RefreshList();
        }

        private void OnEditNodeClicked(object sender, EventArgs e)
        {
            ProxyNode sel = _listBox.SelectedItem as ProxyNode;
            if (sel == null) return;
            ProxyNode edited = ShowNodeEditPrompt(sel);
            if (edited == null) return;
            sel.Name = edited.Name;
            sel.ProxyUrl = edited.ProxyUrl;
            sel.LastExitIp = "";
            sel.LastLatencyMs = -1;
            sel.GeminiOk = false;
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RefreshList();
        }

        private void OnDeleteNodeClicked(object sender, EventArgs e)
        {
            ProxyNode sel = _listBox.SelectedItem as ProxyNode;
            if (sel == null) return;
            _config.ProxyNodes.Remove(sel);
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RefreshList();
        }

        private ProxyNode ShowNodeEditPrompt(ProxyNode existing)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = existing == null ? "添加代理节点" : "编辑代理节点";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(420, 210);
                dlg.BackColor = Theme.BgDialog;
                dlg.ForeColor = Theme.TextPrimary;
                dlg.Font = new Font("Microsoft YaHei UI", 9.5f);

                Label l1 = new Label();
                l1.Text = "节点名称（如：Proxy-Node-1 · 1080）";
                l1.ForeColor = Theme.TextSecondary;
                l1.Location = new Point(20, 18);
                l1.AutoSize = true;
                dlg.Controls.Add(l1);

                TextBox nameBox = new TextBox();
                nameBox.Location = new Point(20, 42);
                nameBox.Width = 380;
                nameBox.BackColor = Theme.BgInput;
                nameBox.ForeColor = Theme.TextPrimary;
                nameBox.BorderStyle = BorderStyle.FixedSingle;
                nameBox.Text = existing != null ? existing.Name : "";
                dlg.Controls.Add(nameBox);

                Label l2 = new Label();
                l2.Text = "代理地址（如：socks5://127.0.0.1:1080）";
                l2.ForeColor = Theme.TextSecondary;
                l2.Location = new Point(20, 82);
                l2.AutoSize = true;
                dlg.Controls.Add(l2);

                TextBox urlBox = new TextBox();
                urlBox.Location = new Point(20, 106);
                urlBox.Width = 380;
                urlBox.BackColor = Theme.BgInput;
                urlBox.ForeColor = Theme.TextPrimary;
                urlBox.BorderStyle = BorderStyle.FixedSingle;
                urlBox.Text = existing != null ? existing.ProxyUrl : "socks5://127.0.0.1:1080";
                dlg.Controls.Add(urlBox);

                ModernButton cancelBtn = new ModernButton();
                cancelBtn.Text = "取消";
                cancelBtn.Size = new Size(86, 32);
                cancelBtn.Location = new Point(220, 156);
                cancelBtn.DialogResult = DialogResult.Cancel;
                dlg.Controls.Add(cancelBtn);

                ModernButton okBtn = new ModernButton();
                okBtn.Text = "保存";
                okBtn.BgColor = Theme.AccentBlue;
                okBtn.HoverColor = Theme.AccentBlueHover;
                okBtn.BorderColor = Color.Transparent;
                okBtn.ForeColor = Color.White;
                okBtn.Size = new Size(86, 32);
                okBtn.Location = new Point(314, 156);
                okBtn.Click += delegate(object s, EventArgs ev)
                {
                    if (string.IsNullOrEmpty(nameBox.Text.Trim()) || string.IsNullOrEmpty(urlBox.Text.Trim()))
                    {
                        DarkMessageDialog.Show(dlg, "请填写节点名称和代理地址。", "提示", false);
                        return;
                    }
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                dlg.Controls.Add(okBtn);

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    ProxyNode n = new ProxyNode();
                    n.Id = existing != null ? existing.Id : ("node_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    n.Name = nameBox.Text.Trim();
                    n.ProxyUrl = urlBox.Text.Trim();
                    return n;
                }
                return null;
            }
        }

        private void OnTestAllClicked(object sender, EventArgs e)
        {
            if (_testing || _config.ProxyNodes.Count == 0) return;
            _testing = true;
            _testAllBtn.Enabled = false;
            _testAllBtn.Text = "测速中...";
            _statusLabel.Text = "正在并发测试各节点出口 IP 与 Gemini 连通性...";

            List<ProxyNode> snapshot = new List<ProxyNode>(_config.ProxyNodes);
            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                foreach (ProxyNode node in snapshot)
                {
                    TestSingleNode(node);
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new MethodInvoker(delegate()
                        {
                            _listBox.Invalidate();
                        }));
                    }
                }

                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new MethodInvoker(delegate()
                    {
                        _testing = false;
                        _testAllBtn.Enabled = true;
                        _testAllBtn.Text = "⚡ 一键测速";
                        _statusLabel.Text = "测速完成！结果已自动保存。";
                        ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                        _listBox.Invalidate();
                    }));
                }
            });
        }

        private static void TestSingleNode(ProxyNode node)
        {
            string proxyArg = FormatCurlProxyArg(node.ProxyUrl);
            if (string.IsNullOrEmpty(proxyArg))
            {
                node.LastLatencyMs = 0;
                node.GeminiOk = false;
                return;
            }

            Stopwatch sw = Stopwatch.StartNew();
            string exitIp = RunCurl(proxyArg + " -4 -s --max-time 7 https://api.ipify.org");
            string geminiCode = RunCurl(proxyArg + " -s -o NUL -w \"%{http_code}\" --max-time 8 https://gemini.google.com/app");
            sw.Stop();

            node.LastExitIp = string.IsNullOrEmpty(exitIp) ? "" : exitIp.Trim();
            node.LastLatencyMs = (int)sw.ElapsedMilliseconds;
            node.GeminiOk = string.Equals(geminiCode != null ? geminiCode.Trim() : "", "200", StringComparison.Ordinal);
        }

        private static string FormatCurlProxyArg(string proxyUrl)
        {
            if (string.IsNullOrEmpty(proxyUrl)) return "";
            string u = proxyUrl.Trim();
            if (u.StartsWith("socks5://", StringComparison.OrdinalIgnoreCase))
            {
                return "--socks5-hostname \"" + u.Substring(9) + "\"";
            }
            if (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return "--proxy \"" + u + "\"";
            }
            return "--socks5-hostname \"" + u + "\"";
        }

        private static string RunCurl(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "curl.exe";
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    return output;
                }
            }
            catch
            {
                return "";
            }
        }
    }
}
