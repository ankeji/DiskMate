using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DiskMate
{
    /// <summary>
    /// 扫描历史与清理报告。
    ///
    /// 只写本机：%LOCALAPPDATA%\DiskMate\history.txt（不可写时退到 exe 目录）。
    /// 纯文本行格式，不引入 JSON 序列化，也不上传任何数据：
    ///   yyyy-MM-dd HH:mm:ss|可清理总量|key=字节;key=字节;...
    /// 最多保留 60 条， oldest 先丢。
    /// </summary>
    internal static class ScanHistory
    {
        internal class Snapshot
        {
            public DateTime Time;
            public long Total;
            public Dictionary<string, long> Items = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        }

        private const int Keep = 60;

        private static string[] Paths()
        {
            var list = new List<string>();
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskMate");
                try { Directory.CreateDirectory(dir); } catch { }
                list.Add(Path.Combine(dir, "history.txt"));
            }
            catch { }
            try { list.Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "history.txt")); }
            catch { }
            return list.ToArray();
        }

        private static string FilePath
        {
            get { string[] p = Paths(); return p.Length == 0 ? "" : p[0]; }
        }

        public static List<Snapshot> Load()
        {
            var list = new List<Snapshot>();
            try
            {
                foreach (string file in Paths())
                {
                    if (!File.Exists(file)) continue;
                    foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        Snapshot s = Parse(line);
                        if (s != null) list.Add(s);
                    }
                    break;   // 只认第一份能读到的
                }
            }
            catch { }
            return list;
        }

        private static Snapshot Parse(string line)
        {
            try
            {
                string[] p = line.Split('|');
                if (p.Length < 3) return null;
                var s = new Snapshot();
                s.Time = DateTime.ParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                s.Total = long.Parse(p[1], CultureInfo.InvariantCulture);
                foreach (string pair in p[2].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int i = pair.IndexOf('=');
                    if (i <= 0) continue;
                    long v;
                    if (long.TryParse(pair.Substring(i + 1), out v)) s.Items[pair.Substring(0, i)] = v;
                }
                return s;
            }
            catch { return null; }
        }

        private static string Format(Snapshot s)
        {
            var sb = new StringBuilder();
            sb.Append(s.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append('|').Append(s.Total.ToString(CultureInfo.InvariantCulture)).Append('|');
            bool first = true;
            foreach (KeyValuePair<string, long> kv in s.Items)
            {
                if (!first) sb.Append(';');
                first = false;
                sb.Append(kv.Key).Append('=').Append(kv.Value.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static void Append(List<CleanItem> items, long total)
        {
            var s = new Snapshot();
            s.Time = DateTime.Now;
            s.Total = total;
            foreach (CleanItem it in items)
            {
                if (string.IsNullOrEmpty(it.Key)) continue;
                s.Items[it.Key] = it.Size;
            }

            var list = Load();
            list.Add(s);
            while (list.Count > Keep) list.RemoveAt(0);

            var sb = new StringBuilder();
            sb.AppendLine("# DiskMate 扫描历史，由客户端自动维护；只存本机，不上传");
            foreach (Snapshot x in list) sb.AppendLine(Format(x));
            string text = sb.ToString();

            foreach (string file in Paths())
            {
                try { File.WriteAllText(file, text, Encoding.UTF8); return; }
                catch { }
            }
        }

        /// <summary>本次扫描相对上一次的变化，直接显示在结果页顶部。</summary>
        public static string Trend(List<CleanItem> items, long total)
        {
            var list = Load();
            if (list.Count == 0) return I18n.T("trend.first");
            Snapshot prev = list[list.Count - 1];

            long delta = total - prev.Total;
            long threshold = 50L * 1024 * 1024;   // 50 MB 以下视为持平，避免噪声

            if (Math.Abs(delta) < threshold) return I18n.T("trend.same");
            if (delta < 0) return I18n.F("trend.down", Theme.Fmt(-delta));

            // 找出涨得最多的两项，用本地化后的名字
            var now = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (CleanItem it in items) if (!string.IsNullOrEmpty(it.Key)) now[it.Key] = it.Size;

            var growth = new List<KeyValuePair<string, long>>();
            var keys = new List<string>(now.Keys);
            foreach (string k in prev.Items.Keys) if (!keys.Contains(k)) keys.Add(k);
            foreach (string k in keys)
            {
                long a = 0, b = 0;
                prev.Items.TryGetValue(k, out a);
                now.TryGetValue(k, out b);
                if (b - a > 0) growth.Add(new KeyValuePair<string, long>(k, b - a));
            }
            growth.Sort(delegate(KeyValuePair<string, long> x, KeyValuePair<string, long> y)
            { return y.Value.CompareTo(x.Value); });

            if (growth.Count == 0) return I18n.F("trend.upPlain", Theme.Fmt(delta));
            string n1 = I18n.T("item." + growth[0].Key + ".name", growth[0].Key);
            string who = n1;
            if (growth.Count > 1)
            {
                string n2 = I18n.T("item." + growth[1].Key + ".name", growth[1].Key);
                who = I18n.F("trend.who2", n1, n2);
            }
            return I18n.F("trend.up", Theme.Fmt(delta), who);
        }

        /// <summary>把一次清理的结果写成可复制/可归档的结构化报告，返回文件路径。</summary>
        public static string SaveReport(string text, string logDir)
        {
            string dir = logDir;
            if (string.IsNullOrEmpty(dir))
            {
                try
                {
                    dir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "DiskMate", "logs");
                }
                catch { }
            }
            try
            {
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string name = "clean-report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
                string file = Path.Combine(dir, name);
                File.WriteAllText(file, text, Encoding.UTF8);
                try { File.WriteAllText(Path.Combine(dir, "clean-report-latest.txt"), text, Encoding.UTF8); }
                catch { }
                return file;
            }
            catch { return ""; }
        }

        public static string LatestReport(string logDir)
        {
            try
            {
                string file = Path.Combine(logDir, "clean-report-latest.txt");
                return File.Exists(file) ? File.ReadAllText(file, Encoding.UTF8) : "";
            }
            catch { return ""; }
        }
    }

    /// <summary>把清理过程里已有的数据整理成一份人能看懂的报告。</summary>
    internal static class CleanReport
    {
        public static string Build(List<CleanItem> chosen, Dictionary<CleanItem, long> freed,
                                  long totalFreed, long delta, string failureLog)
        {
            var sb = new StringBuilder();
            sb.AppendLine("DiskMate 清理报告");
            sb.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("项目数：" + chosen.Count);
            sb.AppendLine("实际释放：" + Theme.Fmt(totalFreed));
            sb.AppendLine("磁盘可用空间增加：" + Theme.Fmt(delta));
            sb.AppendLine("");
            sb.AppendLine("逐项结果");
            sb.AppendLine("--------");
            string[] risk = { "低", "中", "高" };
            foreach (CleanItem it in chosen)
            {
                long f;
                freed.TryGetValue(it, out f);
                string r = it.Risk >= 0 && it.Risk <= 2 ? risk[it.Risk] : "?";
                sb.AppendLine("[" + r + "] " + it.Name
                    + "  预计 " + Theme.Fmt(it.Size)
                    + "  实际释放 " + Theme.Fmt(f)
                    + "  目录 " + (it.Targets == null ? 0 : it.Targets.Length) + " 个");
                if (it.Targets != null)
                    foreach (string t in it.Targets) sb.AppendLine("      " + t);
            }
            if (!string.IsNullOrEmpty(failureLog))
            {
                var bad = new StringBuilder();
                foreach (string raw in failureLog.Replace("\r", "").Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.IndexOf("失败", StringComparison.Ordinal) >= 0 ||
                        line.IndexOf("被占用", StringComparison.Ordinal) >= 0 ||
                        line.IndexOf("跳过", StringComparison.Ordinal) >= 0 ||
                        line.IndexOf("仍显示", StringComparison.Ordinal) >= 0 ||
                        line.IndexOf("0x", StringComparison.Ordinal) >= 0)
                        bad.AppendLine(line);
                }
                if (bad.Length > 0)
                {
                    sb.AppendLine("");
                    sb.AppendLine("失败与跳过");
                    sb.AppendLine("----------");
                    sb.Append(bad.ToString());
                }
            }
            sb.AppendLine("");
            sb.AppendLine("注：实际释放可能小于预计，被占用的文件会被跳过；低风险项走目录清理，回收站项不可恢复。");
            return sb.ToString();
        }
    }
}
