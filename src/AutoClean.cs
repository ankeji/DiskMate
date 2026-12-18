using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DiskMate
{
    /// <summary>
    /// 无人值守清理：--autoclean=low / --autoclean=dry。
    ///
    /// 完全不创建窗体、不弹任何对话框、不读账号、不联网：
    /// 直接跑和界面同一套扫描步骤与风险分级，只挑「低风险 + 纯目录」项，
    /// 跳过回收站清空 / 休眠文件 / 驱动包这些需要人工确认的特殊项。
    /// 结果只写本机日志，退出码 0 表示正常结束（无论删了多少）。
    /// </summary>
    internal static class AutoClean
    {
        private static string LogDir
        {
            get
            {
                try
                {
                    string d = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "DiskMate", "logs");
                    Directory.CreateDirectory(d);
                    return d;
                }
                catch { return ""; }
            }
        }

        public static string LogFile { get { return Path.Combine(LogDir, "autoclean.log"); } }

        /// <summary>返回给用户看的一段摘要；dry=true 时只统计不删除。</summary>
        public static string Run(string mode)
        {
            bool dry = string.Equals(mode, "dry", StringComparison.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            sb.AppendLine("DiskMate 无人值守清理  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("模式: " + (dry ? "试运行（不删除）" : "仅低风险"));

            var list = new List<CleanItem>();
            foreach (ScanStep s in MainForm.BuildScanSteps())
            {
                try { s.Run(list); }
                catch (Exception ex) { sb.AppendLine("  扫描步骤失败: " + s.Label + " - " + ex.Message); }
            }
            MainForm.AssignRisk(list);

            long freed = 0, estimated = 0;
            int done = 0, skipped = 0;
            var log = new StringBuilder();
            foreach (CleanItem it in list)
            {
                if (it.Risk != 0) { skipped++; continue; }
                if (it.Kind != "dir") { skipped++; continue; }
                estimated += it.Size;
                long itemFreed = 0;
                int used = 0;
                foreach (string t in it.Targets)
                {
                    if (Exclusions.IsExcluded(t)) continue;
                    used++;
                    long f = 0;
                    if (!dry)
                    {
                        try { f = Engine.ClearDir(t, log); }
                        catch (Exception ex) { log.AppendLine("    失败: " + t + " - " + ex.Message); }
                    }
                    itemFreed += f;
                }
                if (used == 0) { skipped++; continue; }
                freed += itemFreed;
                done++;
                sb.AppendLine("  " + it.Name + "  预计 " + Theme.Fmt(it.Size)
                    + (dry ? "" : "  实际 " + Theme.Fmt(itemFreed)));
            }
            sb.AppendLine("项目: 处理 " + done + " / 跳过(非低风险或特殊项) " + skipped);
            sb.AppendLine("预计可释放: " + Theme.Fmt(estimated));
            if (!dry) sb.AppendLine("实际释放: " + Theme.Fmt(freed));
            if (log.Length > 0) sb.AppendLine(log.ToString().TrimEnd());
            sb.AppendLine("----");

            try { File.AppendAllText(LogFile, sb.ToString() + Environment.NewLine, Encoding.UTF8); }
            catch { }
            return sb.ToString().TrimEnd();
        }

        public static string LastLog(int maxLines)
        {
            try
            {
                if (!File.Exists(LogFile)) return "";
                string[] lines = File.ReadAllLines(LogFile, Encoding.UTF8);
                int start = Math.Max(0, lines.Length - maxLines);
                var sb = new StringBuilder();
                for (int i = start; i < lines.Length; i++) sb.AppendLine(lines[i]);
                return sb.ToString();
            }
            catch { return ""; }
        }

        /// <summary>一键注册任务计划用的命令（复制到剪贴板或写进 .bat）。</summary>
        public static string TaskCommand()
        {
            string exe = "";
            try { exe = System.Windows.Forms.Application.ExecutablePath; }
            catch { exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DiskMate.exe"); }
            return "schtasks /Create /TN \"DiskMate AutoClean\" /TR \"\\\"" + exe
                + "\\\" --autoclean=low\" /SC DAILY /ST 03:00 /F";
        }

        public static string WriteTaskScript()
        {
            string dir = LogDir;
            if (dir.Length == 0) return "";
            try
            {
                string p = Path.Combine(dir, "autoclean-task.bat");
                File.WriteAllText(p, "@echo off\r\n" + TaskCommand() + "\r\npause\r\n", Encoding.ASCII);
                return p;
            }
            catch { return ""; }
        }
    }
}
