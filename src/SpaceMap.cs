using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DiskMate
{
    internal class DirEntry
    {
        public string Path;
        public long Size;
        public long Files;
    }

    /// <summary>
    /// 空间分布：一次后序遍历算出每个目录的子树大小，再取指定深度的目录排行。
    /// 与大文件页不同，这里不跳过 C:\Windows（只读、权限异常直接吞掉），
    /// 这样 C 盘构成才完整；reparse point 一律不跟进，避免重复计数和循环。
    /// </summary>
    internal static class SpaceScanner
    {
        public static List<DirEntry> Analyze(string root, int maxLevel, Func<bool> cancel, Action<long, int> progress)
        {
            var acc = new List<DirEntry>();
            long files = 0;
            if (!Directory.Exists(root)) return acc;
            try { Walk(root, 0, maxLevel, acc, cancel, progress, ref files); }
            catch { }
            acc.Sort(delegate(DirEntry a, DirEntry b) { return b.Size.CompareTo(a.Size); });
            return acc;
        }

        private static long Walk(string dir, int level, int maxLevel, List<DirEntry> acc,
                                 Func<bool> cancel, Action<long, int> progress, ref long files)
        {
            if (cancel != null && cancel()) return 0;
            long sum = 0;
            try
            {
                foreach (string f in Directory.EnumerateFiles(dir))
                {
                    try { sum += new FileInfo(f).Length; } catch { }
                    files++;
                    if ((files & 511) == 0)
                    {
                        if (cancel != null && cancel()) return sum;
                        if (progress != null) progress(files, acc.Count);
                    }
                }
            }
            catch { }

            try
            {
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    if (cancel != null && cancel()) break;
                    try
                    {
                        var di = new DirectoryInfo(d);
                        if ((di.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        if (Exclusions.IsExcluded(d)) continue;
                        sum += Walk(d, level + 1, maxLevel, acc, cancel, progress, ref files);
                    }
                    catch { }
                }
            }
            catch { }

            if (level > 0 && level <= maxLevel && sum > 0)
                acc.Add(new DirEntry { Path = dir, Size = sum, Files = files });
            return sum;
        }
    }

    /// <summary>目录大小排行：横向条形图，支持滚动、单击条目在资源管理器打开。</summary>
    internal class SpaceChart : ScrollableControl
    {
        private List<DirEntry> items = new List<DirEntry>();
        private int hover = -1;
        private int selected = -1;

        public SpaceChart()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = Theme.Surface;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                int n = IndexAt(e.Y);
                if (n != hover) { hover = n; Invalidate(); }
            };
            MouseLeave += delegate { hover = -1; Invalidate(); };
            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int i = IndexAt(e.Y);
                selected = i;
                Invalidate();
                // 单击即进入该目录；双击的第二次按下（Clicks>=2）不再重复打开
                if (i >= 0 && e.Clicks == 1) Open(i);
            };
        }

        public void SetItems(List<DirEntry> list)
        {
            items = list ?? new List<DirEntry>();
            hover = -1; selected = -1;
            AutoScrollPosition = new Point(0, 0);
            UpdateScrollSize();
            Invalidate();
        }

        public string SelectedPath
        {
            get
            {
                int i = selected >= 0 ? selected : hover;
                return (i >= 0 && i < items.Count) ? items[i].Path : "";
            }
        }

        private int RowHeight() { return Theme.P(32); }

        /// <summary>内容高度交给父级滚动逻辑：只在超过可视高度时才出现竖滚动条。</summary>
        private void UpdateScrollSize()
        {
            AutoScrollMinSize = new Size(0, RowHeight() * items.Count);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollSize();
            Invalidate();
        }

        /// <summary>客户区 y -> 内容行号（扣掉当前滚动偏移）。</summary>
        private int IndexAt(int y)
        {
            int h = RowHeight();
            int cy = y - AutoScrollPosition.Y;
            int i = cy / Math.Max(1, h);
            return (i >= 0 && i < items.Count) ? i : -1;
        }

        private void Open(int i)
        {
            if (i < 0 || i >= items.Count) return;
            string p = items[i].Path;
            if (p.Length == 0) return;
            try { System.Diagnostics.Process.Start("explorer.exe", "\"" + p + "\""); }
            catch { }
        }

        private void ScrollToSelection()
        {
            if (selected < 0) return;
            int h = RowHeight();
            int off = -AutoScrollPosition.Y;
            int top = selected * h;
            int view = ClientSize.Height;
            if (top < off) off = top;
            else if (top + h > off + view) off = top + h - view;
            AutoScrollPosition = new Point(0, Math.Max(0, off));
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (items.Count == 0) return;
            int last = items.Count - 1;
            switch (e.KeyCode)
            {
                case Keys.Down: selected = Math.Min(last, selected + 1); break;
                case Keys.Up: selected = Math.Max(0, selected - 1); break;
                case Keys.Home: selected = 0; break;
                case Keys.End: selected = last; break;
                case Keys.PageDown: selected = Math.Min(last, selected + Math.Max(1, ClientSize.Height / RowHeight() - 1)); break;
                case Keys.PageUp: selected = Math.Max(0, selected - Math.Max(1, ClientSize.Height / RowHeight() - 1)); break;
                case Keys.Enter: if (selected >= 0) Open(selected); return;
                default: return;
            }
            e.Handled = true;
            ScrollToSelection();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Surface);
            int w = ClientSize.Width;
            int h = RowHeight();
            if (items.Count == 0)
            {
                TextRenderer.DrawText(g, I18n.T("tools.space.empty"), Theme.Base,
                    new Rectangle(0, 0, w, ClientSize.Height), Theme.TextFaint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }
            long max = items[0].Size;
            if (max <= 0) max = 1;
            int labelW = Math.Min(Theme.P(250), w / 3);
            int barX = labelW + Theme.P(10);
            int barW = Math.Max(Theme.P(20), w - barX - Theme.P(96));
            int off = -AutoScrollPosition.Y;
            // 每次重建整个可见区，只画屏幕上看得见的行（目录再多也只画十几行）
            int first = Math.Max(0, off / h);
            int last = Math.Min(items.Count, (off + ClientSize.Height) / h + 1);

            using (var soft = new SolidBrush(Theme.SurfaceAlt))
            using (var sel = new SolidBrush(Theme.PrimarySoft))
            using (var line = new Pen(Theme.Border))
            using (var c1 = new SolidBrush(Theme.Primary))
            using (var c2 = new SolidBrush(Color.FromArgb(110, 150, 248)))
            using (var c3 = new SolidBrush(Color.FromArgb(170, 197, 250)))
            for (int i = first; i < last; i++)
            {
                DirEntry d = items[i];
                int y = i * h - off;
                var row = new Rectangle(0, y, w, h);
                if (i == selected) g.FillRectangle(sel, row);
                else if (i == hover) g.FillRectangle(soft, row);

                SolidBrush c = i < 3 ? c1 : (i < 8 ? c2 : c3);
                int fill = (int)(barW * ((double)d.Size / max));
                if (fill < Theme.P(3)) fill = Theme.P(3);
                g.FillRectangle(soft, new Rectangle(barX, y + Theme.P(7), barW, h - Theme.P(14)));
                g.FillRectangle(c, new Rectangle(barX, y + Theme.P(7), fill, h - Theme.P(14)));

                string name = d.Path;
                if (name.Length > 40) name = "..." + name.Substring(name.Length - 37);
                TextRenderer.DrawText(g, name, Theme.Small,
                    new Rectangle(Theme.P(4), y, labelW - Theme.P(8), h), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, Theme.Fmt(d.Size), Theme.SmallBold,
                    new Rectangle(barX + barW + Theme.P(6), y, Theme.P(88), h), Theme.TextSub,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);
                g.DrawLine(line, 0, y + h - 1, w, y + h - 1);
            }
        }
    }
}
