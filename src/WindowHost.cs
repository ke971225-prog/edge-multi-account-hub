using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EdgeHub
{
    public class ExternalFingerprintWindow
    {
        public IntPtr Hwnd { get; set; }
        public string ProcessName { get; set; }
        public string Title { get; set; }
    }

    public class HostedWindow
    {
        public string ItemId { get; set; }
        public IntPtr Hwnd { get; set; }
        public IntPtr OrigExStyle { get; set; }
        public IntPtr OrigOwner { get; set; }
        public bool IsExternal { get; set; }
        public DateTime LastActivatedUtc { get; set; }
        public WorkspaceItem Item { get; set; }
        public bool HasCachedInsets { get; set; }
        public int CachedLeftInset { get; set; }
        public int CachedTopInset { get; set; }
        public int CachedRightInset { get; set; }
        public int CachedBottomInset { get; set; }
    }

    public class WindowHost
    {
        private readonly Dictionary<string, HostedWindow> _hosted = new Dictionary<string, HostedWindow>(StringComparer.OrdinalIgnoreCase);
        private string _activeItemId = "";
        private bool _launching = false;
        private int _modalSuspendCount = 0;
        private DateTime _lastSnapUtc = DateTime.MinValue;
        private IntPtr _hostFormHwnd = IntPtr.Zero;
        private ITaskbarList _taskbarList;

        public WindowHost()
        {
            try
            {
                _taskbarList = (ITaskbarList)new TaskbarListClass();
                _taskbarList.HrInit();
            }
            catch
            {
                _taskbarList = null;
            }
        }

        private void HideFromTaskbar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            try
            {
                long ex = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE).ToInt64();
                if ((ex & WS_EX_APPWINDOW) != 0 || (ex & WS_EX_TOOLWINDOW) == 0)
                {
                    ex &= ~WS_EX_APPWINDOW;
                    ex |= WS_EX_TOOLWINDOW;
                    SetWindowLongPtrCompat(hwnd, GWL_EXSTYLE, new IntPtr(ex));
                }
                if (_taskbarList != null)
                {
                    _taskbarList.DeleteTab(hwnd);
                }
            }
            catch { }
        }

        private void RestoreToTaskbar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            try
            {
                if (_taskbarList != null)
                {
                    _taskbarList.AddTab(hwnd);
                }
            }
            catch { }
        }

        public string ActiveItemId
        {
            get { return _activeItemId; }
        }

        public bool IsLaunching
        {
            get { return _launching; }
        }

        public int RunningCount
        {
            get
            {
                int count = 0;
                foreach (HostedWindow hw in _hosted.Values)
                {
                    if (hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd))
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public bool IsRunning(string itemId)
        {
            HostedWindow hw;
            if (!_hosted.TryGetValue(itemId, out hw)) return false;
            return hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd);
        }

        public HostedWindow GetHosted(string itemId)
        {
            HostedWindow hw;
            if (_hosted.TryGetValue(itemId, out hw) && hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd))
            {
                return hw;
            }
            return null;
        }

        public List<ExternalFingerprintWindow> ScanRunningFingerprintWindows()
        {
            List<ExternalFingerprintWindow> list = new List<ExternalFingerprintWindow>();
            HashSet<IntPtr> tracked = new HashSet<IntPtr>();
            foreach (HostedWindow hw in _hosted.Values)
            {
                if (hw.Hwnd != IntPtr.Zero) tracked.Add(hw.Hwnd);
            }

            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!IsWindow(hwnd) || !IsWindowVisible(hwnd) || tracked.Contains(hwnd)) return true;

                StringBuilder cls = new StringBuilder(64);
                GetClassName(hwnd, cls, cls.Capacity);
                if (!string.Equals(cls.ToString(), "Chrome_WidgetWin_1", StringComparison.Ordinal)) return true;

                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0 || pid == (uint)Process.GetCurrentProcess().Id) return true;

                string procName = "";
                string exePath = "";
                try
                {
                    using (Process p = Process.GetProcessById((int)pid))
                    {
                        procName = p.ProcessName ?? "";
                        try { exePath = p.MainModule != null ? (p.MainModule.FileName ?? "") : ""; } catch { }
                    }
                }
                catch { return true; }

                StringBuilder titleSb = new StringBuilder(256);
                GetWindowText(hwnd, titleSb, titleSb.Capacity);
                string winTitle = titleSb.ToString().Trim();

                // Exclude Virtual Browser main console window ("Virtual Browser | 2.x.x" / VirtualBrowser.Runtime.exe)
                if (winTitle.StartsWith("Virtual Browser |", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(procName, "VirtualBrowser.Runtime", StringComparison.OrdinalIgnoreCase)) return true;

                bool isVirtualBrowserEnv =
                    string.Equals(procName, "VirtualBrowser", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(winTitle);

                bool isOtherFingerprint =
                    procName.IndexOf("FingerprintBrowser", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    procName.IndexOf("MuseBrowser", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    procName.IndexOf("BitBrowser", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isVirtualBrowserEnv && !isOtherFingerprint) return true;

                RECT r;
                if (GetWindowRect(hwnd, out r) && (r.Right - r.Left) > 150 && (r.Bottom - r.Top) > 150)
                {
                    ExternalFingerprintWindow info = new ExternalFingerprintWindow();
                    info.Hwnd = hwnd;
                    info.ProcessName = procName;
                    info.Title = string.IsNullOrEmpty(winTitle) ? ("指纹窗口 (" + procName + ")") : winTitle;
                    list.Add(info);
                }
                return true;
            }, IntPtr.Zero);

            return list;
        }

        public bool AttachExternalWindow(WorkspaceItem item, IntPtr hwnd, IntPtr hostFormHwnd, Rectangle targetScreenRect)
        {
            if (item == null || hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;

            HostedWindow hw = new HostedWindow();
            hw.ItemId = item.Id;
            hw.Hwnd = hwnd;
            hw.OrigExStyle = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE);
            hw.OrigOwner = GetWindowLongPtrCompat(hwnd, GWLP_HWNDPARENT);
            hw.IsExternal = true;
            hw.LastActivatedUtc = DateTime.UtcNow;
            hw.Item = item.Clone();
            _hosted[item.Id] = hw;

            ApplyDockStyles(hw, hostFormHwnd);
            SwitchTo(item.Id, targetScreenRect, true);
            return true;
        }

        public bool EnsureLaunchedAndDock(
            WorkspaceItem item,
            IntPtr hostFormHwnd,
            Rectangle targetScreenRect,
            int maxActiveWindows,
            out string errorMessage)
        {
            errorMessage = "";
            if (item == null)
            {
                errorMessage = "无效的配置项";
                return false;
            }

            if (_launching)
            {
                errorMessage = "正在启动另一个窗口，请稍候";
                return false;
            }

            PruneDeadWindows();

            HostedWindow existing;
            if (_hosted.TryGetValue(item.Id, out existing) && existing.Hwnd != IntPtr.Zero && IsWindow(existing.Hwnd))
            {
                existing.Item = item.Clone();
                existing.LastActivatedUtc = DateTime.UtcNow;
                SwitchTo(item.Id, targetScreenRect, true);
                return true;
            }

            if (string.Equals(item.ProfileType, "external_hwnd", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "该指纹窗口已关闭，请在指纹浏览器客户端重新启动后点「🧲 吸附指纹」。";
                return false;
            }

            string exePath = ResolveBrowserExecutable(item);
            if (string.IsNullOrEmpty(exePath))
            {
                errorMessage = "未找到对应的浏览器程序（" + item.BrowserKind + "）";
                return false;
            }

            bool isFirefox = string.Equals(item.BrowserKind, "firefox", StringComparison.OrdinalIgnoreCase);

            _launching = true;
            try
            {
                HashSet<IntPtr> before = SnapshotBrowserTopWindows(isFirefox);
                string args = BuildBrowserArguments(item, false, item.Url, targetScreenRect);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = args;
                psi.UseShellExecute = false;

                Process.Start(psi);

                IntPtr newHwnd = IntPtr.Zero;
                Stopwatch sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 9500)
                {
                    Application.DoEvents();
                    Thread.Sleep(60);
                    newHwnd = FindNewlyAppearedBrowserWindow(before, isFirefox);
                    if (newHwnd != IntPtr.Zero)
                    {
                        break;
                    }
                }

                if (newHwnd == IntPtr.Zero)
                {
                    errorMessage = "等待浏览器窗口就绪超时，可能窗口被合并到已有进程或启动较慢。";
                    return false;
                }

                HostedWindow hw = new HostedWindow();
                hw.ItemId = item.Id;
                hw.Hwnd = newHwnd;
                hw.OrigExStyle = GetWindowLongPtrCompat(newHwnd, GWL_EXSTYLE);
                hw.OrigOwner = GetWindowLongPtrCompat(newHwnd, GWLP_HWNDPARENT);
                hw.IsExternal = false;
                hw.LastActivatedUtc = DateTime.UtcNow;
                hw.Item = item.Clone();
                _hosted[item.Id] = hw;

                string prevId = _activeItemId;
                ApplyDockStyles(hw, hostFormHwnd);
                _activeItemId = item.Id;
                SyncBounds(hw, targetScreenRect, true);

                if (!string.IsNullOrEmpty(prevId) && !string.Equals(prevId, item.Id, StringComparison.OrdinalIgnoreCase))
                {
                    HostedWindow prev;
                    if (_hosted.TryGetValue(prevId, out prev) && prev.Hwnd != IntPtr.Zero && IsWindow(prev.Hwnd))
                    {
                        ShowWindow(prev.Hwnd, SW_HIDE);
                    }
                }

                Thread.Sleep(120);
                Application.DoEvents();
                if (IsWindow(hw.Hwnd))
                {
                    ApplyDockStyles(hw, hostFormHwnd);
                    SyncBounds(hw, targetScreenRect, true);
                }

                EnforceMaxActiveWindows(maxActiveWindows, item.Id);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "启动失败: " + ex.Message;
                return false;
            }
            finally
            {
                _launching = false;
            }
        }

        public void SwitchTo(string itemId, Rectangle targetScreenRect, bool activate)
        {
            HostedWindow hw;
            if (!_hosted.TryGetValue(itemId, out hw) || hw.Hwnd == IntPtr.Zero || !IsWindow(hw.Hwnd))
            {
                return;
            }

            hw.LastActivatedUtc = DateTime.UtcNow;
            string prevId = _activeItemId;
            _activeItemId = itemId;
            SyncBounds(hw, targetScreenRect, activate);
            if (!string.IsNullOrEmpty(prevId) && !string.Equals(prevId, itemId, StringComparison.OrdinalIgnoreCase))
            {
                HostedWindow prev;
                if (_hosted.TryGetValue(prevId, out prev) && prev.Hwnd != IntPtr.Zero && IsWindow(prev.Hwnd))
                {
                    ShowWindow(prev.Hwnd, SW_HIDE);
                }
            }
        }

        public void SetActiveVisible(bool visible, Rectangle targetScreenRect)
        {
            if (!visible)
            {
                _modalSuspendCount++;
            }
            else
            {
                _modalSuspendCount = Math.Max(0, _modalSuspendCount - 1);
            }
            if (string.IsNullOrEmpty(_activeItemId)) return;
            HostedWindow hw;
            if (!_hosted.TryGetValue(_activeItemId, out hw) || hw.Hwnd == IntPtr.Zero || !IsWindow(hw.Hwnd)) return;
            if (_modalSuspendCount > 0)
            {
                ShowWindow(hw.Hwnd, SW_HIDE);
            }
            else
            {
                SyncBounds(hw, targetScreenRect, true);
            }
        }

        public void SyncActiveBounds(Rectangle targetScreenRect, bool hostMinimized)
        {
            if (_modalSuspendCount > 0 || string.IsNullOrEmpty(_activeItemId)) return;
            HostedWindow hw;
            if (!_hosted.TryGetValue(_activeItemId, out hw)) return;
            if (hw.Hwnd == IntPtr.Zero || !IsWindow(hw.Hwnd)) return;

            if (hostMinimized)
            {
                ShowWindow(hw.Hwnd, SW_HIDE);
                return;
            }

            SyncBounds(hw, targetScreenRect, false);
        }

        public void EnforceActiveContainment(Rectangle targetScreenRect, bool hostMinimized, IntPtr hostFormHwnd)
        {
            if (hostFormHwnd != IntPtr.Zero) _hostFormHwnd = hostFormHwnd;
            if (_modalSuspendCount > 0 || string.IsNullOrEmpty(_activeItemId) || _launching) return;
            HostedWindow hw;
            if (!_hosted.TryGetValue(_activeItemId, out hw)) return;
            if (hw.Hwnd == IntPtr.Zero || !IsWindow(hw.Hwnd)) return;

            if (hostMinimized)
            {
                if (IsWindowVisible(hw.Hwnd)) ShowWindow(hw.Hwnd, SW_HIDE);
                return;
            }

            if (targetScreenRect.Width < 50 || targetScreenRect.Height < 50) return;

            // 1. If active hosted window is still hidden after host restored, force reveal & redraw immediately
            if (!IsWindowVisible(hw.Hwnd) || IsZoomed(hw.Hwnd) || IsIconic(hw.Hwnd))
            {
                SyncBounds(hw, targetScreenRect, false);
                _lastSnapUtc = DateTime.UtcNow;
                return;
            }

            // 2. Keep host sidebar glued directly behind the hosted browser when user activates the browser directly
            IntPtr fg = GetForegroundWindow();
            if (fg == hw.Hwnd && _hostFormHwnd != IntPtr.Zero && IsWindow(_hostFormHwnd))
            {
                IntPtr nextBelowBrowser = GetWindow(hw.Hwnd, GW_HWNDNEXT);
                if (nextBelowBrowser != _hostFormHwnd)
                {
                    SetWindowPos(_hostFormHwnd, hw.Hwnd, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            }
            else if (fg == _hostFormHwnd && _hostFormHwnd != IntPtr.Zero)
            {
                // Host is foreground: ensure hosted browser sits directly above host (not hidden behind it)
                IntPtr nextAboveHost = GetWindow(_hostFormHwnd, GW_HWNDPREV);
                if (nextAboveHost != hw.Hwnd)
                {
                    SyncBounds(hw, targetScreenRect, false);
                    _lastSnapUtc = DateTime.UtcNow;
                    return;
                }
            }

            if ((DateTime.UtcNow - _lastSnapUtc).TotalMilliseconds < 1200) return;

            // Keep taskbar clean: hide active and any stray inactive hosted windows from Windows taskbar
            HideFromTaskbar(hw.Hwnd);
            foreach (HostedWindow other in _hosted.Values)
            {
                if (other.Hwnd != IntPtr.Zero && other.Hwnd != hw.Hwnd && IsWindow(other.Hwnd))
                {
                    if (IsWindowVisible(other.Hwnd))
                    {
                        ShowWindow(other.Hwnd, SW_HIDE);
                    }
                    HideFromTaskbar(other.Hwnd);
                }
            }

            RECT extRect;
            if (DwmGetWindowAttribute(hw.Hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out extRect, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                if (Math.Abs(extRect.Left - targetScreenRect.Left) > 16 ||
                    Math.Abs(extRect.Top - targetScreenRect.Top) > 16 ||
                    Math.Abs((extRect.Right - extRect.Left) - targetScreenRect.Width) > 20 ||
                    Math.Abs((extRect.Bottom - extRect.Top) - targetScreenRect.Height) > 20)
                {
                    SyncBounds(hw, targetScreenRect, false);
                    _lastSnapUtc = DateTime.UtcNow;
                }
            }
        }

        private void EnforceMaxActiveWindows(int maxActiveWindows, string incomingItemId)
        {
            if (maxActiveWindows <= 0) return;

            List<HostedWindow> docked = new List<HostedWindow>();
            foreach (HostedWindow hw in _hosted.Values)
            {
                if (!hw.IsExternal && hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd) &&
                    !string.Equals(hw.ItemId, incomingItemId, StringComparison.OrdinalIgnoreCase))
                {
                    docked.Add(hw);
                }
            }

            while (docked.Count >= maxActiveWindows)
            {
                HostedWindow oldest = docked[0];
                for (int i = 1; i < docked.Count; i++)
                {
                    if (docked[i].LastActivatedUtc < oldest.LastActivatedUtc)
                    {
                        oldest = docked[i];
                    }
                }
                docked.Remove(oldest);
                CloseHosted(oldest.ItemId);
            }
        }

        public void CloseHosted(string itemId)
        {
            HostedWindow hw;
            if (!_hosted.TryGetValue(itemId, out hw)) return;
            if (hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd))
            {
                RestoreBeforeClose(hw.Hwnd);
                if (hw.IsExternal)
                {
                    ShowWindow(hw.Hwnd, SW_SHOW);
                }
                else
                {
                    PostMessage(hw.Hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                }
            }
            _hosted.Remove(itemId);
            if (string.Equals(_activeItemId, itemId, StringComparison.OrdinalIgnoreCase))
            {
                _activeItemId = "";
            }
        }

        private void RestoreBeforeClose(IntPtr hwnd)
        {
            SetWindowRgn(hwnd, IntPtr.Zero, true);
            SetWindowLongPtrCompat(hwnd, GWLP_HWNDPARENT, IntPtr.Zero);

            long style = GetWindowLongPtrCompat(hwnd, GWL_STYLE).ToInt64();
            style |= WS_MAXIMIZEBOX;
            SetWindowLongPtrCompat(hwnd, GWL_STYLE, new IntPtr(style));

            long ex = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE).ToInt64();
            ex &= ~WS_EX_TOOLWINDOW;
            ex |= WS_EX_APPWINDOW;
            SetWindowLongPtrCompat(hwnd, GWL_EXSTYLE, new IntPtr(ex));
            RestoreToTaskbar(hwnd);
        }

        public void CleanupOrphanedWindows()
        {
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (!IsWindow(hwnd)) return true;
                if (!IsSupportedBrowserProcess(hwnd, false) && !IsSupportedBrowserProcess(hwnd, true)) return true;

                IntPtr owner = GetWindowLongPtrCompat(hwnd, GWLP_HWNDPARENT);
                long ex = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE).ToInt64();
                bool isTool = (ex & WS_EX_TOOLWINDOW) != 0;
                if (isTool && (owner == IntPtr.Zero || !IsWindow(owner)))
                {
                    RestoreBeforeClose(hwnd);
                    ShowWindow(hwnd, SW_SHOW);
                    PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                }
                return true;
            }, IntPtr.Zero);
        }

        public void CloseAllDockedOnExit()
        {
            List<HostedWindow> list = new List<HostedWindow>(_hosted.Values);
            foreach (HostedWindow hw in list)
            {
                if (hw.Hwnd != IntPtr.Zero && IsWindow(hw.Hwnd))
                {
                    RestoreBeforeClose(hw.Hwnd);
                    if (hw.IsExternal)
                    {
                        ShowWindow(hw.Hwnd, SW_SHOW);
                    }
                    else
                    {
                        PostMessage(hw.Hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                }
            }
            _hosted.Clear();
            _activeItemId = "";
        }

        public bool OpenUrlInActiveProfile(WorkspaceItem item, string url, out string errorMessage)
        {
            errorMessage = "";
            if (item == null || string.IsNullOrEmpty(url))
            {
                errorMessage = "无效的目标网址";
                return false;
            }
            if (string.Equals(item.ProfileType, "external_hwnd", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "外部指纹窗口不支持从工作台命令行新建标签，请直接在右侧浏览器栏内新建标签页。";
                return false;
            }

            string exePath = ResolveBrowserExecutable(item);
            if (string.IsNullOrEmpty(exePath))
            {
                errorMessage = "未找到浏览器执行文件";
                return false;
            }

            HostedWindow hw = GetHosted(item.Id);
            if (hw != null && string.Equals(item.Mode, "browser", StringComparison.OrdinalIgnoreCase))
            {
                SetForegroundWindow(hw.Hwnd);
                Thread.Sleep(100);
            }

            string args = BuildBrowserArguments(item, true, url, Rectangle.Empty);
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            Process.Start(psi);
            return true;
        }

        public bool PruneDeadWindows()
        {
            List<string> dead = new List<string>();
            foreach (KeyValuePair<string, HostedWindow> kv in _hosted)
            {
                if (kv.Value.Hwnd == IntPtr.Zero || !IsWindow(kv.Value.Hwnd))
                {
                    dead.Add(kv.Key);
                }
            }
            foreach (string id in dead)
            {
                _hosted.Remove(id);
                if (string.Equals(_activeItemId, id, StringComparison.OrdinalIgnoreCase))
                {
                    _activeItemId = "";
                }
            }
            return dead.Count > 0;
        }

        private static string ResolveBrowserExecutable(WorkspaceItem item)
        {
            if (string.Equals(item.BrowserKind, "chrome", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.ProfileType, "chrome_profile", StringComparison.OrdinalIgnoreCase))
            {
                return EdgeScanner.FindChromeExe();
            }
            if (string.Equals(item.BrowserKind, "firefox", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.ProfileType, "firefox_profile", StringComparison.OrdinalIgnoreCase))
            {
                return EdgeScanner.FindFirefoxExe();
            }
            return EdgeScanner.FindEdgeExe();
        }

        private void ApplyDockStyles(HostedWindow hw, IntPtr hostFormHwnd)
        {
            if (hostFormHwnd != IntPtr.Zero) _hostFormHwnd = hostFormHwnd;
            if (IsZoomed(hw.Hwnd) || IsIconic(hw.Hwnd))
            {
                ShowWindow(hw.Hwnd, SW_RESTORE);
            }

            ShowWindow(hw.Hwnd, SW_HIDE);
            SetWindowLongPtrCompat(hw.Hwnd, GWLP_HWNDPARENT, hostFormHwnd);

            long style = GetWindowLongPtrCompat(hw.Hwnd, GWL_STYLE).ToInt64();
            style &= ~WS_MAXIMIZEBOX;
            SetWindowLongPtrCompat(hw.Hwnd, GWL_STYLE, new IntPtr(style));

            long ex = GetWindowLongPtrCompat(hw.Hwnd, GWL_EXSTYLE).ToInt64();
            ex &= ~WS_EX_APPWINDOW;
            ex |= WS_EX_TOOLWINDOW;
            SetWindowLongPtrCompat(hw.Hwnd, GWL_EXSTYLE, new IntPtr(ex));

            SetWindowPos(
                hw.Hwnd,
                IntPtr.Zero,
                0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            HideFromTaskbar(hw.Hwnd);
        }

        private void SyncBounds(HostedWindow hw, Rectangle targetScreenRect, bool activate)
        {
            if (targetScreenRect.Width < 50 || targetScreenRect.Height < 50) return;

            bool wasHidden = !IsWindowVisible(hw.Hwnd);
            if (IsZoomed(hw.Hwnd) || IsIconic(hw.Hwnd))
            {
                ShowWindow(hw.Hwnd, SW_RESTORE);
            }
            if (wasHidden)
            {
                ShowWindow(hw.Hwnd, activate ? SW_SHOW : SW_SHOWNOACTIVATE);
            }

            int leftInset = hw.HasCachedInsets ? hw.CachedLeftInset : 0;
            int topInset = hw.HasCachedInsets ? hw.CachedTopInset : 0;
            int rightInset = hw.HasCachedInsets ? hw.CachedRightInset : 0;
            int bottomInset = hw.HasCachedInsets ? hw.CachedBottomInset : 0;

            RECT winRect;
            RECT extRect;
            if (!wasHidden &&
                GetWindowRect(hw.Hwnd, out winRect) &&
                DwmGetWindowAttribute(hw.Hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out extRect, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                if (extRect.Right > extRect.Left && extRect.Bottom > extRect.Top)
                {
                    int li = Math.Max(0, extRect.Left - winRect.Left);
                    int ti = Math.Max(0, extRect.Top - winRect.Top);
                    int ri = Math.Max(0, winRect.Right - extRect.Right);
                    int bi = Math.Max(0, winRect.Bottom - extRect.Bottom);
                    // Guard against bogus huge insets from transitioning windows
                    if (li <= 24 && ti <= 24 && ri <= 24 && bi <= 24)
                    {
                        leftInset = hw.CachedLeftInset = li;
                        topInset = hw.CachedTopInset = ti;
                        rightInset = hw.CachedRightInset = ri;
                        bottomInset = hw.CachedBottomInset = bi;
                        hw.HasCachedInsets = true;
                    }
                }
            }

            int x = targetScreenRect.Left - leftInset;
            int y = targetScreenRect.Top - topInset;
            int w = targetScreenRect.Width + leftInset + rightInset;
            int h = targetScreenRect.Height + topInset + bottomInset;

            uint flags = SWP_SHOWWINDOW | SWP_FRAMECHANGED;
            if (!activate) flags |= SWP_NOACTIVATE;

            SetWindowRgn(hw.Hwnd, IntPtr.Zero, true);
            SetWindowPos(hw.Hwnd, HWND_TOP, x, y, w, h, flags);
            HideFromTaskbar(hw.Hwnd);

            if (wasHidden)
            {
                RedrawWindow(hw.Hwnd, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_UPDATENOW | RDW_ALLCHILDREN | RDW_FRAME);
            }

            if (activate)
            {
                SetForegroundWindow(hw.Hwnd);
            }
        }

        private string BuildBrowserArguments(WorkspaceItem item, bool openAsTabInExisting, string targetUrl, Rectangle targetRect)
        {
            string url = string.IsNullOrEmpty(targetUrl) ? "edge://newtab" : targetUrl;
            StringBuilder sb = new StringBuilder();

            if (string.Equals(item.BrowserKind, "firefox", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.ProfileType, "firefox_profile", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append("-profile \"").Append(item.ProfileDirectory).Append("\" ");
                if (openAsTabInExisting)
                {
                    sb.Append("-new-tab \"").Append(url).Append("\"");
                }
                else
                {
                    sb.Append("-new-window");
                    if (!string.IsNullOrEmpty(url) && !string.Equals(url, "about:home", StringComparison.OrdinalIgnoreCase))
                    {
                        sb.Append(" \"").Append(url).Append("\"");
                    }
                }
                return sb.ToString();
            }

            if (string.Equals(item.ProfileType, "custom_dir", StringComparison.OrdinalIgnoreCase))
            {
                if (!Directory.Exists(item.ProfileDirectory))
                {
                    Directory.CreateDirectory(item.ProfileDirectory);
                }
                sb.Append("--user-data-dir=\"").Append(item.ProfileDirectory).Append("\" ");
            }
            else
            {
                sb.Append("--profile-directory=\"").Append(item.ProfileDirectory).Append("\" ");
            }

            if (!string.IsNullOrEmpty(item.ProxyServer) && !string.IsNullOrEmpty(item.ProxyServer.Trim()))
            {
                sb.Append("--proxy-server=\"").Append(item.ProxyServer.Trim()).Append("\" ");
            }

            if (openAsTabInExisting)
            {
                sb.Append("\"").Append(url).Append("\"");
            }
            else
            {
                int w = targetRect.Width > 200 ? targetRect.Width : 1000;
                int h = targetRect.Height > 200 ? targetRect.Height : 700;
                int x = targetRect.Width > 200 ? targetRect.Left : 200;
                int y = targetRect.Height > 200 ? targetRect.Top : 100;
                sb.Append("--window-position=").Append(x).Append(",").Append(y).Append(" ");
                sb.Append("--window-size=").Append(w).Append(",").Append(h).Append(" ");

                if (string.Equals(item.Mode, "app", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append("--app=\"").Append(url).Append("\"");
                }
                else if (string.Equals(url, "edge://newtab", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(url, "chrome://newtab", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append("--new-window");
                }
                else
                {
                    sb.Append("--new-window \"").Append(url).Append("\"");
                }
            }

            return sb.ToString();
        }

        private HashSet<IntPtr> SnapshotBrowserTopWindows(bool firefox)
        {
            HashSet<IntPtr> set = new HashSet<IntPtr>();
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (IsWindow(hwnd) && IsWindowVisible(hwnd) && IsSupportedBrowserProcess(hwnd, firefox))
                {
                    set.Add(hwnd);
                }
                return true;
            }, IntPtr.Zero);
            return set;
        }

        private IntPtr FindNewlyAppearedBrowserWindow(HashSet<IntPtr> before, bool firefox)
        {
            IntPtr found = IntPtr.Zero;
            HashSet<IntPtr> alreadyTracked = new HashSet<IntPtr>();
            foreach (HostedWindow hw in _hosted.Values)
            {
                if (hw.Hwnd != IntPtr.Zero) alreadyTracked.Add(hw.Hwnd);
            }

            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (before.Contains(hwnd) || alreadyTracked.Contains(hwnd)) return true;
                if (!IsWindow(hwnd) || !IsWindowVisible(hwnd)) return true;
                if (!IsSupportedBrowserProcess(hwnd, firefox)) return true;

                RECT r;
                if (GetWindowRect(hwnd, out r))
                {
                    if ((r.Right - r.Left) > 120 && (r.Bottom - r.Top) > 120)
                    {
                        found = hwnd;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static bool IsSupportedBrowserProcess(IntPtr hwnd, bool firefox)
        {
            StringBuilder cls = new StringBuilder(64);
            GetClassName(hwnd, cls, cls.Capacity);
            string className = cls.ToString();

            if (firefox)
            {
                if (!string.Equals(className, "MozillaWindowClass", StringComparison.Ordinal)) return false;
            }
            else
            {
                if (!string.Equals(className, "Chrome_WidgetWin_1", StringComparison.Ordinal)) return false;
            }

            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0 || pid == (uint)Process.GetCurrentProcess().Id) return false;
            try
            {
                using (Process proc = Process.GetProcessById((int)pid))
                {
                    string name = proc.ProcessName ?? "";
                    if (firefox) return string.Equals(name, "firefox", StringComparison.OrdinalIgnoreCase);
                    return string.Equals(name, "msedge", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(name, "chrome", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        private static IntPtr GetWindowLongPtrCompat(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8) return GetWindowLongPtr64(hWnd, nIndex);
            return new IntPtr(GetWindowLong32(hWnd, nIndex));
        }

        private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            if (IntPtr.Size == 8) return SetWindowLongPtr64(hWnd, nIndex, dwNewLong);
            return new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
        }

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;
        private const int GWLP_HWNDPARENT = -8;
        private const long WS_MAXIMIZEBOX = 0x00010000L;
        private const long WS_EX_TOOLWINDOW = 0x00000080L;
        private const long WS_EX_APPWINDOW = 0x00040000L;
        private const int SW_HIDE = 0;
        private const int SW_SHOWNOACTIVATE = 4;
        private const int SW_SHOW = 5;
        private const int SW_RESTORE = 9;
        private const uint GW_HWNDNEXT = 2;
        private const uint GW_HWNDPREV = 3;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_ALLCHILDREN = 0x0080;
        private const uint RDW_UPDATENOW = 0x0100;
        private const uint RDW_FRAME = 0x0400;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint WM_CLOSE = 0x0010;
        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        private static readonly IntPtr HWND_TOP = IntPtr.Zero;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [ComImport]
        [Guid("56FDF342-FD6D-11d0-958A-006097C9A090")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ITaskbarList
        {
            void HrInit();
            void AddTab(IntPtr hwnd);
            void DeleteTab(IntPtr hwnd);
            void ActivateTab(IntPtr hwnd);
            void SetActiveAlt(IntPtr hwnd);
        }

        [ComImport]
        [Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
        private class TaskbarListClass
        {
        }
    }
}
