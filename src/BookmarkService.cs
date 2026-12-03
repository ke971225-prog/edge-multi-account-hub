using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace EdgeHub
{
    public class BookmarkNode
    {
        public string Title { get; set; }
        public string Url { get; set; }
        public bool IsFolder { get; set; }
        public List<BookmarkNode> Children { get; set; }

        public BookmarkNode()
        {
            Title = "";
            Url = "";
            IsFolder = false;
            Children = new List<BookmarkNode>();
        }
    }

    public static class BookmarkService
    {
        public static string ResolveChromiumBookmarksFile(WorkspaceItem item)
        {
            if (item == null) return null;
            if (string.Equals(item.ProfileType, "edge_profile", StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(Path.Combine(EdgeScanner.GetDefaultUserDataRoot(), item.ProfileDirectory), "Bookmarks");
            }
            if (string.Equals(item.ProfileType, "chrome_profile", StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(Path.Combine(EdgeScanner.GetChromeUserDataRoot(), item.ProfileDirectory), "Bookmarks");
            }
            if (string.Equals(item.ProfileType, "custom_dir", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(item.ProfileDirectory))
            {
                string direct = Path.Combine(item.ProfileDirectory, "Bookmarks");
                if (File.Exists(direct)) return direct;
                string inDefault = Path.Combine(Path.Combine(item.ProfileDirectory, "Default"), "Bookmarks");
                if (File.Exists(inDefault)) return inDefault;
                return inDefault;
            }
            return null;
        }

        public static string ResolveBookmarksFileInCustomFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return null;
            string direct = Path.Combine(folderPath, "Bookmarks");
            if (File.Exists(direct)) return direct;
            string inDefault = Path.Combine(Path.Combine(folderPath, "Default"), "Bookmarks");
            if (File.Exists(inDefault)) return inDefault;
            return null;
        }

        public static List<BookmarkNode> ReadChromiumBookmarks(string bookmarksFilePath, out int totalCount)
        {
            totalCount = 0;
            List<BookmarkNode> roots = new List<BookmarkNode>();
            if (string.IsNullOrEmpty(bookmarksFilePath) || !File.Exists(bookmarksFilePath)) return roots;

            string raw = File.ReadAllText(bookmarksFilePath, Encoding.UTF8);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            Dictionary<string, object> doc = ser.Deserialize<Dictionary<string, object>>(raw);
            if (doc == null || !doc.ContainsKey("roots")) return roots;

            Dictionary<string, object> rootsObj = doc["roots"] as Dictionary<string, object>;
            if (rootsObj == null) return roots;

            string[] rootKeys = new string[] { "bookmark_bar", "other", "synced" };
            foreach (string rk in rootKeys)
            {
                if (!rootsObj.ContainsKey(rk)) continue;
                Dictionary<string, object> nodeDict = rootsObj[rk] as Dictionary<string, object>;
                if (nodeDict == null) continue;
                BookmarkNode parsed = ParseDictNode(nodeDict, ref totalCount);
                if (parsed != null && parsed.Children.Count > 0)
                {
                    roots.Add(parsed);
                }
            }
            return roots;
        }

        private static BookmarkNode ParseDictNode(Dictionary<string, object> dict, ref int count)
        {
            BookmarkNode node = new BookmarkNode();
            node.Title = dict.ContainsKey("name") && dict["name"] != null ? dict["name"].ToString() : "未命名";
            string type = dict.ContainsKey("type") && dict["type"] != null ? dict["type"].ToString() : "folder";
            if (string.Equals(type, "url", StringComparison.OrdinalIgnoreCase))
            {
                node.IsFolder = false;
                node.Url = dict.ContainsKey("url") && dict["url"] != null ? dict["url"].ToString() : "";
                if (!string.IsNullOrEmpty(node.Url)) count++;
                return node;
            }

            node.IsFolder = true;
            if (dict.ContainsKey("children") && dict["children"] is System.Collections.ArrayList)
            {
                System.Collections.ArrayList arr = (System.Collections.ArrayList)dict["children"];
                foreach (object childObj in arr)
                {
                    Dictionary<string, object> cd = childObj as Dictionary<string, object>;
                    if (cd == null) continue;
                    BookmarkNode child = ParseDictNode(cd, ref count);
                    if (child != null) node.Children.Add(child);
                }
            }
            return node;
        }

        public static void ExportToNetscapeHtml(List<BookmarkNode> roots, string outputHtmlPath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE NETSCAPE-Bookmark-file-1>");
            sb.AppendLine("<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">");
            sb.AppendLine("<TITLE>Bookmarks</TITLE>");
            sb.AppendLine("<H1>Bookmarks</H1>");
            sb.AppendLine("<DL><p>");
            foreach (BookmarkNode root in roots)
            {
                WriteHtmlNode(sb, root, 1);
            }
            sb.AppendLine("</DL><p>");
            File.WriteAllText(outputHtmlPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static void WriteHtmlNode(StringBuilder sb, BookmarkNode node, int indent)
        {
            string pad = new string(' ', indent * 4);
            string title = WebUtility.HtmlEncode(node.Title ?? "");
            if (node.IsFolder)
            {
                sb.Append(pad).Append("<DT><H3>").Append(title).AppendLine("</H3>");
                sb.Append(pad).AppendLine("<DL><p>");
                foreach (BookmarkNode child in node.Children)
                {
                    WriteHtmlNode(sb, child, indent + 1);
                }
                sb.Append(pad).AppendLine("</DL><p>");
            }
            else if (!string.IsNullOrEmpty(node.Url))
            {
                string url = WebUtility.HtmlEncode(node.Url);
                sb.Append(pad).Append("<DT><A HREF=\"").Append(url).Append("\">").Append(title).AppendLine("</A>");
            }
        }

        public static int MergeBookmarksIntoTarget(List<BookmarkNode> sourceRoots, string targetBookmarksFile, string importFolderName)
        {
            if (string.IsNullOrEmpty(targetBookmarksFile)) throw new ArgumentException("目标书签路径无效");

            string targetDir = Path.GetDirectoryName(targetBookmarksFile);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;

            Dictionary<string, object> targetDoc;
            if (File.Exists(targetBookmarksFile))
            {
                File.Copy(targetBookmarksFile, targetBookmarksFile + ".bak", true);
                string raw = File.ReadAllText(targetBookmarksFile, Encoding.UTF8);
                targetDoc = ser.Deserialize<Dictionary<string, object>>(raw);
            }
            else
            {
                targetDoc = CreateEmptyChromiumBookmarksDoc();
            }

            if (!targetDoc.ContainsKey("roots") || !(targetDoc["roots"] is Dictionary<string, object>))
            {
                targetDoc["roots"] = CreateEmptyChromiumBookmarksDoc()["roots"];
            }

            Dictionary<string, object> rootsObj = (Dictionary<string, object>)targetDoc["roots"];
            Dictionary<string, object> bar = rootsObj.ContainsKey("bookmark_bar") ? (rootsObj["bookmark_bar"] as Dictionary<string, object>) : null;
            if (bar == null)
            {
                bar = CreateFolderDict("书签栏", 1);
                rootsObj["bookmark_bar"] = bar;
            }

            System.Collections.ArrayList barChildren = bar.ContainsKey("children") ? (bar["children"] as System.Collections.ArrayList) : null;
            if (barChildren == null)
            {
                barChildren = new System.Collections.ArrayList();
                bar["children"] = barChildren;
            }

            int nextId = 10000;
            int imported = 0;
            Dictionary<string, object> wrapperFolder = CreateFolderDict(importFolderName, nextId++);
            System.Collections.ArrayList wrapperChildren = (System.Collections.ArrayList)wrapperFolder["children"];

            foreach (BookmarkNode root in sourceRoots)
            {
                object converted = ConvertToChromiumDict(root, ref nextId, ref imported);
                if (converted != null) wrapperChildren.Add(converted);
            }

            barChildren.Add(wrapperFolder);
            string jsonOut = ser.Serialize(targetDoc);
            File.WriteAllText(targetBookmarksFile, jsonOut, new UTF8Encoding(false));
            return imported;
        }

        private static Dictionary<string, object> CreateEmptyChromiumBookmarksDoc()
        {
            Dictionary<string, object> roots = new Dictionary<string, object>();
            roots["bookmark_bar"] = CreateFolderDict("Bookmarks bar", 1);
            roots["other"] = CreateFolderDict("Other bookmarks", 2);
            roots["synced"] = CreateFolderDict("Mobile bookmarks", 3);

            Dictionary<string, object> doc = new Dictionary<string, object>();
            doc["checksum"] = "";
            doc["roots"] = roots;
            doc["version"] = 1;
            return doc;
        }

        private static Dictionary<string, object> CreateFolderDict(string name, int id)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["children"] = new System.Collections.ArrayList();
            d["date_added"] = "13350000000000000";
            d["date_last_used"] = "0";
            d["date_modified"] = "13350000000000000";
            d["guid"] = Guid.NewGuid().ToString("D");
            d["id"] = id.ToString();
            d["name"] = name;
            d["type"] = "folder";
            return d;
        }

        private static Dictionary<string, object> ConvertToChromiumDict(BookmarkNode node, ref int nextId, ref int importedCount)
        {
            if (node.IsFolder)
            {
                Dictionary<string, object> folder = CreateFolderDict(node.Title, nextId++);
                System.Collections.ArrayList list = (System.Collections.ArrayList)folder["children"];
                foreach (BookmarkNode child in node.Children)
                {
                    Dictionary<string, object> c = ConvertToChromiumDict(child, ref nextId, ref importedCount);
                    if (c != null) list.Add(c);
                }
                return folder;
            }
            if (string.IsNullOrEmpty(node.Url)) return null;
            importedCount++;
            Dictionary<string, object> urlDict = new Dictionary<string, object>();
            urlDict["date_added"] = "13350000000000000";
            urlDict["date_last_used"] = "0";
            urlDict["guid"] = Guid.NewGuid().ToString("D");
            urlDict["id"] = (nextId++).ToString();
            urlDict["name"] = node.Title;
            urlDict["type"] = "url";
            urlDict["url"] = node.Url;
            return urlDict;
        }
    }
}
