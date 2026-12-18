using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace DiskMate
{
    internal class DupGroup
    {
        public string Hash = "";
        public long Size;
        public List<string> Files = new List<string>();
        public long Wasted { get { return Size * Math.Max(0, Files.Count - 1); } }
    }

    /// <summary>
    /// 重复文件查找：大小分组 → 头尾 64KB 快哈希 → 全文件 SHA256。
    /// 三级收敛避免对整盘做全哈希；只读、不做任何删除，删除统一走回收站。
    /// 硬链接（NumberOfLinks > 1）、符号链接/联接点、系统目录与排除目录一律跳过。
    /// </summary>
    internal static class DupScanner
    {
        private const int Chunk = 64 * 1024;

        [StructLayout(LayoutKind.Sequential)]
        private struct ByHandleInfo
        {
            public uint FileAttributes;
            public uint CreationTimeLow, CreationTimeHigh;
            public uint LastAccessTimeLow, LastAccessTimeHigh;
            public uint LastWriteTimeLow, LastWriteTimeHigh;
            public uint VolumeSerialNumber;
            public uint FileSizeHigh, FileSizeLow;
            public uint NumberOfLinks;
            public uint FileIndexHigh, FileIndexLow;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sa, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(IntPtr handle, out ByHandleInfo info);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        private static bool IsHardLink(string path)
        {
            IntPtr h = IntPtr.Zero;
            try
            {
                h = CreateFileW(path, 0, 7, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h == IntPtr.Zero || h == new IntPtr(-1)) return false;
                ByHandleInfo info;
                if (!GetFileInformationByHandle(h, out info)) return false;
                return info.NumberOfLinks > 1;
            }
            catch { return false; }
            finally { if (h != IntPtr.Zero && h != new IntPtr(-1)) CloseHandle(h); }
        }

        private static bool SkipDir(string name)
        {
            return name.Equals("WinSxS", StringComparison.OrdinalIgnoreCase)
                || name.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase)
                || name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Recovery", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Config.Msi", StringComparison.OrdinalIgnoreCase)
                || name.Equals("CSC", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Installer", StringComparison.OrdinalIgnoreCase)
                || name.Equals("servicing", StringComparison.OrdinalIgnoreCase);
        }

        public static List<DupGroup> Find(string root, long minSize, Func<bool> cancel, Action<int, int> progress)
        {
            var groups = new List<DupGroup>();
            if (!Directory.Exists(root)) return groups;

            var bySize = new Dictionary<long, List<string>>();
            var stack = new Stack<string>();
            stack.Push(root);
            int seen = 0;

            while (stack.Count > 0)
            {
                if (cancel != null && cancel()) return groups;
                string dir = stack.Pop();
                try
                {
                    foreach (string f in Directory.EnumerateFiles(dir))
                    {
                        if (cancel != null && cancel()) return groups;
                        seen++;
                        if ((seen & 255) == 0 && progress != null) progress(seen, 0);
                        try
                        {
                            var fi = new FileInfo(f);
                            if ((fi.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                            if (fi.Length < minSize) continue;
                            if (Exclusions.IsExcluded(f)) continue;
                            List<string> bucket;
                            if (!bySize.TryGetValue(fi.Length, out bucket))
                            {
                                bucket = new List<string>();
                                bySize[fi.Length] = bucket;
                            }
                            bucket.Add(f);
                        }
                        catch { }
                    }
                }
                catch { }
                try
                {
                    foreach (string d in Directory.EnumerateDirectories(dir))
                    {
                        try
                        {
                            var di = new DirectoryInfo(d);
                            if ((di.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                            if (SkipDir(di.Name)) continue;
                            if (Exclusions.IsExcluded(d)) continue;
                            stack.Push(d);
                        }
                        catch { }
                    }
                }
                catch { }
            }

            int done = 0, candidates = 0;
            foreach (KeyValuePair<long, List<string>> kv in bySize) if (kv.Value.Count > 1) candidates += kv.Value.Count;

            foreach (KeyValuePair<long, List<string>> kv in bySize)
            {
                if (cancel != null && cancel()) return groups;
                if (kv.Value.Count < 2) continue;

                // 二级：头尾快哈希
                var quick = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (string f in kv.Value)
                {
                    if (cancel != null && cancel()) return groups;
                    done++;
                    if ((done & 31) == 0 && progress != null) progress(seen, done * 100 / Math.Max(1, candidates));
                    if (IsHardLink(f)) continue;
                    string h = QuickHash(f);
                    if (h.Length == 0) continue;
                    List<string> b;
                    if (!quick.TryGetValue(h, out b)) { b = new List<string>(); quick[h] = b; }
                    b.Add(f);
                }

                // 三级：全哈希确认
                foreach (KeyValuePair<string, List<string>> q in quick)
                {
                    if (cancel != null && cancel()) return groups;
                    if (q.Value.Count < 2) continue;
                    var full = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    foreach (string f in q.Value)
                    {
                        string h = FullHash(f);
                        if (h.Length == 0) continue;
                        List<string> b;
                        if (!full.TryGetValue(h, out b)) { b = new List<string>(); full[h] = b; }
                        b.Add(f);
                    }
                    foreach (KeyValuePair<string, List<string>> g in full)
                    {
                        if (g.Value.Count < 2) continue;
                        g.Value.Sort(StringComparer.OrdinalIgnoreCase);
                        groups.Add(new DupGroup { Hash = g.Key, Size = kv.Key, Files = g.Value });
                    }
                }
            }
            groups.Sort(delegate(DupGroup a, DupGroup b) { return b.Wasted.CompareTo(a.Wasted); });
            return groups;
        }

        private static string Hex(byte[] data)
        {
            var sb = new StringBuilder(data.Length * 2);
            foreach (byte b in data) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private static string QuickHash(string path)
        {
            try
            {
                var fi = new FileInfo(path);
                int head = (int)Math.Min(Chunk, fi.Length);
                int tail = (int)Math.Min(Chunk, Math.Max(0, fi.Length - head));
                byte[] buf = new byte[head + tail];
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    int n = fs.Read(buf, 0, head);
                    if (n < head) Array.Resize(ref buf, n + tail);
                    if (tail > 0)
                    {
                        fs.Seek(-tail, SeekOrigin.End);
                        int m = fs.Read(buf, buf.Length - tail, tail);
                        if (m < tail) Array.Resize(ref buf, buf.Length - (tail - m));
                    }
                }
                using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(buf));
            }
            catch { return ""; }
        }

        private static string FullHash(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sha = SHA256.Create())
                    return Hex(sha.ComputeHash(fs));
            }
            catch { return ""; }
        }
    }
}
