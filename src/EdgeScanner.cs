using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace EdgeHub
{
    public class DiscoveredEdgeProfile
    {
        public string BrowserKind { get; set; } // "edge", "chrome", "firefox"
        public string ProfileDirectory { get; set; }
        public string DisplayName { get; set; }
        public string UserName { get; set; }

        public string FriendlyLabel()
        {
            if (!string.IsNullOrEmpty(DisplayName) && !string.Equals(DisplayName, ProfileDirectory, StringComparison.OrdinalIgnoreCase))
            {
                return DisplayName + " [" + ProfileDirectory + "]";
            }
            if (!string.IsNullOrEmpty(UserName))
            {
                return UserName + " [" + ProfileDirectory + "]";
            }
            return ProfileDirectory;
        }
    }

    public static class EdgeScanner
    {
        public static string FindEdgeExe()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe"
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path)) return path;
            }
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localApp))
            {
                string userEdge = Path.Combine(localApp, @"Microsoft\Edge\Application\msedge.exe");
                if (File.Exists(userEdge)) return userEdge;
            }
            return null;
        }

        public static string FindChromeExe()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path)) return path;
            }
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localApp))
            {
                string userChrome = Path.Combine(localApp, @"Google\Chrome\Application\chrome.exe");
                if (File.Exists(userChrome)) return userChrome;
            }
            return null;
        }

        public static string FindFirefoxExe()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files\Mozilla Firefox\firefox.exe",
                @"C:\Program Files (x86)\Mozilla Firefox\firefox.exe"
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path)) return path;
            }
            return null;
        }

        public static string GetDefaultUserDataRoot()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localApp, @"Microsoft\Edge\User Data");
        }

        public static string GetChromeUserDataRoot()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localApp, @"Google\Chrome\User Data");
        }

        public static string GetFirefoxProfilesRoot()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, @"Mozilla\Firefox\Profiles");
        }

        public static List<DiscoveredEdgeProfile> ScanEdgeProfiles()
        {
            return ScanChromiumLocalState(Path.Combine(GetDefaultUserDataRoot(), "Local State"), "edge");
        }

        public static List<DiscoveredEdgeProfile> ScanChromeProfiles()
        {
            return ScanChromiumLocalState(Path.Combine(GetChromeUserDataRoot(), "Local State"), "chrome");
        }

        public static List<DiscoveredEdgeProfile> ScanFirefoxProfiles()
        {
            List<DiscoveredEdgeProfile> result = new List<DiscoveredEdgeProfile>();
            string root = GetFirefoxProfilesRoot();
            if (!Directory.Exists(root)) return result;

            try
            {
                string[] dirs = Directory.GetDirectories(root);
                foreach (string dir in dirs)
                {
                    string folderName = Path.GetFileName(dir);
                    string display = folderName;
                    int dot = folderName.IndexOf('.');
                    if (dot >= 0 && dot + 1 < folderName.Length)
                    {
                        display = folderName.Substring(dot + 1);
                    }
                    DiscoveredEdgeProfile p = new DiscoveredEdgeProfile();
                    p.BrowserKind = "firefox";
                    p.ProfileDirectory = dir;
                    p.DisplayName = "Firefox · " + display;
                    p.UserName = "";
                    result.Add(p);
                }
            }
            catch { }
            return result;
        }

        private static List<DiscoveredEdgeProfile> ScanChromiumLocalState(string localStatePath, string browserKind)
        {
            List<DiscoveredEdgeProfile> result = new List<DiscoveredEdgeProfile>();
            if (!File.Exists(localStatePath)) return result;

            try
            {
                string raw = File.ReadAllText(localStatePath, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(raw);
                if (root == null || !root.ContainsKey("profile")) return result;

                Dictionary<string, object> profileObj = root["profile"] as Dictionary<string, object>;
                if (profileObj == null || !profileObj.ContainsKey("info_cache")) return result;

                Dictionary<string, object> infoCache = profileObj["info_cache"] as Dictionary<string, object>;
                if (infoCache == null) return result;

                foreach (KeyValuePair<string, object> kv in infoCache)
                {
                    string dirName = kv.Key;
                    Dictionary<string, object> meta = kv.Value as Dictionary<string, object>;
                    string name = dirName;
                    string userName = "";

                    if (meta != null)
                    {
                        if (meta.ContainsKey("name") && meta["name"] != null)
                        {
                            string n = meta["name"].ToString().Trim();
                            if (!string.IsNullOrEmpty(n)) name = n;
                        }
                        if (meta.ContainsKey("user_name") && meta["user_name"] != null)
                        {
                            userName = meta["user_name"].ToString().Trim();
                        }
                    }

                    DiscoveredEdgeProfile p = new DiscoveredEdgeProfile();
                    p.BrowserKind = browserKind;
                    p.ProfileDirectory = dirName;
                    p.DisplayName = name;
                    p.UserName = userName;
                    result.Add(p);
                }

                result.Sort(CompareProfiles);
            }
            catch { }

            return result;
        }

        private static int CompareProfiles(DiscoveredEdgeProfile a, DiscoveredEdgeProfile b)
        {
            int rankA = ProfileSortRank(a.ProfileDirectory);
            int rankB = ProfileSortRank(b.ProfileDirectory);
            if (rankA != rankB) return rankA.CompareTo(rankB);
            return string.Compare(a.ProfileDirectory, b.ProfileDirectory, StringComparison.OrdinalIgnoreCase);
        }

        private static int ProfileSortRank(string dir)
        {
            if (string.Equals(dir, "Default", StringComparison.OrdinalIgnoreCase)) return 0;
            if (dir.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
            {
                int num;
                if (int.TryParse(dir.Substring(8).Trim(), out num))
                {
                    return num;
                }
            }
            return 10000;
        }

        public static int SyncDiscoveredProfiles(AppConfig config)
        {
            if (config == null) return 0;
            if (config.Items == null) config.Items = new List<WorkspaceItem>();

            bool wasEmpty = config.Items.Count == 0;
            int addedCount = 0;

            int maxOrder = 0;
            foreach (WorkspaceItem item in config.Items)
            {
                if (item.Order > maxOrder) maxOrder = item.Order;
            }

            // 1. Edge Profiles
            addedCount += MergeBrowserProfiles(config, ScanEdgeProfiles(), "edge", "edge_profile", "Edge", "edge://newtab", ref maxOrder);

            // 2. Chrome Profiles (if Chrome installed)
            if (!string.IsNullOrEmpty(FindChromeExe()))
            {
                addedCount += MergeBrowserProfiles(config, ScanChromeProfiles(), "chrome", "chrome_profile", "Chrome", "chrome://newtab", ref maxOrder);
            }

            // 3. Firefox Profiles (if Firefox installed)
            if (!string.IsNullOrEmpty(FindFirefoxExe()))
            {
                addedCount += MergeBrowserProfiles(config, ScanFirefoxProfiles(), "firefox", "firefox_profile", "Firefox", "about:home", ref maxOrder);
            }

            if (wasEmpty)
            {
                List<DiscoveredEdgeProfile> edgeList = ScanEdgeProfiles();
                if (edgeList.Count > 0)
                {
                    DiscoveredEdgeProfile proProfile = null;
                    DiscoveredEdgeProfile defaultProfile = null;
                    foreach (DiscoveredEdgeProfile p in edgeList)
                    {
                        if (proProfile == null && p.DisplayName.IndexOf("PRO", StringComparison.OrdinalIgnoreCase) >= 0) proProfile = p;
                        if (defaultProfile == null && string.Equals(p.ProfileDirectory, "Default", StringComparison.OrdinalIgnoreCase)) defaultProfile = p;
                    }
                    int pinOrder = 10;
                    if (proProfile != null)
                    {
                        config.Items.Insert(0, CreatePinnedGemini(proProfile, pinOrder));
                        pinOrder += 10;
                    }
                    if (defaultProfile != null && defaultProfile != proProfile)
                    {
                        config.Items.Insert(pinOrder == 10 ? 0 : 1, CreatePinnedGemini(defaultProfile, pinOrder));
                    }
                    else if (proProfile == null)
                    {
                        config.Items.Insert(0, CreatePinnedGemini(edgeList[0], pinOrder));
                    }
                }
            }

            return addedCount;
        }

        private static int MergeBrowserProfiles(
            AppConfig config,
            List<DiscoveredEdgeProfile> discovered,
            string browserKind,
            string profileType,
            string defaultBadge,
            string defaultUrl,
            ref int maxOrder)
        {
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WorkspaceItem item in config.Items)
            {
                if (string.Equals(item.ProfileType, profileType, StringComparison.OrdinalIgnoreCase))
                {
                    existing.Add(item.ProfileDirectory);
                }
            }

            int added = 0;
            foreach (DiscoveredEdgeProfile p in discovered)
            {
                if (existing.Contains(p.ProfileDirectory)) continue;
                maxOrder += 10;
                WorkspaceItem item = new WorkspaceItem();
                item.Id = browserKind + "_" + SanitizeId(p.ProfileDirectory);
                item.Name = string.IsNullOrEmpty(p.DisplayName) ? p.ProfileDirectory : p.DisplayName;
                item.BrowserKind = browserKind;
                item.Section = "profile";
                item.Mode = "browser";
                item.ProfileType = profileType;
                item.ProfileDirectory = p.ProfileDirectory;
                item.Url = defaultUrl;
                item.Badge = defaultBadge;
                item.Hidden = false;
                item.Order = maxOrder;
                config.Items.Add(item);
                added++;
            }
            return added;
        }

        private static WorkspaceItem CreatePinnedGemini(DiscoveredEdgeProfile p, int order)
        {
            WorkspaceItem item = new WorkspaceItem();
            item.Id = "pin_gemini_" + SanitizeId(p.ProfileDirectory);
            item.Name = string.IsNullOrEmpty(p.DisplayName) ? p.ProfileDirectory : p.DisplayName;
            item.BrowserKind = "edge";
            item.Section = "pinned";
            item.Mode = "app";
            item.ProfileType = "edge_profile";
            item.ProfileDirectory = p.ProfileDirectory;
            item.Url = "https://gemini.google.com/app";
            item.Badge = "Gemini";
            item.Hidden = false;
            item.Order = order;
            return item;
        }

        public static string SanitizeId(string input)
        {
            if (string.IsNullOrEmpty(input)) return Guid.NewGuid().ToString("N");
            StringBuilder sb = new StringBuilder();
            foreach (char c in input)
            {
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-')
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append('_');
                }
            }
            return sb.ToString();
        }
    }
}
