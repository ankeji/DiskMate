using System;
using System.Collections.Generic;
using System.IO;

namespace DiskMate
{
    /// <summary>一组应用缓存目录，最终会合成结果列表里的一行。</summary>
    internal class AppCacheGroup
    {
        public string Key = "";
        public string Name = "";
        public string Cat = "";
        public string Note = "";
        public string[] Dirs = new string[0];
        public string[] Processes = new string[0];
    }

    /// <summary>
    /// 已知应用的缓存目录白名单。
    ///
    /// 设计约束（和清理体检一致）：
    /// 1. 只认明确的缓存目录名（Cache / Code Cache / GPUCache / cache2 / ...），绝不清整个应用目录；
    /// 2. 目录不存在就跳过，不做模糊匹配、不猜用户数据位置；
    /// 3. 聊天记录、账号数据、配置、数据库一律不进白名单；
    /// 4. 路径里带 * 的段做一层目录通配，用于 Firefox Profiles、JetBrains 版本号目录这类结构。
    /// </summary>
    internal static class AppCacheCatalog
    {
        private class Rule
        {
            public string Key, Name, Cat, Note, Proc, Rel;
            public Rule(string key, string name, string cat, string note, string proc, string rel)
            {
                Key = key; Name = name; Cat = cat; Note = note; Proc = proc; Rel = rel;
            }
        }

        private static readonly Rule[] Rules = new Rule[]
        {
            // ---- 即时通讯：只取缓存目录，不碰聊天记录 ----
            new Rule("appcache-im", "即时通讯缓存", "应用", "QQ / 钉钉 / 飞书 / 企业微信的缓存目录，不含聊天记录与账号数据", "QQ|DingTalk|Lark|Feishu|WXWork|wemeet",
                "{local}\\Tencent\\QQ\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{roaming}\\Tencent\\QQ\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{roaming}\\Tencent\\QQ\\Temp"),
            new Rule("appcache-im", "", "", "", "", "{local}\\DingTalk\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{roaming}\\DingTalk\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{local}\\Lark\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{local}\\Lark\\Code Cache"),
            new Rule("appcache-im", "", "", "", "", "{local}\\Feishu\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{local}\\WXWork\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{roaming}\\Tencent\\WXWork\\Cache"),
            new Rule("appcache-im", "", "", "", "", "{local}\\WeMeet\\Cache"),

            // ---- 其它 Chromium / Gecko 浏览器 ----
            new Rule("appcache-browser", "其它浏览器缓存", "浏览器", "Firefox / Brave / Opera / Vivaldi 的网页缓存；书签、密码、登录状态不受影响", "firefox|brave|opera|vivaldi|360se|360chrome|SogouExplorer",
                "{local}\\Mozilla\\Firefox\\Profiles\\*\\cache2"),
            new Rule("appcache-browser", "", "", "", "", "{roaming}\\Mozilla\\Firefox\\Profiles\\*\\cache2"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\BraveSoftware\\Brave-Browser\\User Data\\*\\Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\BraveSoftware\\Brave-Browser\\User Data\\*\\Code Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\BraveSoftware\\Brave-Browser\\User Data\\*\\GPUCache"),
            new Rule("appcache-browser", "", "", "", "", "{roaming}\\Opera Software\\Opera Stable\\Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\Opera Software\\Opera Stable\\Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\Vivaldi\\User Data\\*\\Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\Vivaldi\\User Data\\*\\Code Cache"),
            new Rule("appcache-browser", "", "", "", "", "{local}\\360Chrome\\Chrome\\User Data\\*\\Cache"),
            new Rule("appcache-browser", "", "", "", "", "{roaming}\\360se6\\User Data\\*\\Cache"),

            // ---- 开发工具的缓存与日志 ----
            new Rule("appcache-ide", "编辑器与 IDE 缓存", "开发", "VS Code / JetBrains / Android Studio 的缓存与旧日志，插件与项目设置不受影响", "Code|Code - Insiders|idea64|studio64|pycharm64|WebStorm64|AndroidStudio",
                "{roaming}\\Code\\Cache"),
            new Rule("appcache-ide", "", "", "", "", "{roaming}\\Code\\Code Cache"),
            new Rule("appcache-ide", "", "", "", "", "{roaming}\\Code\\GPUCache"),
            new Rule("appcache-ide", "", "", "", "", "{roaming}\\Code\\CachedData"),
            new Rule("appcache-ide", "", "", "", "", "{roaming}\\Code - Insiders\\Cache"),
            new Rule("appcache-ide", "", "", "", "", "{roaming}\\Code - Insiders\\CachedData"),
            new Rule("appcache-ide", "", "", "", "", "{local}\\JetBrains\\*\\caches"),
            new Rule("appcache-ide", "", "", "", "", "{local}\\Google\\AndroidStudio*\\caches"),
            new Rule("appcache-ide", "", "", "", "", "{local}\\Postman\\Cache"),

            // ---- 游戏与媒体 ----
            new Rule("appcache-media", "游戏与媒体缓存", "应用", "Steam / Epic / Adobe / 剪映的下载与媒体缓存，已安装的游戏和工程文件不受影响", "steam|EpicGamesLauncher|AfterFX|Premiere Pro|Photoshop|JianyingPro|CapCut",
                "{pf86}\\Steam\\appcache\\httpcache"),
            new Rule("appcache-media", "", "", "", "", "{local}\\Steam\\htmlcache"),
            new Rule("appcache-media", "", "", "", "", "{local}\\EpicGamesLauncher\\Saved\\webcache"),
            new Rule("appcache-media", "", "", "", "", "{local}\\Adobe\\Common\\Media Cache Files"),
            new Rule("appcache-media", "", "", "", "", "{local}\\Adobe\\Common\\Media Cache"),
            new Rule("appcache-media", "", "", "", "", "{local}\\JianyingPro\\Cache"),
            new Rule("appcache-media", "", "", "", "", "{local}\\CapCut\\Cache"),

            // ---- Windows 更新下载缓存（中风险，单独一项） ----
            new Rule("winupdate", "Windows 更新下载缓存", "系统", "已下载但尚未安装的更新包，系统会在需要时重新下载", "",
                "{win}\\SoftwareDistribution\\Download"),
        };

        private static string[] Roots()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (string.IsNullOrEmpty(pf86))
            {
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                pf86 = string.IsNullOrEmpty(pf) ? "" : Path.Combine(pf, "..", "Program Files (x86)");
            }
            return new string[] { local, roaming, profile, win, common, pf86 };
        }

        private static string ExpandRoot(string rel, string[] roots)
        {
            string[] tags = { "{local}", "{roaming}", "{profile}", "{win}", "{common}", "{pf86}" };
            for (int i = 0; i < tags.Length; i++)
            {
                if (rel.StartsWith(tags[i], StringComparison.OrdinalIgnoreCase))
                {
                    string tail = rel.Substring(tags[i].Length).TrimStart('\\', '/');
                    return roots[i].Length == 0 ? "" : Path.Combine(roots[i], tail);
                }
            }
            return rel;
        }

        /// <summary>把带一段 * 的路径展开成实际存在的目录列表。</summary>
        private static void ExpandWildcard(string pattern, List<string> found)
        {
            if (pattern.IndexOf('*') < 0)
            {
                if (Directory.Exists(pattern)) found.Add(pattern);
                return;
            }
            try
            {
                string[] parts = pattern.Split(new char[] { Path.DirectorySeparatorChar }, StringSplitOptions.None);
                int star = -1;
                for (int i = 0; i < parts.Length; i++) if (parts[i] == "*" || parts[i].IndexOf('*') >= 0) { star = i; break; }
                if (star <= 0) return;

                string head = string.Join(Path.DirectorySeparatorChar.ToString(), parts, 0, star);
                string tail = string.Join(Path.DirectorySeparatorChar.ToString(), parts, star + 1, parts.Length - star - 1);
                if (!Directory.Exists(head)) return;

                string wild = parts[star];
                foreach (string d in Directory.EnumerateDirectories(head))
                {
                    string leaf = Path.GetFileName(d);
                    if (wild != "*" && !MatchSimple(wild, leaf)) continue;
                    string candidate = tail.Length == 0 ? d : Path.Combine(d, tail);
                    if (Directory.Exists(candidate)) found.Add(candidate);
                }
            }
            catch { }
        }

        private static bool MatchSimple(string wild, string value)
        {
            if (wild == "*") return true;
            int i = wild.IndexOf('*');
            if (i < 0) return string.Equals(wild, value, StringComparison.OrdinalIgnoreCase);
            string pre = wild.Substring(0, i);
            string post = wild.Substring(i + 1);
            return value.StartsWith(pre, StringComparison.OrdinalIgnoreCase)
                && value.EndsWith(post, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>按白名单收集当前机器上真实存在的缓存目录，按组合并。</summary>
        public static List<AppCacheGroup> Collect()
        {
            string[] roots = Roots();
            var map = new Dictionary<string, AppCacheGroup>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();

            foreach (Rule r in Rules)
            {
                string full = ExpandRoot(r.Rel, roots);
                if (full.Length == 0) continue;

                var dirs = new List<string>();
                ExpandWildcard(full, dirs);
                if (dirs.Count == 0) continue;

                AppCacheGroup g;
                if (!map.TryGetValue(r.Key, out g))
                {
                    g = new AppCacheGroup();
                    g.Key = r.Key;
                    g.Name = r.Name;
                    g.Cat = r.Cat;
                    g.Note = r.Note;
                    g.Processes = string.IsNullOrEmpty(r.Proc)
                        ? new string[0]
                        : r.Proc.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                    map[r.Key] = g;
                    order.Add(r.Key);
                }
                foreach (string d in dirs) if (!Contains(g.Dirs, d)) g.Dirs = Append(g.Dirs, d);
            }

            var result = new List<AppCacheGroup>();
            foreach (string k in order) result.Add(map[k]);
            return result;
        }

        private static bool Contains(string[] arr, string v)
        {
            foreach (string s in arr) if (string.Equals(s, v, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string[] Append(string[] arr, string v)
        {
            var l = new List<string>(arr);
            l.Add(v);
            return l.ToArray();
        }

        /// <summary>扫描步骤的标签（进度条上显示的那一行）。</summary>
        public static string StepLabel(AppCacheGroup g)
        {
            return g.Name;
        }
    }
}
