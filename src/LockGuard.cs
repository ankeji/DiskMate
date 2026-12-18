using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace DiskMate
{
    /// <summary>
    /// 通用的「文件被进程占用」处理。
    ///
    /// 微信专清里最早实现了"检测占用 → 提示关闭 → 结束进程 → 重试删除"，这里把
    /// 进程检测与结束抽出来给清理体检、浏览器缓存、大文件页共用；每一处自己决定
    /// 什么时候问用户、要不要重试（清理流程只在清理前问一次，微信专清在删不掉时问）。
    /// </summary>
    internal static class LockGuard
    {
        /// <summary>进程名到用户看得懂的名字；没配的就直接显示进程名。</summary>
        private static readonly Dictionary<string, string> Names =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "chrome", "Chrome" }, { "msedge", "Edge" }, { "firefox", "Firefox" },
                { "brave", "Brave" }, { "opera", "Opera" }, { "vivaldi", "Vivaldi" },
                { "Code", "VS Code" }, { "Code - Insiders", "VS Code Insiders" },
                { "idea64", "IntelliJ IDEA" }, { "studio64", "Android Studio" },
                { "steam", "Steam" }, { "EpicGamesLauncher", "Epic Games" },
                { "QQ", "QQ" }, { "DingTalk", "钉钉" }, { "Lark", "飞书" },
                { "Feishu", "飞书" }, { "WXWork", "企业微信" }, { "Weixin", "微信" },
                { "WeChatAppEx", "微信" }, { "JianyingPro", "剪映" }
            };

        /// <summary>大文件删除失败时用来给出"可能是谁占着"的诊断，不主动结束任何进程。</summary>
        public static readonly string[] CommonLockers =
        {
            "chrome", "msedge", "firefox", "Code", "Weixin", "WeChatAppEx",
            "QQ", "DingTalk", "Lark", "WXWork", "steam", "EXCEL", "WINWORD",
            "POWERPNT", "Acrobat", "Photoshop", "JianyingPro", "OUTLOOK"
        };

        public static string Display(string proc)
        {
            string s;
            return Names.TryGetValue(proc, out s) ? s : proc;
        }

        public static string Describe(string[] procs)
        {
            var seen = new List<string>();
            if (procs == null) return "";
            foreach (string p in procs)
            {
                string d = Display(p);
                bool has = false;
                foreach (string s in seen) if (s == d) { has = true; break; }
                if (!has) seen.Add(d);
            }
            return string.Join("、", seen.ToArray());
        }

        /// <summary>这些进程里当前真正跑着的（去重，返回原始进程名）。</summary>
        public static string[] Running(string[] procs)
        {
            var found = new List<string>();
            if (procs == null) return found.ToArray();
            foreach (string name in procs)
            {
                if (string.IsNullOrEmpty(name)) continue;
                bool has = false;
                foreach (string s in found) if (s == name) { has = true; break; }
                if (has) continue;
                try
                {
                    Process[] ps = Process.GetProcessesByName(name);
                    bool any = ps.Length > 0;
                    foreach (Process p in ps) { try { p.Dispose(); } catch { } }
                    if (any) found.Add(name);
                }
                catch { }
            }
            return found.ToArray();
        }

        /// <summary>结束给定进程，返回成功结束的个数。</summary>
        public static int Kill(string[] procs)
        {
            int n = 0;
            if (procs == null) return 0;
            foreach (string name in procs)
            {
                if (string.IsNullOrEmpty(name)) continue;
                Process[] ps;
                try { ps = Process.GetProcessesByName(name); }
                catch { continue; }
                foreach (Process p in ps)
                {
                    try { p.Kill(); n++; }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
            }
            if (n > 0)
            {
                try { Thread.Sleep(500); } catch { }
            }
            return n;
        }

        /// <summary>勾选项里所有需要关注的进程名（合并去重）。</summary>
        public static string[] ProcessesOf(List<CleanItem> items)
        {
            var all = new List<string>();
            foreach (CleanItem it in items)
            {
                if (it.Processes == null) continue;
                foreach (string p in it.Processes)
                {
                    if (string.IsNullOrEmpty(p)) continue;
                    bool has = false;
                    foreach (string s in all) if (string.Equals(s, p, StringComparison.OrdinalIgnoreCase)) { has = true; break; }
                    if (!has) all.Add(p);
                }
            }
            return all.ToArray();
        }
    }
}
