using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EdgeHub
{
    internal static class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest();
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "EdgeHub_SingleInstance_Mutex_v1", out createdNew))
            {
                if (!createdNew)
                {
                    IntPtr existing = FindWindow(null, "BrowserHub · 多浏览器工作台");
                    if (existing != IntPtr.Zero)
                    {
                        ShowWindow(existing, 9);
                        SetForegroundWindow(existing);
                    }
                    return 0;
                }

                new WindowHost().CleanupOrphanedWindows();
                Application.Run(new MainForm());
                return 0;
            }
        }

        private static int RunSelfTest()
        {
            StringBuilder log = new StringBuilder();
            bool allPassed = true;
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test.log");
            string tempConfig = Path.Combine(Path.GetTempPath(), "edgehub_selftest_config.json");
            string tempProfile = Path.Combine(Path.GetTempPath(), "EdgeHubSelfTest_" + Guid.NewGuid().ToString("N").Substring(0, 8));

            try
            {
                // 1. FindEdgeExe
                string edgeExe = EdgeScanner.FindEdgeExe();
                if (!string.IsNullOrEmpty(edgeExe) && File.Exists(edgeExe))
                {
                    log.AppendLine("EdgeExe: PASS (" + edgeExe + ")");
                }
                else
                {
                    log.AppendLine("EdgeExe: FAIL");
                    allPassed = false;
                }

                // 2. ScanEdge / Chrome / Firefox Profiles
                List<DiscoveredEdgeProfile> edgeProfiles = EdgeScanner.ScanEdgeProfiles();
                List<DiscoveredEdgeProfile> chromeProfiles = EdgeScanner.ScanChromeProfiles();
                List<DiscoveredEdgeProfile> ffProfiles = EdgeScanner.ScanFirefoxProfiles();
                if (edgeProfiles.Count >= 1)
                {
                    log.AppendLine("ScanProfiles: PASS (Edge=" + edgeProfiles.Count + ", Chrome=" + chromeProfiles.Count + ", Firefox=" + ffProfiles.Count + ")");
                }
                else
                {
                    log.AppendLine("ScanProfiles: FAIL (0 Edge profiles)");
                    allPassed = false;
                }

                // 2b. Bookmark HTML Export RoundTrip
                List<BookmarkNode> bmRoots = new List<BookmarkNode>();
                BookmarkNode bmFolder = new BookmarkNode { Title = "Test", IsFolder = true };
                bmFolder.Children.Add(new BookmarkNode { Title = "Gemini", Url = "https://gemini.google.com/app", IsFolder = false });
                bmRoots.Add(bmFolder);
                string bmHtml = Path.Combine(Path.GetTempPath(), "edgehub_bm_test.html");
                BookmarkService.ExportToNetscapeHtml(bmRoots, bmHtml);
                if (File.Exists(bmHtml) && File.ReadAllText(bmHtml).Contains("https://gemini.google.com/app"))
                {
                    log.AppendLine("BookmarkExport: PASS");
                }
                else
                {
                    log.AppendLine("BookmarkExport: FAIL");
                    allPassed = false;
                }
                try { if (File.Exists(bmHtml)) File.Delete(bmHtml); } catch { }

                // 3. ConfigStore Round-trip
                AppConfig cfg = new AppConfig();
                EdgeScanner.SyncDiscoveredProfiles(cfg);
                ConfigStore.Save(cfg, tempConfig);
                AppConfig reloaded = ConfigStore.Load(tempConfig);
                if (reloaded.Items.Count == cfg.Items.Count && reloaded.Items.Count >= 1)
                {
                    log.AppendLine("ConfigRoundTrip: PASS (" + reloaded.Items.Count + " items)");
                }
                else
                {
                    log.AppendLine("ConfigRoundTrip: FAIL");
                    allPassed = false;
                }

                // 4. Win32HostSmokeTest
                using (Form dummyHost = new Form())
                {
                    dummyHost.Text = "EdgeHub SelfTest Host";
                    dummyHost.StartPosition = FormStartPosition.Manual;
                    dummyHost.Location = new Point(100, 100);
                    dummyHost.Size = new Size(1000, 700);
                    dummyHost.Show();
                    Application.DoEvents();

                    WorkspaceItem testItem = new WorkspaceItem();
                    testItem.Id = "selftest_1";
                    testItem.Name = "SelfTest";
                    testItem.Section = "pinned";
                    testItem.Mode = "app";
                    testItem.ProfileType = "custom_dir";
                    testItem.ProfileDirectory = tempProfile;
                    testItem.Url = "about:blank";

                    WindowHost host = new WindowHost();
                    string err;
                    Rectangle target = new Rectangle(360, 140, 720, 560);
                    bool launched = host.EnsureLaunchedAndDock(testItem, dummyHost.Handle, target, 4, out err);
                    if (launched && host.IsRunning(testItem.Id))
                    {
                        HostedWindow hw = host.GetHosted(testItem.Id);
                        log.AppendLine("Win32HostSmokeTest: PASS (HWND=0x" + hw.Hwnd.ToInt64().ToString("X") + ")");
                        host.CloseAllDockedOnExit();
                        for (int i = 0; i < 20; i++)
                        {
                            Application.DoEvents();
                            Thread.Sleep(100);
                            if (!host.IsRunning(testItem.Id) && !host.PruneDeadWindows())
                            {
                                break;
                            }
                        }
                    }
                    else
                    {
                        log.AppendLine("Win32HostSmokeTest: FAIL (" + err + ")");
                        allPassed = false;
                    }
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("Exception: " + ex.ToString());
                allPassed = false;
            }
            finally
            {
                try { if (File.Exists(tempConfig)) File.Delete(tempConfig); } catch { }
                try { if (Directory.Exists(tempProfile)) Directory.Delete(tempProfile, true); } catch { }
                File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false));
            }

            return allPassed ? 0 : 1;
        }
    }
}
