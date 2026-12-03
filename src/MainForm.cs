using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EdgeHub
{
    internal class RailItem
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public bool IsTool { get; set; }
        public Rectangle Bounds { get; set; }
    }

    internal class BrowserRailPanel : Panel
    {
        private readonly List<RailItem> _items = new List<RailItem>();
        private string _activeKey = "favorites";
        private int _hoverIndex = -1;

        public event Action<string> CategorySelected;
        public event Action<string> ToolClicked;

        public BrowserRailPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.BgRail;
            Width = 66;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            UpdateStyles();

            _items.Add(new RailItem { Key = "favorites", Label = "收藏", IsTool = false });
            _items.Add(new RailItem { Key = "edge", Label = "Edge", IsTool = false });
            _items.Add(new RailItem { Key = "chrome", Label = "Chrome", IsTool = false });
            _items.Add(new RailItem { Key = "firefox", Label = "Firefox", IsTool = false });
            _items.Add(new RailItem { Key = "fingerprint", Label = "指纹", IsTool = false });

            _items.Add(new RailItem { Key = "bookmarks", Label = "书签", IsTool = true });
            _items.Add(new RailItem { Key = "proxies", Label = "节点", IsTool = true });
            LayoutItems();
        }

        public string ActiveKey
        {
            get { return _activeKey; }
            set { _activeKey = value ?? "favorites"; Invalidate(); }
        }

        private void LayoutItems()
        {
            int topY = 56;
            int bottomY = Height - 14;
            for (int i = 0; i < _items.Count; i++)
            {
                if (!_items[i].IsTool)
                {
                    _items[i].Bounds = new Rectangle(8, topY, 50, 52);
                    topY += 58;
                }
            }
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].IsTool)
                {
                    bottomY -= 52;
                    _items[i].Bounds = new Rectangle(8, bottomY, 50, 48);
                    bottomY -= 6;
                }
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutItems();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Bounds.Contains(e.Location)) { idx = i; break; }
            }
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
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
                if (_items[i].Bounds.Contains(e.Location))
                {
                    if (_items[i].IsTool)
                    {
                        if (ToolClicked != null) ToolClicked(_items[i].Key);
                    }
                    else
                    {
                        _activeKey = _items[i].Key;
                        Invalidate();
                        if (CategorySelected != null) CategorySelected(_activeKey);
                    }
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.BgRail);

            // Brand Glyph at top
            Rectangle logoRect = new Rectangle(17, 12, 32, 32);
            using (LinearGradientBrush lgb = new LinearGradientBrush(logoRect, Theme.AccentBlue, Theme.AccentPurple, 45f))
            using (GraphicsPath gp = Theme.RoundedRect(logoRect, 9))
            {
                g.FillPath(lgb, gp);
            }
            using (Pen wp = new Pen(Color.White, 1.7f))
            {
                g.DrawRectangle(wp, 24, 21, 11, 11);
                g.DrawLine(wp, 28, 18, 39, 18);
                g.DrawLine(wp, 39, 18, 39, 29);
            }

            // Right divider
            using (Pen dp = new Pen(Theme.Border))
            {
                g.DrawLine(dp, Width - 1, 0, Width - 1, Height);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                RailItem it = _items[i];
                bool active = !it.IsTool && string.Equals(it.Key, _activeKey, StringComparison.OrdinalIgnoreCase);
                bool hover = (i == _hoverIndex);

                if (active || hover)
                {
                    Color fill = active ? Theme.BgCardActive : Theme.BgCardHover;
                    using (GraphicsPath gp = Theme.RoundedRect(it.Bounds, 12))
                    using (SolidBrush sb = new SolidBrush(fill))
                    {
                        g.FillPath(sb, gp);
                    }
                }
                if (active)
                {
                    using (GraphicsPath bar = Theme.RoundedRect(new Rectangle(2, it.Bounds.Top + 12, 3, it.Bounds.Height - 24), 2))
                    using (SolidBrush bb = new SolidBrush(Theme.AccentBlue))
                    {
                        g.FillPath(bb, bar);
                    }
                }

                DrawRailGlyph(g, it.Key, it.Bounds.Left + it.Bounds.Width / 2, it.Bounds.Top + 17, active);

                using (Font lf = new Font("Microsoft YaHei UI", 7.5f, active ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(active ? Color.White : Theme.TextSecondary))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(it.Label, lf, tb, new Rectangle(it.Bounds.Left, it.Bounds.Bottom - 18, it.Bounds.Width, 15), sf);
                }
            }
        }

        private static void DrawRailGlyph(Graphics g, string key, int cx, int cy, bool active)
        {
            if (string.Equals(key, "favorites", StringComparison.Ordinal))
            {
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI / 2.0 + i * Math.PI / 5.0;
                    double r = (i % 2 == 0) ? 8.5 : 3.8;
                    pts[i] = new PointF((float)(cx + Math.Cos(a) * r), (float)(cy + Math.Sin(a) * r));
                }
                using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 204, 21)))
                {
                    g.FillPolygon(b, pts);
                }
                return;
            }
            if (string.Equals(key, "edge", StringComparison.Ordinal))
            {
                using (LinearGradientBrush eb = new LinearGradientBrush(new Rectangle(cx - 9, cy - 9, 18, 18), Color.FromArgb(14, 165, 233), Color.FromArgb(52, 211, 153), 45f))
                {
                    g.FillEllipse(eb, cx - 8, cy - 8, 16, 16);
                }
                using (SolidBrush hole = new SolidBrush(Theme.BgRail))
                {
                    g.FillEllipse(hole, cx - 3, cy - 3, 6, 6);
                }
                return;
            }
            if (string.Equals(key, "chrome", StringComparison.Ordinal))
            {
                using (Pen p1 = new Pen(Color.FromArgb(239, 68, 68), 3f))
                using (Pen p2 = new Pen(Color.FromArgb(250, 204, 21), 3f))
                using (Pen p3 = new Pen(Color.FromArgb(34, 197, 94), 3f))
                {
                    g.DrawArc(p1, cx - 7, cy - 7, 14, 14, 200, 120);
                    g.DrawArc(p2, cx - 7, cy - 7, 14, 14, 320, 120);
                    g.DrawArc(p3, cx - 7, cy - 7, 14, 14, 80, 120);
                }
                using (SolidBrush center = new SolidBrush(Color.FromArgb(59, 130, 246)))
                {
                    g.FillEllipse(center, cx - 3, cy - 3, 6, 6);
                }
                return;
            }
            if (string.Equals(key, "firefox", StringComparison.Ordinal))
            {
                using (LinearGradientBrush fb = new LinearGradientBrush(new Rectangle(cx - 8, cy - 8, 16, 16), Color.FromArgb(249, 115, 22), Color.FromArgb(168, 85, 247), 45f))
                {
                    g.FillEllipse(fb, cx - 8, cy - 8, 16, 16);
                }
                using (SolidBrush core = new SolidBrush(Color.FromArgb(99, 102, 241)))
                {
                    g.FillEllipse(core, cx - 4, cy - 4, 8, 8);
                }
                return;
            }
            if (string.Equals(key, "fingerprint", StringComparison.Ordinal))
            {
                Color c = active ? Color.FromArgb(192, 132, 252) : Color.FromArgb(168, 85, 247);
                using (Pen p = new Pen(c, 1.6f))
                {
                    g.DrawArc(p, cx - 7, cy - 7, 14, 14, 180, 180);
                    g.DrawArc(p, cx - 4, cy - 4, 8, 10, 180, 220);
                    g.DrawLine(p, cx, cy - 1, cx, cy + 7);
                }
                return;
            }
            if (string.Equals(key, "bookmarks", StringComparison.Ordinal))
            {
                using (Pen p = new Pen(Theme.TextSecondary, 1.6f))
                {
                    Point[] pts = new Point[]
                    {
                        new Point(cx - 5, cy - 7),
                        new Point(cx + 5, cy - 7),
                        new Point(cx + 5, cy + 7),
                        new Point(cx, cy + 3),
                        new Point(cx - 5, cy + 7)
                    };
                    g.DrawPolygon(p, pts);
                }
                return;
            }
            // proxies
            using (Pen p = new Pen(Theme.TextSecondary, 1.5f))
            {
                g.DrawEllipse(p, cx - 7, cy - 7, 14, 14);
                g.DrawEllipse(p, cx - 3, cy - 7, 6, 14);
                g.DrawLine(p, cx - 7, cy, cx + 7, cy);
            }
        }
    }

    internal class SidebarEntry
    {
        public bool IsHeader { get; set; }
        public bool IsPinnedHeader { get; set; }
        public string HeaderTitle { get; set; }
        public WorkspaceItem Item { get; set; }
        public int TopY { get; set; }
        public int Height { get; set; }
    }

    internal class SidebarListPanel : Panel
    {
        private readonly List<SidebarEntry> _entries = new List<SidebarEntry>();
        private int _scrollY = 0;
        private int _totalHeight = 0;
        private int _hoverIndex = -1;
        private int _dragSourceIndex = -1;
        private int _dragInsertIndex = -1;
        private Point _dragStartPoint = Point.Empty;
        private bool _isDragging = false;
        private string _activeItemId = "";
        private string _selectedItemId = "";
        private readonly ToolTip _toolTip = new ToolTip();
        private Func<string, bool> _isRunningChecker;

        public event Action<WorkspaceItem> ItemClicked;
        public event Action<WorkspaceItem, Point> ItemRightClicked;
        public event Action<WorkspaceItem> ItemStarToggled;
        public event Action<WorkspaceItem, int, string> ItemReordered;

        public SidebarListPanel(Func<string, bool> isRunningChecker)
        {
            _isRunningChecker = isRunningChecker;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.BgSidebar;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            UpdateStyles();
        }

        public void SetEntries(List<SidebarEntry> entries, string activeItemId)
        {
            _entries.Clear();
            int y = 6;
            if (entries != null)
            {
                foreach (SidebarEntry e in entries)
                {
                    e.TopY = y;
                    e.Height = e.IsHeader ? 30 : 48;
                    y += e.Height;
                    _entries.Add(e);
                }
            }
            _totalHeight = y + 8;
            _activeItemId = activeItemId != null ? activeItemId : "";
            ClampScroll();
            _hoverIndex = -1;
            Invalidate();
        }

        public void SetActiveItemId(string activeItemId)
        {
            _activeItemId = activeItemId != null ? activeItemId : "";
            Invalidate();
        }

        public WorkspaceItem GetSelectedItem()
        {
            if (string.IsNullOrEmpty(_selectedItemId)) return null;
            foreach (SidebarEntry e in _entries)
            {
                if (!e.IsHeader && e.Item != null && string.Equals(e.Item.Id, _selectedItemId, StringComparison.OrdinalIgnoreCase))
                {
                    return e.Item;
                }
            }
            return null;
        }

        private void ClampScroll()
        {
            int maxScroll = Math.Max(0, _totalHeight - ClientSize.Height);
            if (_scrollY > maxScroll) _scrollY = maxScroll;
            if (_scrollY < 0) _scrollY = 0;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxScroll = Math.Max(0, _totalHeight - ClientSize.Height);
            if (maxScroll <= 0) return;
            int delta = -(e.Delta / 120) * 48;
            int next = Math.Max(0, Math.Min(maxScroll, _scrollY + delta));
            if (next != _scrollY)
            {
                _scrollY = next;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if ((e.Button & MouseButtons.Left) == MouseButtons.Left && _dragSourceIndex >= 0)
            {
                if (!_isDragging && Math.Abs(e.Y - _dragStartPoint.Y) > 6)
                {
                    _isDragging = true;
                    Cursor = Cursors.SizeNS;
                    _toolTip.SetToolTip(this, "");
                }
                if (_isDragging)
                {
                    int insertIdx = ComputeInsertIndex(e.Y);
                    if (insertIdx != _dragInsertIndex)
                    {
                        _dragInsertIndex = insertIdx;
                        Invalidate();
                    }
                    return;
                }
            }

            int idx = HitTestIndex(e.Y);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                if (idx >= 0 && idx < _entries.Count && !_entries[idx].IsHeader && _entries[idx].Item != null)
                {
                    WorkspaceItem it = _entries[idx].Item;
                    _toolTip.SetToolTip(this, it.Name + " [" + it.BrowserKind.ToUpperInvariant() + "]\n" + it.ProfileDirectory + "\n" + it.Url + "\n提示：按住左键上下拖动排序，点击 ★ 收藏置顶");
                }
                else
                {
                    _toolTip.SetToolTip(this, "");
                }
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_isDragging && _hoverIndex != -1)
            {
                _hoverIndex = -1;
                _toolTip.SetToolTip(this, "");
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int idx = HitTestIndex(e.Y);
            if (idx < 0 || idx >= _entries.Count || _entries[idx].IsHeader || _entries[idx].Item == null) return;

            WorkspaceItem item = _entries[idx].Item;
            _selectedItemId = item.Id;

            if (e.Button == MouseButtons.Left)
            {
                if (IsInStarHitZone(e.X))
                {
                    _dragSourceIndex = -1;
                    _isDragging = false;
                    if (ItemStarToggled != null) ItemStarToggled(item);
                    return;
                }
                _dragSourceIndex = idx;
                _dragStartPoint = e.Location;
                _dragInsertIndex = -1;
                _isDragging = false;
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (ItemRightClicked != null) ItemRightClicked(item, e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int srcIdx = _dragSourceIndex;
            bool wasDragging = _isDragging;
            int insertIdx = _dragInsertIndex;

            _dragSourceIndex = -1;
            _dragInsertIndex = -1;
            _isDragging = false;
            Cursor = Cursors.Default;

            if (srcIdx < 0 || srcIdx >= _entries.Count || _entries[srcIdx].Item == null)
            {
                Invalidate();
                return;
            }

            WorkspaceItem dragged = _entries[srcIdx].Item;
            if (wasDragging && insertIdx >= 0)
            {
                string targetSection = dragged.Section;
                int sectionOrdinal = 0;
                for (int i = 0; i < insertIdx && i < _entries.Count; i++)
                {
                    SidebarEntry en = _entries[i];
                    if (en.IsHeader)
                    {
                        targetSection = en.IsPinnedHeader ? "pinned" : "profile";
                        sectionOrdinal = 0;
                    }
                    else if (en.Item != null && en.Item != dragged)
                    {
                        sectionOrdinal++;
                    }
                }
                if (ItemReordered != null) ItemReordered(dragged, sectionOrdinal, targetSection);
            }
            else
            {
                if (ItemClicked != null) ItemClicked(dragged);
            }
            Invalidate();
        }

        private bool IsInStarHitZone(int mouseX)
        {
            bool hasScrollbar = _totalHeight > ClientSize.Height;
            int rightEdge = ClientSize.Width - (hasScrollbar ? 8 : 0) - 10;
            return mouseX >= (rightEdge - 24) && mouseX <= rightEdge;
        }

        private int ComputeInsertIndex(int mouseY)
        {
            int contentY = mouseY + _scrollY;
            for (int i = 0; i < _entries.Count; i++)
            {
                SidebarEntry en = _entries[i];
                if (contentY < (en.TopY + en.Height / 2)) return i;
            }
            return _entries.Count;
        }

        private int HitTestIndex(int mouseY)
        {
            int contentY = mouseY + _scrollY;
            for (int i = 0; i < _entries.Count; i++)
            {
                SidebarEntry entry = _entries[i];
                if (contentY >= entry.TopY && contentY < entry.TopY + entry.Height) return i;
            }
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.BgSidebar);

            int viewW = ClientSize.Width;
            int viewH = ClientSize.Height;
            bool hasScrollbar = _totalHeight > viewH;
            int contentRightPad = hasScrollbar ? 8 : 0;

            if (_entries.Count == 0)
            {
                using (Font ef = new Font("Microsoft YaHei UI", 9f))
                using (SolidBrush eb = new SolidBrush(Theme.TextSecondary))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("该分类下暂无账号\n\n点击顶部「+ 新增」或\n「🧲 吸附指纹」添加", ef, eb, new Rectangle(16, 40, viewW - 32, 160), sf);
                }
                return;
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                SidebarEntry entry = _entries[i];
                int top = entry.TopY - _scrollY;
                int bottom = top + entry.Height;
                if (bottom < 0 || top > viewH) continue;

                Rectangle bounds = new Rectangle(0, top, viewW - contentRightPad, entry.Height);
                if (entry.IsHeader)
                {
                    using (Font hf = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
                    using (SolidBrush hb = new SolidBrush(Theme.TextSecondary))
                    {
                        g.DrawString(entry.HeaderTitle, hf, hb, bounds.Left + 14, bounds.Top + 7);
                    }
                }
                else if (entry.Item != null)
                {
                    DrawItemCard(g, entry.Item, bounds, i == _hoverIndex);
                }
            }

            if (_isDragging && _dragInsertIndex >= 0 && _dragInsertIndex <= _entries.Count)
            {
                int lineY = (_dragInsertIndex < _entries.Count)
                    ? (_entries[_dragInsertIndex].TopY - _scrollY)
                    : (_entries[_entries.Count - 1].TopY + _entries[_entries.Count - 1].Height - _scrollY);
                using (Pen linePen = new Pen(Theme.AccentBlue, 2f))
                {
                    g.DrawLine(linePen, 12, lineY, viewW - contentRightPad - 12, lineY);
                }
            }

            if (hasScrollbar && viewH > 16)
            {
                float ratio = (float)viewH / _totalHeight;
                int thumbH = Math.Max(28, (int)(viewH * ratio));
                int maxScroll = Math.Max(1, _totalHeight - viewH);
                int thumbY = (int)(((float)_scrollY / maxScroll) * (viewH - thumbH));
                Rectangle thumbRect = new Rectangle(viewW - 6, thumbY + 2, 4, thumbH - 4);
                using (GraphicsPath gp = Theme.RoundedRect(thumbRect, 2))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(62, 70, 90)))
                {
                    g.FillPath(sb, gp);
                }
            }
        }

        private void DrawItemCard(Graphics g, WorkspaceItem item, Rectangle bounds, bool isHover)
        {
            bool isActive = string.Equals(item.Id, _activeItemId, StringComparison.OrdinalIgnoreCase);
            bool isRunning = _isRunningChecker != null && _isRunningChecker(item.Id);

            Rectangle cardRect = new Rectangle(bounds.Left + 10, bounds.Top + 3, bounds.Width - 20, bounds.Height - 6);
            if (isActive || isHover)
            {
                Color fill = isActive ? Theme.BgCardActive : Theme.BgCardHover;
                using (GraphicsPath gp = Theme.RoundedRect(cardRect, 10))
                using (SolidBrush cardBrush = new SolidBrush(fill))
                {
                    g.FillPath(cardBrush, gp);
                }
            }

            if (isActive)
            {
                using (GraphicsPath barPath = Theme.RoundedRect(new Rectangle(cardRect.Left + 2, cardRect.Top + 9, 3, cardRect.Height - 18), 2))
                using (SolidBrush bar = new SolidBrush(Theme.AccentBlue))
                {
                    g.FillPath(bar, barPath);
                }
            }

            Color dotColor = isRunning ? Theme.LiveGreen : Color.FromArgb(74, 82, 99);
            int dotX = cardRect.Left + 12;
            int dotY = cardRect.Top + (cardRect.Height - 8) / 2;
            if (isRunning)
            {
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(45, dotColor)))
                {
                    g.FillEllipse(halo, dotX - 2, dotY - 2, 12, 12);
                }
            }
            using (SolidBrush dotBrush = new SolidBrush(dotColor))
            {
                g.FillEllipse(dotBrush, dotX, dotY, 8, 8);
            }

            bool isPinned = string.Equals(item.Section, "pinned", StringComparison.OrdinalIgnoreCase);
            DrawStarGlyph(g, cardRect.Right - 14, cardRect.Top + cardRect.Height / 2, isPinned, isHover);

            string badgeText = string.IsNullOrEmpty(item.Badge) ? "Edge" : item.Badge;
            if (item.Hidden) badgeText = "隐藏";

            Color badgeBg;
            Color badgeFg;
            ResolveBadgeColors(badgeText, out badgeBg, out badgeFg);

            using (Font bf = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Bold))
            {
                SizeF badgeSize = g.MeasureString(badgeText, bf);
                int pillW = Math.Max(46, (int)badgeSize.Width + 12);
                Rectangle pillRect = new Rectangle(cardRect.Right - pillW - 28, cardRect.Top + (cardRect.Height - 20) / 2, pillW, 20);
                using (GraphicsPath pgp = Theme.RoundedRect(pillRect, 10))
                using (SolidBrush pb = new SolidBrush(badgeBg))
                {
                    g.FillPath(pb, pgp);
                }
                using (SolidBrush tb = new SolidBrush(badgeFg))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(badgeText, bf, tb, pillRect, sf);
                }

                Rectangle textRect = new Rectangle(cardRect.Left + 28, cardRect.Top, cardRect.Width - pillW - 64, cardRect.Height);
                Color nameColor = item.Hidden ? Theme.TextSecondary : (isActive ? Color.White : Theme.TextPrimary);
                using (SolidBrush nb = new SolidBrush(nameColor))
                {
                    StringFormat nsf = new StringFormat();
                    nsf.LineAlignment = StringAlignment.Center;
                    nsf.Trimming = StringTrimming.EllipsisCharacter;
                    nsf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(item.Name, Font, nb, textRect, nsf);
                }
            }
        }

        private static void DrawStarGlyph(Graphics g, int cx, int cy, bool filled, bool isHover)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2.0 + i * Math.PI / 5.0;
                double r = (i % 2 == 0) ? 6.2 : 2.7;
                pts[i] = new PointF((float)(cx + Math.Cos(a) * r), (float)(cy + Math.Sin(a) * r));
            }
            if (filled)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 204, 21)))
                {
                    g.FillPolygon(b, pts);
                }
            }
            else
            {
                Color stroke = isHover ? Color.FromArgb(180, 190, 210) : Color.FromArgb(88, 98, 120);
                using (Pen p = new Pen(stroke, 1.2f))
                {
                    g.DrawPolygon(p, pts);
                }
            }
        }

        private static void ResolveBadgeColors(string badge, out Color bg, out Color fg)
        {
            if (string.Equals(badge, "Gemini", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(52, 43, 89); fg = Color.FromArgb(196, 181, 253); return;
            }
            if (string.Equals(badge, "ChatGPT", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(24, 66, 54); fg = Color.FromArgb(110, 231, 183); return;
            }
            if (string.Equals(badge, "Muse", StringComparison.OrdinalIgnoreCase) || string.Equals(badge, "指纹", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(68, 44, 88); fg = Color.FromArgb(216, 180, 254); return;
            }
            if (string.Equals(badge, "Chrome", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(68, 36, 42); fg = Color.FromArgb(252, 165, 165); return;
            }
            if (string.Equals(badge, "Firefox", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(78, 44, 24); fg = Color.FromArgb(253, 186, 116); return;
            }
            if (string.Equals(badge, "Flow", StringComparison.OrdinalIgnoreCase))
            {
                bg = Color.FromArgb(23, 60, 82); fg = Color.FromArgb(125, 211, 252); return;
            }
            bg = Color.FromArgb(36, 45, 64); fg = Color.FromArgb(156, 174, 206);
        }
    }

    public class MainForm : Form
    {
        private AppConfig _config;
        private readonly WindowHost _host = new WindowHost();
        private string _searchQuery = "";
        private bool _showHidden = false;

        private BrowserRailPanel _railPanel;
        private Panel _sidebarPanel;
        private Panel _rightContainer;
        private Panel _topBar;
        private Panel _viewportPanel;

        private Label _categoryTitleLabel;
        private DarkInputBox _searchBox;
        private SidebarListPanel _sidebarList;
        private Label _statusCountLabel;
        private ModernButton _toggleHiddenBtn;

        private Label _activeTitleLabel;
        private Label _activeModeLabel;
        private ModernButton _editActiveBtn;
        private ModernButton _attachFpBtn;
        private ModernButton _memoryLimitBtn;
        private ModernButton _releaseBtn;
        private Label _emptyHintLabel;
        private Timer _healthTimer;
        private Timer _restoreSyncTimer;
        private FormWindowState _lastWindowState = FormWindowState.Normal;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        private const int EM_SETCUEBANNER = 0x1501;

        public MainForm()
        {
            _config = ConfigStore.Load(ConfigStore.DefaultConfigPath);
            ConfigStore.SeedDefaultProxyNodesIfEmpty(_config);
            EdgeScanner.SyncDiscoveredProfiles(_config);
            foreach (WorkspaceItem it in _config.Items)
            {
                if (it.Name != null && it.Name.StartsWith("Gemini · ", StringComparison.Ordinal))
                {
                    it.Name = it.Name.Substring("Gemini · ".Length).Trim();
                }
                if (string.Equals(it.Section, "profile", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(it.Url, "https://gemini.google.com/app", StringComparison.OrdinalIgnoreCase))
                {
                    it.Url = "edge://newtab";
                }
            }
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);

            InitializeUi();
            RebuildSidebarList();
            UpdateToolbarState();

            _healthTimer = new Timer();
            _healthTimer.Interval = 250;
            _healthTimer.Tick += OnHealthTick;
            _healthTimer.Start();

            _restoreSyncTimer = new Timer();
            _restoreSyncTimer.Interval = 120;
            _restoreSyncTimer.Tick += delegate(object s, EventArgs e)
            {
                _restoreSyncTimer.Stop();
                SyncActiveWindowBounds();
            };
        }

        private void InitializeUi()
        {
            Text = "BrowserHub · 多浏览器工作台";
            BackColor = Theme.BgRoot;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            MinimumSize = new Size(1020, 640);
            DoubleBuffered = true;

            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch { }

            if (_config.WindowX >= 0 && _config.WindowY >= 0 && IsPointOnAnyScreen(_config.WindowX, _config.WindowY))
            {
                StartPosition = FormStartPosition.Manual;
                Location = new Point(_config.WindowX, _config.WindowY);
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
            }
            Size = new Size(_config.WindowW, _config.WindowH);
            if (_config.WindowMaximized) WindowState = FormWindowState.Maximized;

            _rightContainer = new Panel();
            _rightContainer.Dock = DockStyle.Fill;
            _rightContainer.BackColor = Theme.BgRoot;

            _topBar = new Panel();
            _topBar.Dock = DockStyle.Top;
            _topBar.Height = 48;
            _topBar.BackColor = Theme.BgTopBar;
            _topBar.Padding = new Padding(14, 9, 14, 9);
            _topBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(p, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
                }
            };
            BuildTopBarControls();

            _viewportPanel = new Panel();
            _viewportPanel.Dock = DockStyle.Fill;
            _viewportPanel.BackColor = Theme.BgRoot;

            _emptyHintLabel = new Label();
            _emptyHintLabel.Dock = DockStyle.Fill;
            _emptyHintLabel.TextAlign = ContentAlignment.MiddleCenter;
            _emptyHintLabel.ForeColor = Theme.TextSecondary;
            _emptyHintLabel.Font = new Font("Microsoft YaHei UI", 10.5f);
            _emptyHintLabel.Text =
                "从最左侧选择浏览器分类（收藏 / Edge / Chrome / Firefox / 指纹）\n\n" +
                "• 点击账号原地无感嵌入右侧，后台保活毫秒切换\n" +
                "• 点击左侧「📚 书签」可一键导出或跨浏览器迁移收藏夹\n" +
                "• 右键任意账号卡片可打开精美浮动菜单进行收藏、编辑或释放";
            _viewportPanel.Controls.Add(_emptyHintLabel);

            _rightContainer.Controls.Add(_viewportPanel);
            _rightContainer.Controls.Add(_topBar);

            _sidebarPanel = new Panel();
            _sidebarPanel.Dock = DockStyle.Left;
            _sidebarPanel.Width = _config.SidebarWidth;
            _sidebarPanel.BackColor = Theme.BgSidebar;
            _sidebarPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(p, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
                }
            };
            BuildSidebarControls();

            Splitter splitter = new Splitter();
            splitter.Dock = DockStyle.Left;
            splitter.Width = 4;
            splitter.BackColor = Theme.BgRoot;
            splitter.MinSize = 230;
            splitter.MinExtra = 540;
            splitter.SplitterMoved += delegate(object s, SplitterEventArgs e)
            {
                _config.SidebarWidth = _sidebarPanel.Width;
                SyncActiveWindowBounds();
            };

            _railPanel = new BrowserRailPanel();
            _railPanel.Dock = DockStyle.Left;
            _railPanel.ActiveKey = _config.ActiveCategory;
            _railPanel.CategorySelected += delegate(string key)
            {
                _config.ActiveCategory = key;
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                RebuildSidebarList();
            };
            _railPanel.ToolClicked += delegate(string toolKey)
            {
                if (string.Equals(toolKey, "bookmarks", StringComparison.Ordinal))
                {
                    OpenBookmarksDialog(GetActiveItem());
                }
                else if (string.Equals(toolKey, "proxies", StringComparison.Ordinal))
                {
                    OnOpenProxyManagerClicked(this, EventArgs.Empty);
                }
            };

            Controls.Add(_rightContainer);
            Controls.Add(splitter);
            Controls.Add(_sidebarPanel);
            Controls.Add(_railPanel);

            Move += delegate(object s, EventArgs e) { SyncActiveWindowBounds(); };
            Resize += delegate(object s, EventArgs e) { SyncActiveWindowBounds(); };
            SizeChanged += delegate(object s, EventArgs e) { SyncActiveWindowBounds(); };
            Activated += delegate(object s, EventArgs e) { SyncActiveWindowBounds(); };
            FormClosing += OnFormClosingHandler;
        }

        private void BuildSidebarControls()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 94;
            header.BackColor = Theme.BgSidebar;

            Panel headerTopRow = new Panel();
            headerTopRow.Dock = DockStyle.Top;
            headerTopRow.Height = 46;
            headerTopRow.Padding = new Padding(12, 9, 10, 6);
            headerTopRow.BackColor = Theme.BgSidebar;

            _categoryTitleLabel = new Label();
            _categoryTitleLabel.Text = "常用收藏";
            _categoryTitleLabel.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _categoryTitleLabel.ForeColor = Theme.TextPrimary;
            _categoryTitleLabel.Location = new Point(12, 13);
            _categoryTitleLabel.AutoSize = true;
            headerTopRow.Controls.Add(_categoryTitleLabel);

            FlowLayoutPanel actionRow = new FlowLayoutPanel();
            actionRow.Dock = DockStyle.Right;
            actionRow.AutoSize = true;
            actionRow.WrapContents = false;
            actionRow.FlowDirection = FlowDirection.RightToLeft;
            actionRow.BackColor = Theme.BgSidebar;

            ModernButton scanBtn = MakeCapsuleButton("↻", Theme.BgInput, Theme.TextPrimary, 28, false);
            scanBtn.Margin = new Padding(4, 0, 0, 0);
            scanBtn.Click += OnScanClicked;
            ToolTip tt = new ToolTip();
            tt.SetToolTip(scanBtn, "重新扫描 Edge / Chrome / Firefox 账号");
            actionRow.Controls.Add(scanBtn);

            ModernButton addBtn = MakeCapsuleButton("+ 新增", Theme.AccentBlue, Color.White, 28, true);
            addBtn.HoverColor = Theme.AccentBlueHover;
            addBtn.BorderColor = Color.Transparent;
            addBtn.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
            addBtn.Margin = new Padding(0, 0, 4, 0);
            addBtn.Click += OnAddClicked;
            actionRow.Controls.Add(addBtn);

            headerTopRow.Controls.Add(actionRow);

            Panel searchWrap = new Panel();
            searchWrap.Dock = DockStyle.Fill;
            searchWrap.Padding = new Padding(12, 4, 12, 10);
            searchWrap.BackColor = Theme.BgSidebar;

            _searchBox = new DarkInputBox();
            _searchBox.Dock = DockStyle.Fill;
            _searchBox.InnerTextBox.HandleCreated += delegate(object s, EventArgs e)
            {
                SendMessage(_searchBox.InnerTextBox.Handle, EM_SETCUEBANNER, new IntPtr(1), "搜索当前分类账号...");
            };
            _searchBox.TextChanged += delegate(object s, EventArgs e)
            {
                _searchQuery = _searchBox.Text.Trim();
                RebuildSidebarList();
            };
            searchWrap.Controls.Add(_searchBox);

            header.Controls.Add(searchWrap);
            header.Controls.Add(headerTopRow);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 46;
            footer.BackColor = Theme.BgTopBar;
            footer.Padding = new Padding(10, 8, 10, 8);
            footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(p, 0, 0, footer.Width, 0);
                }
            };

            _statusCountLabel = new Label();
            _statusCountLabel.Text = "已运行 0 个";
            _statusCountLabel.ForeColor = Theme.TextSecondary;
            _statusCountLabel.Font = new Font("Microsoft YaHei UI", 8.5f);
            _statusCountLabel.Dock = DockStyle.Left;
            _statusCountLabel.AutoSize = true;
            _statusCountLabel.Padding = new Padding(2, 6, 0, 0);
            footer.Controls.Add(_statusCountLabel);

            FlowLayoutPanel footerRight = new FlowLayoutPanel();
            footerRight.Dock = DockStyle.Right;
            footerRight.AutoSize = true;
            footerRight.WrapContents = false;
            footerRight.FlowDirection = FlowDirection.RightToLeft;
            footerRight.BackColor = Theme.BgTopBar;

            ModernButton releaseAllBtn = MakeCapsuleButton("全部释放", Theme.BgInput, Theme.TextSecondary, 28, false);
            releaseAllBtn.Font = new Font("Microsoft YaHei UI", 8f);
            releaseAllBtn.Margin = new Padding(4, 1, 0, 0);
            releaseAllBtn.Click += delegate(object s, EventArgs e)
            {
                _host.CloseAllDockedOnExit();
                UpdateToolbarState();
                _sidebarList.SetActiveItemId(_host.ActiveItemId);
            };
            footerRight.Controls.Add(releaseAllBtn);

            _toggleHiddenBtn = MakeCapsuleButton("显示隐藏", Theme.BgInput, Theme.TextSecondary, 28, false);
            _toggleHiddenBtn.Font = new Font("Microsoft YaHei UI", 8f);
            _toggleHiddenBtn.Margin = new Padding(0, 1, 4, 0);
            _toggleHiddenBtn.Click += delegate(object s, EventArgs e)
            {
                _showHidden = !_showHidden;
                _toggleHiddenBtn.ForeColor = _showHidden ? Theme.AccentBlue : Theme.TextSecondary;
                RebuildSidebarList();
            };
            footerRight.Controls.Add(_toggleHiddenBtn);

            footer.Controls.Add(footerRight);

            _sidebarList = new SidebarListPanel(delegate(string id) { return _host.IsRunning(id); });
            _sidebarList.Dock = DockStyle.Fill;
            _sidebarList.ItemClicked += delegate(WorkspaceItem item) { ActivateWorkspaceItem(item); };
            _sidebarList.ItemRightClicked += ShowItemFloatingMenu;
            _sidebarList.ItemStarToggled += delegate(WorkspaceItem item)
            {
                item.Section = string.Equals(item.Section, "pinned", StringComparison.OrdinalIgnoreCase) ? "profile" : "pinned";
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                RebuildSidebarList();
            };
            _sidebarList.ItemReordered += OnSidebarItemReordered;

            _sidebarPanel.Controls.Add(_sidebarList);
            _sidebarPanel.Controls.Add(footer);
            _sidebarPanel.Controls.Add(header);
        }

        private void BuildTopBarControls()
        {
            FlowLayoutPanel leftFlow = new FlowLayoutPanel();
            leftFlow.Dock = DockStyle.Fill;
            leftFlow.WrapContents = false;
            leftFlow.BackColor = Theme.BgTopBar;

            _activeTitleLabel = new Label();
            _activeTitleLabel.Text = "未选择账号";
            _activeTitleLabel.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _activeTitleLabel.ForeColor = Theme.TextPrimary;
            _activeTitleLabel.AutoSize = true;
            _activeTitleLabel.Margin = new Padding(0, 6, 6, 0);
            leftFlow.Controls.Add(_activeTitleLabel);

            _activeModeLabel = new Label();
            _activeModeLabel.Text = "";
            _activeModeLabel.Font = new Font("Microsoft YaHei UI", 8f);
            _activeModeLabel.ForeColor = Theme.TextSecondary;
            _activeModeLabel.AutoSize = true;
            _activeModeLabel.Margin = new Padding(0, 8, 6, 0);
            leftFlow.Controls.Add(_activeModeLabel);

            _editActiveBtn = MakeCapsuleButton("✎ 编辑", Theme.BgInput, Theme.TextSecondary, 28, false);
            _editActiveBtn.Font = new Font("Microsoft YaHei UI", 8f);
            _editActiveBtn.Margin = new Padding(0, 1, 10, 0);
            _editActiveBtn.Enabled = false;
            _editActiveBtn.Click += delegate(object s, EventArgs e)
            {
                WorkspaceItem active = GetActiveItem();
                if (active != null) EditItem(active);
            };
            leftFlow.Controls.Add(_editActiveBtn);

            string[][] quickSites = new string[][]
            {
                new string[] { "Gemini", "https://gemini.google.com/app" },
                new string[] { "Flow", "https://labs.google/fx/tools/flow" },
                new string[] { "Colab", "https://colab.research.google.com" },
                new string[] { "ChatGPT", "https://chatgpt.com" },
                new string[] { "Muse", "https://muse.ai" }
            };

            for (int i = 0; i < quickSites.Length; i++)
            {
                string label = quickSites[i][0];
                string url = quickSites[i][1];
                ModernButton qBtn = MakeCapsuleButton(label, Theme.BgSurface, Color.FromArgb(220, 226, 240), 28, false);
                qBtn.BorderColor = Color.Transparent;
                qBtn.Font = new Font("Microsoft YaHei UI", 8f);
                qBtn.Margin = new Padding(0, 1, 4, 0);
                qBtn.Tag = url;
                qBtn.Click += OnQuickSiteClicked;
                leftFlow.Controls.Add(qBtn);
            }

            ModernButton customUrlBtn = MakeCapsuleButton("+ 网址", Theme.BgSurface, Color.FromArgb(220, 226, 240), 28, false);
            customUrlBtn.BorderColor = Color.Transparent;
            customUrlBtn.Font = new Font("Microsoft YaHei UI", 8f);
            customUrlBtn.Margin = new Padding(0, 1, 4, 0);
            customUrlBtn.Click += OnCustomUrlClicked;
            leftFlow.Controls.Add(customUrlBtn);

            FlowLayoutPanel rightFlow = new FlowLayoutPanel();
            rightFlow.Dock = DockStyle.Right;
            rightFlow.AutoSize = true;
            rightFlow.WrapContents = false;
            rightFlow.FlowDirection = FlowDirection.RightToLeft;
            rightFlow.BackColor = Theme.BgTopBar;

            _releaseBtn = MakeCapsuleButton("⏹ 释放", Theme.BgInput, Theme.TextSecondary, 28, false);
            _releaseBtn.Font = new Font("Microsoft YaHei UI", 8f);
            _releaseBtn.Margin = new Padding(4, 1, 0, 0);
            _releaseBtn.Click += delegate(object s, EventArgs e)
            {
                WorkspaceItem active = GetActiveItem();
                if (active != null)
                {
                    _host.CloseHosted(active.Id);
                    UpdateToolbarState();
                    _sidebarList.SetActiveItemId(_host.ActiveItemId);
                }
            };
            rightFlow.Controls.Add(_releaseBtn);

            _memoryLimitBtn = MakeCapsuleButton("保活: 4个", Theme.BgInput, Theme.AccentBlue, 28, false);
            _memoryLimitBtn.Font = new Font("Microsoft YaHei UI", 8f);
            _memoryLimitBtn.Margin = new Padding(0, 1, 4, 0);
            _memoryLimitBtn.Click += OnCycleMemoryLimitClicked;
            rightFlow.Controls.Add(_memoryLimitBtn);

            _attachFpBtn = MakeCapsuleButton("+ 吸附指纹", Theme.BgInput, Color.FromArgb(216, 180, 254), 28, false);
            _attachFpBtn.Font = new Font("Microsoft YaHei UI", 8f);
            _attachFpBtn.Margin = new Padding(0, 1, 4, 0);
            _attachFpBtn.Click += OnAttachFingerprintWindowsClicked;
            rightFlow.Controls.Add(_attachFpBtn);

            _topBar.Controls.Add(leftFlow);
            _topBar.Controls.Add(rightFlow);
        }

        private void ShowItemFloatingMenu(WorkspaceItem item, Point pt)
        {
            if (item == null) return;
            bool isPinned = string.Equals(item.Section, "pinned", StringComparison.OrdinalIgnoreCase);

            List<FloatingActionItem> menuItems = new List<FloatingActionItem>();
            menuItems.Add(FloatingActionItem.Action(isPinned ? "☆" : "★", isPinned ? "取消收藏置顶" : "收藏到常用区", delegate()
            {
                item.Section = isPinned ? "profile" : "pinned";
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                RebuildSidebarList();
            }));
            menuItems.Add(FloatingActionItem.Action("✎", "编辑名称 / 网址 / 节点", delegate()
            {
                EditItem(item);
            }));
            menuItems.Add(FloatingActionItem.Action("📚", "导出 / 迁移此账号书签", delegate()
            {
                OpenBookmarksDialog(item);
            }));
            menuItems.Add(FloatingActionItem.Separator());
            menuItems.Add(FloatingActionItem.Action("⏹", "关闭并释放内存", delegate()
            {
                _host.CloseHosted(item.Id);
                UpdateToolbarState();
                _sidebarList.SetActiveItemId(_host.ActiveItemId);
            }));
            menuItems.Add(FloatingActionItem.Action("👁", item.Hidden ? "取消隐藏该账号" : "隐藏该账号", delegate()
            {
                item.Hidden = !item.Hidden;
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                RebuildSidebarList();
            }));
            menuItems.Add(FloatingActionItem.Separator());
            menuItems.Add(FloatingActionItem.Action("✕", "删除该入口", delegate()
            {
                _host.CloseHosted(item.Id);
                _config.Items.Remove(item);
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                RebuildSidebarList();
                UpdateToolbarState();
            }, Theme.DangerRed));

            FloatingActionMenu.ShowMenu(_sidebarList, pt, menuItems);
        }

        private void OnAttachFingerprintWindowsClicked(object sender, EventArgs e)
        {
            List<ExternalFingerprintWindow> found = _host.ScanRunningFingerprintWindows();
            if (found.Count == 0)
            {
                ShowModalMessage("未检测到正在运行的指纹浏览器环境窗口。\n请先在 Virtual Browser 里点“启动”打开小号，再点击「+ 吸附指纹」。", "吸附指纹窗口", false);
                return;
            }

            int attachedCount = 0;
            WorkspaceItem lastAttached = null;
            Rectangle rect = GetViewportScreenRect();

            foreach (ExternalFingerprintWindow ext in found)
            {
                WorkspaceItem item = new WorkspaceItem();
                item.Id = "fp_" + ext.Hwnd.ToInt64().ToString("X");
                item.Name = ext.Title;
                item.BrowserKind = "fingerprint";
                item.Section = "profile";
                item.Mode = "browser";
                item.ProfileType = "external_hwnd";
                item.ProfileDirectory = ext.ProcessName;
                item.Url = "fingerprint://external";
                item.Badge = "指纹";
                item.Order = (_config.Items.Count + 1) * 10;

                _config.Items.Add(item);
                if (_host.AttachExternalWindow(item, ext.Hwnd, Handle, rect))
                {
                    attachedCount++;
                    lastAttached = item;
                }
            }

            _config.ActiveCategory = "fingerprint";
            _railPanel.ActiveKey = "fingerprint";
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RebuildSidebarList();
            if (lastAttached != null)
            {
                _emptyHintLabel.Visible = false;
                UpdateToolbarState();
                _sidebarList.SetActiveItemId(lastAttached.Id);
            }
            ShowModalMessage("已成功将 " + attachedCount + " 个指纹浏览器窗口吸附进「🧬 指纹」分组！", "吸附成功", false);
        }

        private void RebuildSidebarList()
        {
            string cat = string.IsNullOrEmpty(_config.ActiveCategory) ? "favorites" : _config.ActiveCategory;
            _categoryTitleLabel.Text = CategoryDisplayTitle(cat);

            List<SidebarEntry> entries = new List<SidebarEntry>();
            List<WorkspaceItem> matched = new List<WorkspaceItem>();

            foreach (WorkspaceItem item in _config.Items)
            {
                if (item.Hidden && !_showHidden) continue;

                if (string.Equals(cat, "favorites", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.Equals(item.Section, "pinned", StringComparison.OrdinalIgnoreCase)) continue;
                }
                else
                {
                    if (!string.Equals(item.BrowserKind, cat, StringComparison.OrdinalIgnoreCase)) continue;
                }

                if (!string.IsNullOrEmpty(_searchQuery))
                {
                    bool match = item.Name.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 item.Badge.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 item.ProfileDirectory.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!match) continue;
                }
                matched.Add(item);
            }

            if (string.Equals(cat, "favorites", StringComparison.OrdinalIgnoreCase))
            {
                foreach (WorkspaceItem p in matched)
                {
                    entries.Add(new SidebarEntry { IsHeader = false, Item = p });
                }
            }
            else
            {
                List<WorkspaceItem> pinned = new List<WorkspaceItem>();
                List<WorkspaceItem> regular = new List<WorkspaceItem>();
                foreach (WorkspaceItem it in matched)
                {
                    if (string.Equals(it.Section, "pinned", StringComparison.OrdinalIgnoreCase)) pinned.Add(it);
                    else regular.Add(it);
                }

                if (pinned.Count > 0)
                {
                    entries.Add(new SidebarEntry { IsHeader = true, IsPinnedHeader = true, HeaderTitle = "已收藏置顶" });
                    foreach (WorkspaceItem p in pinned) entries.Add(new SidebarEntry { IsHeader = false, Item = p });
                }
                if (regular.Count > 0)
                {
                    entries.Add(new SidebarEntry { IsHeader = true, IsPinnedHeader = false, HeaderTitle = "全部账号 (" + regular.Count + ")" });
                    foreach (WorkspaceItem r in regular) entries.Add(new SidebarEntry { IsHeader = false, Item = r });
                }
            }

            _sidebarList.SetEntries(entries, _host.ActiveItemId);
        }

        private static string CategoryDisplayTitle(string cat)
        {
            if (string.Equals(cat, "edge", StringComparison.OrdinalIgnoreCase)) return "Microsoft Edge";
            if (string.Equals(cat, "chrome", StringComparison.OrdinalIgnoreCase)) return "Google Chrome";
            if (string.Equals(cat, "firefox", StringComparison.OrdinalIgnoreCase)) return "Mozilla Firefox";
            if (string.Equals(cat, "fingerprint", StringComparison.OrdinalIgnoreCase)) return "指纹浏览器";
            return "常用收藏";
        }

        private void OnSidebarItemReordered(WorkspaceItem dragged, int sectionOrdinal, string targetSection)
        {
            if (dragged == null) return;
            _config.Items.Remove(dragged);
            dragged.Section = string.Equals(targetSection, "pinned", StringComparison.OrdinalIgnoreCase) ? "pinned" : "profile";

            List<WorkspaceItem> sameBucket = new List<WorkspaceItem>();
            List<WorkspaceItem> others = new List<WorkspaceItem>();
            string activeCat = _config.ActiveCategory;

            foreach (WorkspaceItem it in _config.Items)
            {
                bool inBucket = string.Equals(activeCat, "favorites", StringComparison.OrdinalIgnoreCase)
                    ? string.Equals(it.Section, "pinned", StringComparison.OrdinalIgnoreCase)
                    : (string.Equals(it.BrowserKind, dragged.BrowserKind, StringComparison.OrdinalIgnoreCase) &&
                       string.Equals(it.Section, dragged.Section, StringComparison.OrdinalIgnoreCase));

                if (inBucket) sameBucket.Add(it);
                else others.Add(it);
            }

            if (sectionOrdinal < 0) sectionOrdinal = 0;
            if (sectionOrdinal > sameBucket.Count) sectionOrdinal = sameBucket.Count;
            sameBucket.Insert(sectionOrdinal, dragged);

            _config.Items.Clear();
            _config.Items.AddRange(sameBucket);
            _config.Items.AddRange(others);

            for (int i = 0; i < _config.Items.Count; i++)
            {
                _config.Items[i].Order = (i + 1) * 10;
            }
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RebuildSidebarList();
        }

        private void ActivateWorkspaceItem(WorkspaceItem item)
        {
            if (item == null || _host.IsLaunching || IsDisposed) return;

            _emptyHintLabel.Text = "正在启动并嵌入 " + item.Name + " ...";
            _emptyHintLabel.Visible = true;
            Application.DoEvents();

            Rectangle rect = GetViewportScreenRect();
            string err;
            bool ok = _host.EnsureLaunchedAndDock(item, Handle, rect, _config.MaxActiveWindows, out err);
            if (IsDisposed) return;
            if (!ok)
            {
                _emptyHintLabel.Text = "启动未成功：" + err;
                ShowModalMessage(err, "启动提示", false);
                return;
            }

            _config.LastActiveId = item.Id;
            _emptyHintLabel.Visible = false;
            UpdateToolbarState();
            _sidebarList.SetActiveItemId(_host.ActiveItemId);
        }

        private DialogResult ShowModalWithOverlayGuard(Form dialog)
        {
            _host.SetActiveVisible(false, GetViewportScreenRect());
            try
            {
                return dialog.ShowDialog(this);
            }
            finally
            {
                _host.SetActiveVisible(true, GetViewportScreenRect());
            }
        }

        private DialogResult ShowModalMessage(string message, string title, bool yesNo)
        {
            _host.SetActiveVisible(false, GetViewportScreenRect());
            try
            {
                return DarkMessageDialog.Show(this, message, title, yesNo);
            }
            finally
            {
                _host.SetActiveVisible(true, GetViewportScreenRect());
            }
        }

        private void OnOpenProxyManagerClicked(object sender, EventArgs e)
        {
            using (ProxyManagerDialog dlg = new ProxyManagerDialog(_config))
            {
                ShowModalWithOverlayGuard(dlg);
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            }
        }

        private void OpenBookmarksDialog(WorkspaceItem preselect)
        {
            using (BookmarkDialog dlg = new BookmarkDialog(_config, _host, preselect))
            {
                ShowModalWithOverlayGuard(dlg);
            }
        }

        private void OnAddClicked(object sender, EventArgs e)
        {
            using (AddEditDialog dlg = new AddEditDialog(
                null,
                EdgeScanner.ScanEdgeProfiles(),
                EdgeScanner.ScanChromeProfiles(),
                EdgeScanner.ScanFirefoxProfiles(),
                _config))
            {
                if (ShowModalWithOverlayGuard(dlg) == DialogResult.OK)
                {
                    WorkspaceItem item = dlg.ResultItem;
                    _config.Items.Insert(0, item);
                    ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                    RebuildSidebarList();
                    ActivateWorkspaceItem(item);
                }
            }
        }

        private void OnScanClicked(object sender, EventArgs e)
        {
            int added = EdgeScanner.SyncDiscoveredProfiles(_config);
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            RebuildSidebarList();
            ShowModalMessage("扫描完成，本次新增 " + added + " 个 Edge / Chrome / Firefox 账号。", "扫描账号", false);
        }

        private void OnQuickSiteClicked(object sender, EventArgs e)
        {
            Control b = sender as Control;
            if (b == null) return;
            OpenUrlWithActiveAccount(b.Tag as string);
        }

        private void OnCustomUrlClicked(object sender, EventArgs e)
        {
            if (GetActiveItem() == null)
            {
                ShowModalMessage("请先在左侧点击打开一个账号。", "提示", false);
                return;
            }
            string input = ShowUrlPrompt();
            if (string.IsNullOrEmpty(input)) return;
            if (!input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !input.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                input = "https://" + input;
            }
            OpenUrlWithActiveAccount(input);
        }

        private void OpenUrlWithActiveAccount(string url)
        {
            WorkspaceItem active = GetActiveItem();
            if (active == null)
            {
                ShowModalMessage("请先在左侧点击打开一个账号。", "提示", false);
                return;
            }

            WorkspaceItem targetItem = active;
            if (string.Equals(active.Mode, "app", StringComparison.OrdinalIgnoreCase))
            {
                WorkspaceItem browserSibling = FindBrowserItemForProfile(active.ProfileType, active.ProfileDirectory);
                if (browserSibling != null)
                {
                    targetItem = browserSibling;
                    if (!_host.IsRunning(targetItem.Id) || !string.Equals(_host.ActiveItemId, targetItem.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        ActivateWorkspaceItem(targetItem);
                        RebuildSidebarList();
                    }
                }
            }

            string err;
            if (!_host.OpenUrlInActiveProfile(targetItem, url, out err))
            {
                ShowModalMessage(err, "打开失败", false);
            }
        }

        private WorkspaceItem FindBrowserItemForProfile(string profileType, string profileDir)
        {
            foreach (WorkspaceItem it in _config.Items)
            {
                if (string.Equals(it.Mode, "browser", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(it.ProfileType, profileType, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(it.ProfileDirectory, profileDir, StringComparison.OrdinalIgnoreCase))
                {
                    return it;
                }
            }
            return null;
        }

        private void EditItem(WorkspaceItem item)
        {
            if (item == null) return;
            string oldMode = item.Mode;
            string oldType = item.ProfileType;
            string oldDir = item.ProfileDirectory;
            string oldProxy = item.ProxyServer != null ? item.ProxyServer : "";
            bool wasRunning = _host.IsRunning(item.Id);

            using (AddEditDialog dlg = new AddEditDialog(
                item,
                EdgeScanner.ScanEdgeProfiles(),
                EdgeScanner.ScanChromeProfiles(),
                EdgeScanner.ScanFirefoxProfiles(),
                _config))
            {
                if (ShowModalWithOverlayGuard(dlg) == DialogResult.OK)
                {
                    CopyItemFields(dlg.ResultItem, item);
                    ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
                    RebuildSidebarList();
                    UpdateToolbarState();

                    string newProxy = item.ProxyServer != null ? item.ProxyServer : "";
                    bool needsRestart = wasRunning && (
                        !string.Equals(oldMode, item.Mode, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(oldType, item.ProfileType, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(oldDir, item.ProfileDirectory, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(oldProxy, newProxy, StringComparison.OrdinalIgnoreCase));
                    if (needsRestart)
                    {
                        _host.CloseHosted(item.Id);
                        ActivateWorkspaceItem(item);
                    }
                }
            }
        }

        private string ShowUrlPrompt()
        {
            using (Form prompt = new Form())
            {
                prompt.Text = "在当前账号打开网址";
                prompt.ClientSize = new Size(440, 124);
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;
                prompt.BackColor = Theme.BgDialog;
                prompt.ForeColor = Theme.TextPrimary;
                prompt.Font = new Font("Microsoft YaHei UI", 9.5f);

                DarkInputBox tb = new DarkInputBox();
                tb.Location = new Point(18, 20);
                tb.Size = new Size(404, 34);
                tb.Text = "https://";
                prompt.Controls.Add(tb);

                ModernButton ok = MakeCapsuleButton("打开", Theme.AccentBlue, Color.White, 32, true);
                ok.HoverColor = Theme.AccentBlueHover;
                ok.BorderColor = Color.Transparent;
                ok.Size = new Size(88, 32);
                ok.Location = new Point(334, 72);
                ok.DialogResult = DialogResult.OK;
                prompt.Controls.Add(ok);
                prompt.AcceptButton = ok;

                if (ShowModalWithOverlayGuard(prompt) == DialogResult.OK)
                {
                    return tb.Text.Trim();
                }
                return null;
            }
        }

        private void OnCycleMemoryLimitClicked(object sender, EventArgs e)
        {
            int[] presets = new int[] { 3, 4, 6, 8, 0 };
            int next = 4;
            for (int i = 0; i < presets.Length; i++)
            {
                if (presets[i] == _config.MaxActiveWindows)
                {
                    next = presets[(i + 1) % presets.Length];
                    break;
                }
            }
            _config.MaxActiveWindows = next;
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            UpdateToolbarState();
        }

        private void UpdateToolbarState()
        {
            _statusCountLabel.Text = "已运行 " + _host.RunningCount + " 个";
            _memoryLimitBtn.Text = _config.MaxActiveWindows > 0
                ? ("保活: " + _config.MaxActiveWindows + "个")
                : "保活: 不限";

            WorkspaceItem active = GetActiveItem();
            if (active == null)
            {
                _activeTitleLabel.Text = "未选择账号";
                _activeModeLabel.Text = "";
                _editActiveBtn.Enabled = false;
                _releaseBtn.Enabled = false;
                return;
            }

            _activeTitleLabel.Text = active.Name;
            _activeModeLabel.Text = "[" + active.BrowserKind.ToUpperInvariant() + "]";
            _editActiveBtn.Enabled = true;
            _releaseBtn.Enabled = _host.IsRunning(active.Id);
        }

        private void OnHealthTick(object sender, EventArgs e)
        {
            if (_host.PruneDeadWindows())
            {
                UpdateToolbarState();
                _sidebarList.SetActiveItemId(_host.ActiveItemId);
            }
            bool minimized = (WindowState == FormWindowState.Minimized);
            _host.EnforceActiveContainment(GetViewportScreenRect(), minimized, IsHandleCreated ? Handle : IntPtr.Zero);
        }

        private void SyncActiveWindowBounds()
        {
            if (!IsHandleCreated) return;
            bool minimized = (WindowState == FormWindowState.Minimized);
            if (_lastWindowState == FormWindowState.Minimized && !minimized && _restoreSyncTimer != null)
            {
                _restoreSyncTimer.Stop();
                _restoreSyncTimer.Start();
            }
            _lastWindowState = WindowState;
            _host.SyncActiveBounds(GetViewportScreenRect(), minimized);
        }

        private Rectangle GetViewportScreenRect()
        {
            if (_viewportPanel == null || !_viewportPanel.IsHandleCreated) return Rectangle.Empty;
            Point topLeft = _viewportPanel.PointToScreen(Point.Empty);
            return new Rectangle(topLeft.X, topLeft.Y, _viewportPanel.ClientSize.Width, _viewportPanel.ClientSize.Height);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            const int WM_WINDOWPOSCHANGED = 0x0047;
            const int WM_EXITSIZEMOVE = 0x0232;
            if (m.Msg == WM_WINDOWPOSCHANGED || m.Msg == WM_EXITSIZEMOVE)
            {
                SyncActiveWindowBounds();
            }
        }

        private void OnFormClosingHandler(object sender, FormClosingEventArgs e)
        {
            if (_host.IsLaunching)
            {
                e.Cancel = true;
                return;
            }

            if (e.CloseReason == CloseReason.UserClosing && _host.RunningCount > 0)
            {
                DialogResult ans = ShowModalMessage(
                    "当前还有 " + _host.RunningCount + " 个浏览器窗口正在运行，确定退出工作台吗？\n（已吸附的指纹浏览器窗口会自动还原，不会丢失任务）",
                    "退出确认",
                    true);
                if (ans != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            if (_healthTimer != null) _healthTimer.Stop();
            if (_restoreSyncTimer != null) _restoreSyncTimer.Stop();

            _config.WindowMaximized = (WindowState == FormWindowState.Maximized);
            if (WindowState == FormWindowState.Normal)
            {
                _config.WindowX = Location.X;
                _config.WindowY = Location.Y;
                _config.WindowW = Size.Width;
                _config.WindowH = Size.Height;
            }
            ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            _host.CloseAllDockedOnExit();
        }

        private WorkspaceItem GetActiveItem()
        {
            if (string.IsNullOrEmpty(_host.ActiveItemId)) return null;
            foreach (WorkspaceItem item in _config.Items)
            {
                if (string.Equals(item.Id, _host.ActiveItemId, StringComparison.OrdinalIgnoreCase)) return item;
            }
            return null;
        }

        private static bool IsPointOnAnyScreen(int x, int y)
        {
            Point pt = new Point(x + 40, y + 40);
            foreach (Screen scr in Screen.AllScreens)
            {
                if (scr.WorkingArea.Contains(pt)) return true;
            }
            return false;
        }

        private static void CopyItemFields(WorkspaceItem src, WorkspaceItem dst)
        {
            dst.Name = src.Name;
            dst.BrowserKind = src.BrowserKind;
            dst.Section = src.Section;
            dst.Mode = src.Mode;
            dst.ProfileType = src.ProfileType;
            dst.ProfileDirectory = src.ProfileDirectory;
            dst.Url = src.Url;
            dst.Badge = src.Badge;
            dst.ProxyServer = src.ProxyServer;
        }

        private static ModernButton MakeCapsuleButton(string text, Color bg, Color fg, int height, bool bold)
        {
            ModernButton b = new ModernButton();
            b.Text = text;
            b.Padding = new Padding(4, 0, 4, 0);
            b.Height = height;
            b.CornerRadius = height / 2;
            b.AutoWidth = true;
            b.BgColor = bg;
            b.HoverColor = Theme.BgInputHover;
            b.BorderColor = Theme.Border;
            b.ForeColor = fg;
            if (bold) b.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
            return b;
        }
    }
}
