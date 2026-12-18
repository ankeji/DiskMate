using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DiskMate
{
    /// <summary>
    /// 排除规则（白名单）：把不想被扫描、清理、分析的目录永久排除。
    ///
    /// 复用 Theme.ReadSetting / WriteSetting 的 settings.ini 单键读写，
    /// 值用 " | " 分隔多个路径，避免引入新的配置文件格式。
    /// 只做「前缀匹配 + 路径边界」判断，大小写不敏感，不做通配符，规则越简单越不容易误伤。
    /// </summary>
    internal static class Exclusions
    {
        private const string Key = "exclude.paths";

        public static string[] Load()
        {
            var list = new List<string>();
            string raw = null;
            try { raw = Theme.ReadSetting(Key); } catch { }
            if (string.IsNullOrEmpty(raw)) return list.ToArray();
            foreach (string part in raw.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = part.Trim();
                if (p.Length < 2) continue;
                try { p = Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
                catch { continue; }
                if (!Contains(list, p)) list.Add(p);
            }
            return list.ToArray();
        }

        public static void Save(string[] paths)
        {
            var list = new List<string>();
            if (paths != null)
            {
                foreach (string s in paths)
                {
                    if (s == null) continue;
                    string p = s.Trim();
                    if (p.Length < 2) continue;
                    try { p = Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
                    catch { continue; }
                    if (!Contains(list, p)) list.Add(p);
                }
            }
            try { Theme.WriteSetting(Key, string.Join(" | ", list.ToArray())); }
            catch { }
        }

        private static bool Contains(List<string> list, string v)
        {
            foreach (string s in list)
                if (string.Equals(s, v, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>路径是否落在任一排除目录下（含自身）。</summary>
        public static bool IsExcluded(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            try { full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
            catch { return false; }
            foreach (string rule in Load())
            {
                if (full.Length < rule.Length) continue;
                if (!full.StartsWith(rule, StringComparison.OrdinalIgnoreCase)) continue;
                if (full.Length == rule.Length) return true;
                char c = full[rule.Length];
                if (c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar) return true;
            }
            return false;
        }

        /// <summary>过滤一批候选目录，返回未被排除的那些。</summary>
        public static string[] Filter(string[] dirs)
        {
            var keep = new List<string>();
            if (dirs == null) return keep.ToArray();
            foreach (string d in dirs) if (!IsExcluded(d)) keep.Add(d);
            return keep.ToArray();
        }

        /// <summary>把用户编辑框里的多行文本解析成路径数组。</summary>
        public static string[] Parse(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list.ToArray();
            foreach (string line in text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = line.Trim();
                if (p.Length < 2 || p.StartsWith("#")) continue;
                if (!Contains(list, p)) list.Add(p);
            }
            return list.ToArray();
        }

        public static string ToText(string[] paths)
        {
            var sb = new StringBuilder();
            if (paths != null) foreach (string p in paths) sb.AppendLine(p);
            return sb.ToString();
        }
    }
}
