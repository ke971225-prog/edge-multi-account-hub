using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EdgeHub
{
    public static class Theme
    {
        public static readonly Color BgRoot = Color.FromArgb(15, 17, 23);
        public static readonly Color BgRail = Color.FromArgb(18, 21, 29);
        public static readonly Color BgSidebar = Color.FromArgb(22, 25, 34);
        public static readonly Color BgTopBar = Color.FromArgb(26, 30, 41);
        public static readonly Color BgDialog = Color.FromArgb(22, 25, 34);
        public static readonly Color BgSurface = Color.FromArgb(30, 35, 48);
        public static readonly Color BgInput = Color.FromArgb(28, 32, 44);
        public static readonly Color BgInputHover = Color.FromArgb(40, 46, 63);
        public static readonly Color BgCardHover = Color.FromArgb(34, 39, 53);
        public static readonly Color BgCardActive = Color.FromArgb(36, 52, 82);
        public static readonly Color Border = Color.FromArgb(44, 51, 70);
        public static readonly Color BorderFocus = Color.FromArgb(79, 140, 255);
        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 252);
        public static readonly Color TextSecondary = Color.FromArgb(148, 160, 184);
        public static readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        public static readonly Color AccentBlueHover = Color.FromArgb(79, 146, 255);
        public static readonly Color AccentPurple = Color.FromArgb(124, 58, 237);
        public static readonly Color LiveGreen = Color.FromArgb(34, 197, 94);
        public static readonly Color WarnAmber = Color.FromArgb(245, 158, 11);
        public static readonly Color DangerRed = Color.FromArgb(239, 68, 68);

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            if (d <= 0 || bounds.Width <= d || bounds.Height <= d)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class ModernButton : Control, IButtonControl
    {
        private bool _hover = false;
        private bool _pressed = false;
        private Color _bgColor = Theme.BgInput;
        private Color _hoverColor = Theme.BgInputHover;
        private Color _borderColor = Theme.Border;
        private int _cornerRadius = 15;
        private bool _autoWidth = false;

        public Color BgColor
        {
            get { return _bgColor; }
            set { _bgColor = value; Invalidate(); }
        }

        public Color HoverColor
        {
            get { return _hoverColor; }
            set { _hoverColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; Invalidate(); }
        }

        public bool AutoWidth
        {
            get { return _autoWidth; }
            set { _autoWidth = value; UpdateAutoWidth(); }
        }

        public DialogResult DialogResult { get; set; }

        public void NotifyDefault(bool value) { }

        public void PerformClick()
        {
            if (!Enabled) return;
            OnClick(EventArgs.Empty);
            if (DialogResult != DialogResult.None)
            {
                Form f = FindForm();
                if (f != null) f.DialogResult = DialogResult;
            }
        }

        public ModernButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 8.5f);
            Cursor = Cursors.Hand;
            Size = new Size(84, 30);
            DialogResult = DialogResult.None;
        }

        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                UpdateAutoWidth();
                Invalidate();
            }
        }

        private void UpdateAutoWidth()
        {
            if (!_autoWidth) return;
            using (Graphics g = CreateGraphics())
            {
                SizeF sz = g.MeasureString(Text ?? "", Font);
                int w = Math.Max(34, (int)Math.Ceiling(sz.Width) + Padding.Left + Padding.Right + 18);
                if (Width != w) Width = w;
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool wasPressed = _pressed;
            _pressed = false;
            Invalidate();
            if (wasPressed && Enabled && ClientRectangle.Contains(e.Location) && DialogResult != DialogResult.None)
            {
                Form f = FindForm();
                if (f != null) f.DialogResult = DialogResult;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = !Enabled ? Color.FromArgb(24, 27, 36) : (_pressed ? Theme.BgCardActive : (_hover ? _hoverColor : _bgColor));
            Color fg = !Enabled ? Color.FromArgb(88, 96, 116) : ForeColor;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int r = Math.Min(_cornerRadius, Height / 2);
            using (GraphicsPath gp = Theme.RoundedRect(rect, r))
            using (SolidBrush sb = new SolidBrush(bg))
            {
                g.FillPath(sb, gp);
                if (_borderColor != Color.Empty && _borderColor.A > 0)
                {
                    using (Pen pen = new Pen(_hover && Enabled ? Theme.BorderFocus : _borderColor, 1f))
                    {
                        g.DrawPath(pen, gp);
                    }
                }
            }

            using (SolidBrush tb = new SolidBrush(fg))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    public class DarkInputBox : Panel
    {
        private readonly TextBox _tb;
        private bool _focused = false;

        public override string Text
        {
            get { return _tb.Text; }
            set { _tb.Text = value ?? ""; }
        }

        public DarkInputBox()
        {
            Height = 34;
            BackColor = Theme.BgInput;
            Padding = new Padding(10, 7, 10, 5);

            _tb = new TextBox();
            _tb.Dock = DockStyle.Fill;
            _tb.BackColor = Theme.BgInput;
            _tb.ForeColor = Theme.TextPrimary;
            _tb.BorderStyle = BorderStyle.None;
            _tb.Font = new Font("Microsoft YaHei UI", 9.5f);
            _tb.GotFocus += delegate(object s, EventArgs e) { _focused = true; Invalidate(); };
            _tb.LostFocus += delegate(object s, EventArgs e) { _focused = false; Invalidate(); };
            _tb.TextChanged += delegate(object s, EventArgs e) { OnTextChanged(e); };
            Controls.Add(_tb);
        }

        public TextBox InnerTextBox
        {
            get { return _tb; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.RoundedRect(rect, 8))
            using (SolidBrush bg = new SolidBrush(Theme.BgInput))
            using (Pen pen = new Pen(_focused ? Theme.BorderFocus : Theme.Border, 1f))
            {
                g.FillPath(bg, gp);
                g.DrawPath(pen, gp);
            }
        }
    }

    public class SegmentedToggle : Control
    {
        private readonly List<string> _options = new List<string>();
        private int _selectedIndex = 0;
        private int _hoverIndex = -1;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < _options.Count && value != _selectedIndex)
                {
                    _selectedIndex = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public SegmentedToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Font = new Font("Microsoft YaHei UI", 8.5f);
            Cursor = Cursors.Hand;
            Size = new Size(240, 34);
        }

        public void SetOptions(params string[] options)
        {
            _options.Clear();
            if (options != null) _options.AddRange(options);
            if (_selectedIndex >= _options.Count) _selectedIndex = 0;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_options.Count == 0) return;
            int idx = (int)(e.X / ((float)Width / _options.Count));
            if (idx < 0 || idx >= _options.Count) idx = -1;
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _options.Count == 0) return;
            int idx = (int)(e.X / ((float)Width / _options.Count));
            if (idx >= 0 && idx < _options.Count)
            {
                SelectedIndex = idx;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.RoundedRect(outer, 10))
            using (SolidBrush bg = new SolidBrush(Theme.BgRoot))
            using (Pen bp = new Pen(Theme.Border, 1f))
            {
                g.FillPath(bg, gp);
                g.DrawPath(bp, gp);
            }

            if (_options.Count == 0) return;
            float segW = (float)Width / _options.Count;

            for (int i = 0; i < _options.Count; i++)
            {
                Rectangle segRect = new Rectangle((int)(i * segW) + 3, 3, (int)segW - 6, Height - 6);
                if (i == _selectedIndex)
                {
                    using (GraphicsPath sgp = Theme.RoundedRect(segRect, 8))
                    using (SolidBrush sb = new SolidBrush(Theme.AccentBlue))
                    {
                        g.FillPath(sb, sgp);
                    }
                }
                else if (i == _hoverIndex)
                {
                    using (GraphicsPath sgp = Theme.RoundedRect(segRect, 8))
                    using (SolidBrush sb = new SolidBrush(Theme.BgInput))
                    {
                        g.FillPath(sb, sgp);
                    }
                }

                Color fg = (i == _selectedIndex) ? Color.White : Theme.TextSecondary;
                using (SolidBrush tb = new SolidBrush(fg))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(_options[i], Font, tb, segRect, sf);
                }
            }
        }
    }

    public class DarkComboBox : ComboBox
    {
        public DarkComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.BgInput;
            ForeColor = Theme.TextPrimary;
            ItemHeight = 26;
            DrawItem += OnDrawComboItem;
        }

        private void OnDrawComboItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Theme.BgCardActive : Theme.BgInput;
            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(b, e.Bounds);
            }
            string text = Items[e.Index].ToString();
            using (SolidBrush tb = new SolidBrush(Theme.TextPrimary))
            {
                StringFormat sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                Rectangle r = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top, e.Bounds.Width - 14, e.Bounds.Height);
                e.Graphics.DrawString(text, Font, tb, r, sf);
            }
        }
    }

    public class FloatingActionItem
    {
        public bool IsSeparator { get; set; }
        public string Glyph { get; set; }
        public string Text { get; set; }
        public Color TextColor { get; set; }
        public Action OnClick { get; set; }

        public static FloatingActionItem Separator()
        {
            FloatingActionItem it = new FloatingActionItem();
            it.IsSeparator = true;
            return it;
        }

        public static FloatingActionItem Action(string glyph, string text, Action onClick, Color? color = null)
        {
            FloatingActionItem it = new FloatingActionItem();
            it.IsSeparator = false;
            it.Glyph = glyph ?? "";
            it.Text = text ?? "";
            it.TextColor = color.HasValue ? color.Value : Theme.TextPrimary;
            it.OnClick = onClick;
            return it;
        }
    }

    public class FloatingActionMenu : Form
    {
        private readonly List<FloatingActionItem> _items;
        private readonly List<Rectangle> _itemRects = new List<Rectangle>();
        private Control _ownerControl;
        private int _hoverIndex = -1;

        public FloatingActionMenu(Control ownerControl, List<FloatingActionItem> items)
        {
            _ownerControl = ownerControl;
            _items = items ?? new List<FloatingActionItem>();
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.BgTopBar;
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9f);

            int y = 8;
            int width = 228;
            foreach (FloatingActionItem item in _items)
            {
                if (item.IsSeparator)
                {
                    _itemRects.Add(new Rectangle(12, y + 4, width - 24, 1));
                    y += 9;
                }
                else
                {
                    _itemRects.Add(new Rectangle(6, y, width - 12, 34));
                    y += 36;
                }
            }
            ClientSize = new Size(width, y + 8);
            Deactivate += delegate(object s, EventArgs e) { Close(); };
        }

        public static void ShowMenu(Control owner, Point clientPoint, List<FloatingActionItem> items)
        {
            if (items == null || items.Count == 0) return;
            FloatingActionMenu menu = new FloatingActionMenu(owner, items);
            Point screenPt = owner.PointToScreen(clientPoint);
            Rectangle work = Screen.FromPoint(screenPt).WorkingArea;
            int x = Math.Min(screenPt.X, work.Right - menu.Width - 8);
            int y = Math.Min(screenPt.Y, work.Bottom - menu.Height - 8);
            menu.Location = new Point(Math.Max(work.Left + 4, x), Math.Max(work.Top + 4, y));
            menu.Show(owner);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int next = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                if (!_items[i].IsSeparator && _itemRects[i].Contains(e.Location))
                {
                    next = i;
                    break;
                }
            }
            if (next != _hoverIndex)
            {
                _hoverIndex = next;
                Cursor = (_hoverIndex >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _items.Count; i++)
            {
                if (!_items[i].IsSeparator && _itemRects[i].Contains(e.Location))
                {
                    Action cb = _items[i].OnClick;
                    Control targetOwner = _ownerControl;
                    Close();
                    if (cb != null)
                    {
                        if (targetOwner != null && targetOwner.IsHandleCreated && !targetOwner.IsDisposed)
                        {
                            targetOwner.BeginInvoke(new MethodInvoker(delegate() { cb(); }));
                        }
                        else
                        {
                            cb();
                        }
                    }
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath gp = Theme.RoundedRect(outer, 10))
            using (SolidBrush bg = new SolidBrush(Theme.BgTopBar))
            using (Pen border = new Pen(Theme.Border, 1f))
            {
                g.FillPath(bg, gp);
                g.DrawPath(border, gp);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                FloatingActionItem item = _items[i];
                Rectangle r = _itemRects[i];
                if (item.IsSeparator)
                {
                    using (Pen sp = new Pen(Theme.Border))
                    {
                        g.DrawLine(sp, r.Left, r.Top, r.Right, r.Top);
                    }
                    continue;
                }

                if (i == _hoverIndex)
                {
                    using (GraphicsPath hgp = Theme.RoundedRect(r, 7))
                    using (SolidBrush hb = new SolidBrush(Theme.BgCardActive))
                    {
                        g.FillPath(hb, hgp);
                    }
                }

                using (SolidBrush gb = new SolidBrush(Theme.TextSecondary))
                using (SolidBrush tb = new SolidBrush(item.TextColor))
                {
                    StringFormat gf = new StringFormat();
                    gf.Alignment = StringAlignment.Center;
                    gf.LineAlignment = StringAlignment.Center;
                    g.DrawString(item.Glyph, Font, gb, new Rectangle(r.Left + 6, r.Top, 22, r.Height), gf);

                    StringFormat tf = new StringFormat();
                    tf.LineAlignment = StringAlignment.Center;
                    g.DrawString(item.Text, Font, tb, new Rectangle(r.Left + 32, r.Top, r.Width - 38, r.Height), tf);
                }
            }
        }
    }

    public static class DarkMessageDialog
    {
        public static DialogResult Show(IWin32Window owner, string message, string title, bool yesNo)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = title;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(430, 186);
                dlg.BackColor = Theme.BgDialog;
                dlg.ForeColor = Theme.TextPrimary;
                dlg.Font = new Font("Microsoft YaHei UI", 9.5f);

                Label lbl = new Label();
                lbl.Text = message;
                lbl.Location = new Point(22, 20);
                lbl.Size = new Size(386, 98);
                lbl.ForeColor = Theme.TextPrimary;
                dlg.Controls.Add(lbl);

                if (yesNo)
                {
                    ModernButton noBtn = new ModernButton();
                    noBtn.Text = "取消";
                    noBtn.Size = new Size(88, 32);
                    noBtn.Location = new Point(224, 136);
                    noBtn.DialogResult = DialogResult.No;
                    dlg.Controls.Add(noBtn);

                    ModernButton yesBtn = new ModernButton();
                    yesBtn.Text = "确定";
                    yesBtn.BgColor = Theme.AccentBlue;
                    yesBtn.HoverColor = Theme.AccentBlueHover;
                    yesBtn.BorderColor = Color.Transparent;
                    yesBtn.ForeColor = Color.White;
                    yesBtn.Size = new Size(88, 32);
                    yesBtn.Location = new Point(320, 136);
                    yesBtn.DialogResult = DialogResult.Yes;
                    dlg.Controls.Add(yesBtn);
                    dlg.AcceptButton = yesBtn;
                    dlg.CancelButton = noBtn;
                }
                else
                {
                    ModernButton okBtn = new ModernButton();
                    okBtn.Text = "知道了";
                    okBtn.BgColor = Theme.AccentBlue;
                    okBtn.HoverColor = Theme.AccentBlueHover;
                    okBtn.BorderColor = Color.Transparent;
                    okBtn.ForeColor = Color.White;
                    okBtn.Size = new Size(92, 32);
                    okBtn.Location = new Point(316, 136);
                    okBtn.DialogResult = DialogResult.OK;
                    dlg.Controls.Add(okBtn);
                    dlg.AcceptButton = okBtn;
                }

                return dlg.ShowDialog(owner);
            }
        }
    }
}
