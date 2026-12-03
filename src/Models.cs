using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace EdgeHub
{
    public class WorkspaceItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string BrowserKind { get; set; }   // "edge", "chrome", "firefox", "fingerprint"
        public string Section { get; set; }       // "pinned" or "profile"
        public string Mode { get; set; }          // "app" or "browser"
        public string ProfileType { get; set; }   // "edge_profile", "chrome_profile", "firefox_profile", "custom_dir", "external_hwnd"
        public string ProfileDirectory { get; set; }
        public string Url { get; set; }
        public string Badge { get; set; }
        public string ProxyServer { get; set; }
        public bool Hidden { get; set; }
        public int Order { get; set; }

        public WorkspaceItem()
        {
            Id = "";
            Name = "";
            BrowserKind = "edge";
            Section = "profile";
            Mode = "browser";
            ProfileType = "edge_profile";
            ProfileDirectory = "Default";
            Url = "edge://newtab";
            Badge = "Edge";
            ProxyServer = "";
            Hidden = false;
            Order = 0;
        }

        public WorkspaceItem Clone()
        {
            WorkspaceItem copy = new WorkspaceItem();
            copy.Id = this.Id;
            copy.Name = this.Name;
            copy.BrowserKind = this.BrowserKind;
            copy.Section = this.Section;
            copy.Mode = this.Mode;
            copy.ProfileType = this.ProfileType;
            copy.ProfileDirectory = this.ProfileDirectory;
            copy.Url = this.Url;
            copy.Badge = this.Badge;
            copy.ProxyServer = this.ProxyServer;
            copy.Hidden = this.Hidden;
            copy.Order = this.Order;
            return copy;
        }
    }

    public class ProxyNode
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ProxyUrl { get; set; }
        public string LastExitIp { get; set; }
        public int LastLatencyMs { get; set; }
        public bool GeminiOk { get; set; }

        public ProxyNode()
        {
            Id = "";
            Name = "";
            ProxyUrl = "";
            LastExitIp = "";
            LastLatencyMs = -1;
            GeminiOk = false;
        }

        public string DisplayLabel()
        {
            string status = "";
            if (LastLatencyMs >= 0)
            {
                status = GeminiOk ? (" · " + LastLatencyMs + "ms [正常]") : (" · " + LastLatencyMs + "ms [受限]");
            }
            if (!string.IsNullOrEmpty(LastExitIp))
            {
                return Name + " (" + LastExitIp + ")" + status;
            }
            return Name + " (" + ProxyUrl + ")" + status;
        }
    }

    public class AppConfig
    {
        public List<WorkspaceItem> Items { get; set; }
        public List<ProxyNode> ProxyNodes { get; set; }
        public string LastActiveId { get; set; }
        public string ActiveCategory { get; set; }
        public int SidebarWidth { get; set; }
        public int WindowX { get; set; }
        public int WindowY { get; set; }
        public int WindowW { get; set; }
        public int WindowH { get; set; }
        public bool WindowMaximized { get; set; }
        public int MaxActiveWindows { get; set; }

        public AppConfig()
        {
            Items = new List<WorkspaceItem>();
            ProxyNodes = new List<ProxyNode>();
            LastActiveId = "";
            ActiveCategory = "favorites";
            SidebarWidth = 272;
            WindowX = -1;
            WindowY = -1;
            WindowW = 1400;
            WindowH = 880;
            WindowMaximized = false;
            MaxActiveWindows = 4;
        }
    }

    public class PresetSite
    {
        public string Label { get; private set; }
        public string Badge { get; private set; }
        public string Url { get; private set; }

        public PresetSite(string label, string badge, string url)
        {
            Label = label;
            Badge = badge;
            Url = url;
        }

        public static List<PresetSite> All()
        {
            List<PresetSite> list = new List<PresetSite>();
            list.Add(new PresetSite("Gemini", "Gemini", "https://gemini.google.com/app"));
            list.Add(new PresetSite("Google Flow", "Flow", "https://labs.google/fx/tools/flow"));
            list.Add(new PresetSite("Google Colab", "Colab", "https://colab.research.google.com"));
            list.Add(new PresetSite("ChatGPT", "ChatGPT", "https://chatgpt.com"));
            list.Add(new PresetSite("Muse", "Muse", "https://muse.ai"));
            list.Add(new PresetSite("Claude", "Claude", "https://claude.ai"));
            list.Add(new PresetSite("NotebookLM", "NotebookLM", "https://notebooklm.google.com"));
            list.Add(new PresetSite("AI Studio", "AI Studio", "https://aistudio.google.com"));
            return list;
        }
    }

    public static class ConfigStore
    {
        public static string DefaultConfigPath
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            }
        }

        public static AppConfig Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return new AppConfig();
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                AppConfig cfg = serializer.Deserialize<AppConfig>(json);
                if (cfg == null)
                {
                    return new AppConfig();
                }
                if (cfg.Items == null)
                {
                    cfg.Items = new List<WorkspaceItem>();
                }
                if (cfg.ProxyNodes == null)
                {
                    cfg.ProxyNodes = new List<ProxyNode>();
                }
                SeedDefaultProxyNodesIfEmpty(cfg);
                if (string.IsNullOrEmpty(cfg.ActiveCategory)) cfg.ActiveCategory = "favorites";
                if (cfg.SidebarWidth < 230 || cfg.SidebarWidth > 480)
                {
                    cfg.SidebarWidth = 272;
                }
                if (cfg.WindowW < 640) cfg.WindowW = 1400;
                if (cfg.WindowH < 480) cfg.WindowH = 880;
                if (cfg.MaxActiveWindows < 0 || cfg.MaxActiveWindows > 20)
                {
                    cfg.MaxActiveWindows = 4;
                }
                foreach (WorkspaceItem item in cfg.Items)
                {
                    if (string.IsNullOrEmpty(item.Id)) item.Id = Guid.NewGuid().ToString("N");
                    if (string.IsNullOrEmpty(item.Section)) item.Section = "profile";
                    if (string.IsNullOrEmpty(item.Mode)) item.Mode = "browser";
                    if (string.IsNullOrEmpty(item.ProfileType)) item.ProfileType = "edge_profile";
                    if (string.IsNullOrEmpty(item.BrowserKind))
                    {
                        if (string.Equals(item.ProfileType, "chrome_profile", StringComparison.OrdinalIgnoreCase)) item.BrowserKind = "chrome";
                        else if (string.Equals(item.ProfileType, "firefox_profile", StringComparison.OrdinalIgnoreCase)) item.BrowserKind = "firefox";
                        else if (string.Equals(item.ProfileType, "external_hwnd", StringComparison.OrdinalIgnoreCase)) item.BrowserKind = "fingerprint";
                        else item.BrowserKind = "edge";
                    }
                    if (string.IsNullOrEmpty(item.Url)) item.Url = "edge://newtab";
                    if (string.IsNullOrEmpty(item.Badge)) item.Badge = "Edge";
                    if (item.ProxyServer == null) item.ProxyServer = "";
                }
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static void SeedDefaultProxyNodesIfEmpty(AppConfig cfg)
        {
            if (cfg == null) return;
            if (cfg.ProxyNodes == null) cfg.ProxyNodes = new List<ProxyNode>();
            if (cfg.ProxyNodes.Count > 0) return;

            ProxyNode n1 = new ProxyNode();
            n1.Id = "node_example_1";
            n1.Name = "Example-Proxy-1 · 1080";
            n1.ProxyUrl = "socks5://127.0.0.1:1080";
            n1.LastExitIp = "";
            cfg.ProxyNodes.Add(n1);
        }

        public static void Save(AppConfig config, string path)
        {
            if (config == null || string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string raw = serializer.Serialize(config);
            string formatted = FormatJson(raw);

            string tmp = path + ".tmp";
            File.WriteAllText(tmp, formatted, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        private static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return "{}";
            StringBuilder sb = new StringBuilder();
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (inString)
                {
                    sb.Append(ch);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    sb.Append(ch);
                }
                else if (ch == '{' || ch == '[')
                {
                    sb.Append(ch);
                    sb.AppendLine();
                    indent++;
                    sb.Append(' ', indent * 2);
                }
                else if (ch == '}' || ch == ']')
                {
                    sb.AppendLine();
                    indent--;
                    if (indent < 0) indent = 0;
                    sb.Append(' ', indent * 2);
                    sb.Append(ch);
                }
                else if (ch == ',')
                {
                    sb.Append(ch);
                    sb.AppendLine();
                    sb.Append(' ', indent * 2);
                }
                else if (ch == ':')
                {
                    sb.Append(": ");
                }
                else if (!char.IsWhiteSpace(ch))
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
