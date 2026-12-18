using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DiskMate
{
    /// <summary>
    /// 空间分析（工具箱）：空间分布图 / 重复文件 / 无人值守 / 排除规则。
    /// 四项都只在本机跑，不联网、不依赖账号，也不用后端特性开关。
    /// </summary>
    public partial class MainForm
    {
        private Panel pageTools, tabHost;
        private NavItem navTools;
        private FlatButton[] toolTabBtns;
        private Panel[] toolTabs;
        private int toolTab;
        private Label lblToolsHint;

        private volatile bool toolsRunning;
        private volatile bool toolsCancel;

        // tab 0: 空间分布
        private FlatSelect cmbSpaceDrive, cmbSpaceDepth;
        private FlatButton btnSpaceRun;
        private Label lblSpaceHint;
        private SpaceChart spaceChart;
        private List<DirEntry> spaceResults = new List<DirEntry>();
        private readonly List<DriveInfo> toolDrives = new List<DriveInfo>();

        // tab 1: 重复文件
        private FlatSelect cmbDupDrive, cmbDupMin;
        private FlatButton btnDupRun, btnDupDelete;
        private Label lblDupHint, lblDupEmpty;
        private ListView lvDup;
        private List<DupGroup> dupResults = new List<DupGroup>();
        private static readonly long[] DupMins = { 10L << 20, 50L << 20, 100L << 20, 500L << 20 };

        // tab 2: 无人值守
        private FlatButton btnAutoDry, btnAutoCopy, btnAutoScript;
        private Label lblAutoInfo;
        private RichTextBox txtAutoLog;

        // tab 3: 排除规则
        private TextBox txtExclude;
        private FlatButton btnExclSave, btnExclBrowse;
        private Label lblExclInfo;

        internal void BuildToolsPage()
        {
            var bar = new Panel();
            bar.Height = Theme.P(96);
            bar.BackColor = Theme.Bg;
            pageTools.Controls.Add(bar);

            string[] keys = { "tools.tab.space", "tools.tab.dup", "tools.tab.auto", "tools.tab.excl" };
            toolTabBtns = new FlatButton[4];
            for (int i = 0; i < 4; i++)
            {
                var b = new FlatButton();
                b.Kind = BtnKind.Secondary;
                Txt(b, keys[i]);
                b.Size = new Size(Theme.P(148), Theme.P(36));
                b.Location = new Point(Theme.P(i * 154), Theme.P(6));
                int k = i;
                b.Click += delegate { ShowToolTab(k); };
                bar.Controls.Add(b);
                toolTabBtns[i] = b;
            }

            lblToolsHint = new Label();
            lblToolsHint.AutoSize = false;
            lblToolsHint.AutoEllipsis = true;
            lblToolsHint.Font = Theme.Small;
            lblToolsHint.ForeColor = Theme.TextSub;
            lblToolsHint.Location = new Point(Theme.P(2), Theme.P(54));
            lblToolsHint.Size = new Size(Theme.P(600), Theme.P(30));
            Txt(lblToolsHint, "tools.space.idle");
            bar.Controls.Add(lblToolsHint);

            tabHost = new Panel();
            tabHost.BackColor = Theme.Bg;
            pageTools.Controls.Add(tabHost);

            toolTabs = new Panel[4];
            for (int i = 0; i < 4; i++)
            {
                toolTabs[i] = new Panel();
                toolTabs[i].Dock = DockStyle.Fill;
                toolTabs[i].BackColor = Theme.Bg;
                toolTabs[i].Visible = false;
                tabHost.Controls.Add(toolTabs[i]);
            }

            BuildSpaceTab(toolTabs[0]);
            BuildDupTab(toolTabs[1]);
            BuildAutoTab(toolTabs[2]);
            BuildExclTab(toolTabs[3]);

            bar.Resize += delegate { lblToolsHint.Width = Math.Max(Theme.P(160), bar.Width - Theme.P(8) - lblToolsHint.Left); };
            pageTools.Resize += delegate
            {
                bar.SetBounds(0, 0, pageTools.Width, Theme.P(96));
                tabHost.SetBounds(0, Theme.P(96), pageTools.Width, Math.Max(Theme.P(120), pageTools.Height - Theme.P(96)));
            };
            ShowToolTab(0);
        }

        private void ShowToolTab(int i)
        {
            toolTab = Math.Max(0, Math.Min(3, i));
            for (int k = 0; k < 4; k++)
            {
                toolTabs[k].Visible = k == toolTab;
                toolTabBtns[k].Kind = k == toolTab ? BtnKind.Primary : BtnKind.Secondary;
                toolTabBtns[k].Invalidate();
            }
            if (lblToolsHint != null)
            {
                switch (toolTab)
                {
                    case 0: lblToolsHint.Text = I18n.T("tools.space.idle"); break;
                    case 1: lblToolsHint.Text = I18n.T("tools.dup.idle"); break;
                    case 2: lblToolsHint.Text = I18n.T("tools.auto.idle"); break;
                    default: lblToolsHint.Text = I18n.T("tools.excl.idle"); break;
                }
            }
            if (toolTab == 2) RefreshAutoLog();
            if (toolTab == 3) RefreshExclusions();
        }

        /// <summary>盘符下拉：和「大文件」页同一套固定盘列表，默认 C。</summary>
        private void FillToolDrives(FlatSelect cmb)
        {
            if (cmb == null) return;
            int keep = cmb.SelectedIndex;
            toolDrives.Clear();
            var labels = new List<string>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    toolDrives.Add(d);
                    labels.Add(d.Name.Substring(0, 2) + "   " + Theme.Fmt(d.AvailableFreeSpace));
                }
                catch { }
            }
            int def = 0;
            for (int i = 0; i < toolDrives.Count; i++)
                if (toolDrives[i].Name.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) { def = i; break; }
            cmb.SetItems(labels.ToArray(), keep >= 0 ? keep : def);
        }

        private string ToolRoot(FlatSelect cmb)
        {
            int i = cmb == null ? -1 : cmb.SelectedIndex;
            if (i >= 0 && i < toolDrives.Count) return toolDrives[i].RootDirectory.FullName;
            return "C:\\";
        }

        private static Panel MakeToolBar(Panel parent)
        {
            var bar = new Panel();
            bar.Height = Theme.P(52);
            bar.BackColor = Theme.Bg;
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bar.SetBounds(0, 0, Math.Max(Theme.P(200), parent.Width), Theme.P(52));
            parent.Controls.Add(bar);
            return bar;
        }

        private static CardPanel MakeToolCard(Panel parent)
        {
            var card = new CardPanel();
            card.Padding = new Padding(Theme.P(2));
            card.FillColor = Theme.Surface;
            card.BorderColor = Theme.Border;
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            card.SetBounds(0, Theme.P(52), Math.Max(Theme.P(200), parent.Width),
                Math.Max(Theme.P(80), parent.Height - Theme.P(52)));
            parent.Controls.Add(card);
            return card;
        }

        // ------------------------------------------------------------ tab 0: 空间分布
        private void BuildSpaceTab(Panel tab)
        {
            var bar = MakeToolBar(tab);
            cmbSpaceDrive = new FlatSelect();
            cmbSpaceDrive.Size = new Size(Theme.P(150), Theme.P(36));
            cmbSpaceDrive.Location = new Point(0, Theme.P(8));
            FillToolDrives(cmbSpaceDrive);
            bar.Controls.Add(cmbSpaceDrive);

            cmbSpaceDepth = new FlatSelect();
            cmbSpaceDepth.Size = new Size(Theme.P(140), Theme.P(36));
            cmbSpaceDepth.Location = new Point(Theme.P(158), Theme.P(8));
            FillSpaceDepth();
            bar.Controls.Add(cmbSpaceDepth);

            btnSpaceRun = new FlatButton();
            btnSpaceRun.Kind = BtnKind.Primary;
            Txt(btnSpaceRun, "tools.space.run");
            btnSpaceRun.Size = new Size(Theme.P(132), Theme.P(36));
            btnSpaceRun.Location = new Point(Theme.P(306), Theme.P(8));
            btnSpaceRun.Click += delegate { StartSpaceScan(); };
            bar.Controls.Add(btnSpaceRun);

            lblSpaceHint = new Label();
            lblSpaceHint.AutoSize = false;
            lblSpaceHint.AutoEllipsis = true;
            lblSpaceHint.Font = Theme.Small;
            lblSpaceHint.ForeColor = Theme.TextSub;
            lblSpaceHint.Location = new Point(Theme.P(450), Theme.P(8));
            lblSpaceHint.Size = new Size(Theme.P(360), Theme.P(36));
            Txt(lblSpaceHint, "tools.space.idle");
            bar.Controls.Add(lblSpaceHint);
            bar.Resize += delegate { lblSpaceHint.Width = Math.Max(Theme.P(120), bar.Width - lblSpaceHint.Left); };

            var card = MakeToolCard(tab);
            spaceChart = new SpaceChart();
            spaceChart.Dock = DockStyle.Fill;
            card.Controls.Add(spaceChart);
        }

        private void FillSpaceDepth()
        {
            if (cmbSpaceDepth == null) return;
            int keep = cmbSpaceDepth.SelectedIndex;
            cmbSpaceDepth.SetItems(new[]
            {
                I18n.T("tools.space.d1"), I18n.T("tools.space.d2"), I18n.T("tools.space.d3")
            }, keep >= 0 ? keep : 1);
        }

        private void StartSpaceScan()
        {
            if (toolsRunning) { toolsCancel = true; return; }
            if (!RequireLoginSilent()) return;
            toolsRunning = true;
            toolsCancel = false;
            btnSpaceRun.Enabled = false;
            lblSpaceHint.Text = I18n.T("tools.running");
            string root = ToolRoot(cmbSpaceDrive);
            int depth = Math.Max(1, Math.Min(3, (cmbSpaceDepth == null ? 1 : cmbSpaceDepth.SelectedIndex) + 1));

            Task.Factory.StartNew(delegate
            {
                List<DirEntry> res = SpaceScanner.Analyze(root, depth,
                    delegate { return toolsCancel; },
                    delegate(long files, int dirs)
                    {
                        Ui(delegate { lblSpaceHint.Text = I18n.F("tools.progress", files, dirs); });
                    });
                Ui(delegate
                {
                    spaceResults = res;
                    spaceChart.SetItems(res);
                    long sum = 0;
                    foreach (DirEntry d in res) if (d.Path.Length <= root.TrimEnd('\\').Length + 2) sum += d.Size;
                    lblSpaceHint.Text = res.Count == 0 ? I18n.T("tools.space.none") : I18n.F("tools.space.done", res.Count);
                    btnSpaceRun.Enabled = true;
                    toolsRunning = false;
                    toolsCancel = false;
                    Log("空间分布分析：" + res.Count + " 个目录，" + root);
                });
            }, TaskCreationOptions.LongRunning);
        }

        // ------------------------------------------------------------ tab 1: 重复文件
        private void BuildDupTab(Panel tab)
        {
            var bar = MakeToolBar(tab);
            cmbDupDrive = new FlatSelect();
            cmbDupDrive.Size = new Size(Theme.P(150), Theme.P(36));
            cmbDupDrive.Location = new Point(0, Theme.P(8));
            FillToolDrives(cmbDupDrive);
            bar.Controls.Add(cmbDupDrive);

            cmbDupMin = new FlatSelect();
            cmbDupMin.Size = new Size(Theme.P(130), Theme.P(36));
            cmbDupMin.Location = new Point(Theme.P(158), Theme.P(8));
            FillDupMins();
            bar.Controls.Add(cmbDupMin);

            btnDupRun = new FlatButton();
            btnDupRun.Kind = BtnKind.Primary;
            Txt(btnDupRun, "tools.dup.run");
            btnDupRun.Size = new Size(Theme.P(132), Theme.P(36));
            btnDupRun.Location = new Point(Theme.P(296), Theme.P(8));
            btnDupRun.Click += delegate { StartDupScan(); };
            bar.Controls.Add(btnDupRun);

            btnDupDelete = new FlatButton();
            btnDupDelete.Kind = BtnKind.Danger;
            Txt(btnDupDelete, "tools.dup.delete");
            btnDupDelete.Size = new Size(Theme.P(132), Theme.P(36));
            btnDupDelete.Location = new Point(Theme.P(436), Theme.P(8));
            btnDupDelete.Enabled = false;
            btnDupDelete.Click += delegate { DeleteDupSelected(); };
            bar.Controls.Add(btnDupDelete);

            lblDupHint = new Label();
            lblDupHint.AutoSize = false;
            lblDupHint.AutoEllipsis = true;
            lblDupHint.Font = Theme.Small;
            lblDupHint.ForeColor = Theme.TextSub;
            lblDupHint.Location = new Point(Theme.P(578), Theme.P(8));
            lblDupHint.Size = new Size(Theme.P(240), Theme.P(36));
            Txt(lblDupHint, "tools.dup.idle");
            bar.Controls.Add(lblDupHint);
            bar.Resize += delegate
            {
                btnDupDelete.Location = new Point(bar.Width - btnDupDelete.Width, Theme.P(8));
                lblDupHint.Width = Math.Max(Theme.P(100), btnDupDelete.Left - lblDupHint.Left - Theme.P(8));
            };

            var card = MakeToolCard(tab);
            lvDup = new ListView();
            lvDup.Dock = DockStyle.Fill;
            lvDup.View = View.Details;
            lvDup.FullRowSelect = true;
            lvDup.CheckBoxes = true;
            lvDup.BorderStyle = BorderStyle.None;
            lvDup.Font = Theme.Base;
            lvDup.BackColor = Theme.Surface;
            var imgs = new ImageList();
            imgs.ImageSize = new Size(1, Theme.P(28));
            imgs.ColorDepth = ColorDepth.Depth32Bit;
            lvDup.SmallImageList = imgs;
            lvDup.Columns.Add(I18n.T("tools.dup.colsize"), Theme.P(100), HorizontalAlignment.Right);
            lvDup.Columns.Add(I18n.T("tools.dup.colgroup"), Theme.P(96), HorizontalAlignment.Left);
            lvDup.Columns.Add(I18n.T("tools.dup.colpath"), Theme.P(460), HorizontalAlignment.Left);
            lvDup.ItemCheck += delegate { BeginInvoke((MethodInvoker)UpdateDupButtons); };
            lvDup.DoubleClick += delegate
            {
                if (lvDup.SelectedItems.Count == 0) return;
                string p = lvDup.SelectedItems[0].SubItems[2].Text;
                try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + p + "\""); }
                catch { }
            };
            card.Controls.Add(lvDup);
            ListViewFit.Attach(lvDup, 2, 20);

            lblDupEmpty = new Label();
            lblDupEmpty.AutoSize = false;
            lblDupEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblDupEmpty.ForeColor = Theme.TextFaint;
            lblDupEmpty.BackColor = Theme.Surface;
            Txt(lblDupEmpty, "tools.dup.idle");
            card.Controls.Add(lblDupEmpty);
            lblDupEmpty.BringToFront();
            card.Resize += delegate
            {
                lblDupEmpty.Bounds = new Rectangle(Theme.P(16), card.Height / 2 - Theme.P(28),
                    Math.Max(Theme.P(80), card.Width - Theme.P(32)), Theme.P(56));
            };
        }

        private void FillDupMins()
        {
            if (cmbDupMin == null) return;
            int keep = cmbDupMin.SelectedIndex;
            cmbDupMin.SetItems(new[] { "10 MB", "50 MB", "100 MB", "500 MB" }, keep >= 0 ? keep : 0);
        }

        private void StartDupScan()
        {
            if (toolsRunning) { toolsCancel = true; return; }
            if (!RequireLoginSilent()) return;
            toolsRunning = true;
            toolsCancel = false;
            btnDupRun.Enabled = false;
            btnDupDelete.Enabled = false;
            lvDup.Items.Clear();
            lblDupEmpty.Visible = false;
            lblDupHint.Text = I18n.T("tools.running");
            string root = ToolRoot(cmbDupDrive);
            int mi = cmbDupMin == null ? 0 : cmbDupMin.SelectedIndex;
            long min = DupMins[Math.Max(0, Math.Min(DupMins.Length - 1, mi))];

            Task.Factory.StartNew(delegate
            {
                List<DupGroup> res = DupScanner.Find(root, min,
                    delegate { return toolsCancel; },
                    delegate(int files, int pct)
                    {
                        Ui(delegate { lblDupHint.Text = I18n.F("tools.progress", files, pct); });
                    });
                Ui(delegate
                {
                    dupResults = res;
                    FillDupRows(res);
                    long wasted = 0;
                    foreach (DupGroup g in res) wasted += g.Wasted;
                    lblDupHint.Text = res.Count == 0
                        ? I18n.T("tools.dup.none")
                        : I18n.F("tools.dup.done", res.Count, Theme.Fmt(wasted));
                    btnDupRun.Enabled = true;
                    toolsRunning = false;
                    toolsCancel = false;
                    UpdateDupButtons();
                    Log("重复文件查找：" + res.Count + " 组，可省 " + Theme.Fmt(wasted));
                });
            }, TaskCreationOptions.LongRunning);
        }

        private void FillDupRows(List<DupGroup> groups)
        {
            lvDup.BeginUpdate();
            lvDup.Items.Clear();
            int n = 0;
            foreach (DupGroup g in groups)
            {
                string tag = g.Hash.Length >= 8 ? g.Hash.Substring(0, 8) : g.Hash;
                for (int i = 0; i < g.Files.Count; i++)
                {
                    if (lvDup.Items.Count >= 2000) break;
                    var it = new ListViewItem(new[] { Theme.Fmt(g.Size), tag, g.Files[i] });
                    it.Tag = g.Files[i];
                    it.Checked = i > 0;   // 每组保留第一个，其余副本默认勾选
                    lvDup.Items.Add(it);
                }
                n++;
                if (lvDup.Items.Count >= 2000) break;
            }
            lvDup.EndUpdate();
            if (lblDupEmpty != null) lblDupEmpty.Visible = lvDup.Items.Count == 0;
        }

        private void UpdateDupButtons()
        {
            if (btnDupDelete != null && lvDup != null)
                btnDupDelete.Enabled = !toolsRunning && lvDup.CheckedItems.Count > 0;
        }

        private void DeleteDupSelected()
        {
            var paths = new List<string>();
            long total = 0;
            foreach (ListViewItem it in lvDup.CheckedItems)
            {
                string p = it.Tag as string;
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    var fi = new FileInfo(p);
                    if (!fi.Exists) continue;
                    total += fi.Length;
                    paths.Add(p);
                }
                catch { }
            }
            if (paths.Count == 0) return;
            if (!MessageDialog.Ask(this, I18n.T("tools.dup.delTitle"),
                    I18n.F("tools.dup.delAsk", paths.Count, Theme.Fmt(total)),
                    I18n.T("tools.dup.delOk"), true)) return;
            var log = new StringBuilder();
            int gone = Engine.RecycleFiles(paths, log);
            if (log.Length > 0) Log(log.ToString().TrimEnd());
            Log("重复文件清理：移入回收站 " + gone + " / " + paths.Count + " 个");
            var remove = new List<ListViewItem>();
            foreach (ListViewItem it in lvDup.CheckedItems) remove.Add(it);
            lvDup.BeginUpdate();
            foreach (ListViewItem it in remove) lvDup.Items.Remove(it);
            lvDup.EndUpdate();
            if (lblDupEmpty != null) lblDupEmpty.Visible = lvDup.Items.Count == 0;
            ShowBanner(BannerKind.Success, I18n.F("tools.dup.deleted", gone), 6);
            UpdateDupButtons();
        }

        // ------------------------------------------------------------ tab 2: 无人值守
        private void BuildAutoTab(Panel tab)
        {
            var bar = MakeToolBar(tab);
            btnAutoDry = new FlatButton();
            btnAutoDry.Kind = BtnKind.Primary;
            Txt(btnAutoDry, "tools.auto.dry");
            btnAutoDry.Size = new Size(Theme.P(160), Theme.P(36));
            btnAutoDry.Location = new Point(0, Theme.P(8));
            btnAutoDry.Click += delegate { RunAutoDry(); };
            bar.Controls.Add(btnAutoDry);

            btnAutoCopy = new FlatButton();
            btnAutoCopy.Kind = BtnKind.Secondary;
            Txt(btnAutoCopy, "tools.auto.copy");
            btnAutoCopy.Size = new Size(Theme.P(160), Theme.P(36));
            btnAutoCopy.Location = new Point(Theme.P(168), Theme.P(8));
            btnAutoCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(AutoClean.TaskCommand());
                    ShowBanner(BannerKind.Success, I18n.T("tools.auto.copied"), 5);
                }
                catch { }
            };
            bar.Controls.Add(btnAutoCopy);

            btnAutoScript = new FlatButton();
            btnAutoScript.Kind = BtnKind.Secondary;
            Txt(btnAutoScript, "tools.auto.script");
            btnAutoScript.Size = new Size(Theme.P(180), Theme.P(36));
            btnAutoScript.Location = new Point(Theme.P(336), Theme.P(8));
            btnAutoScript.Click += delegate
            {
                string p = AutoClean.WriteTaskScript();
                if (p.Length == 0) ShowBanner(BannerKind.Warn, I18n.T("tools.auto.scriptFail"), 5);
                else
                {
                    ShowBanner(BannerKind.Success, p, 10);
                    Log("任务计划脚本：" + p);
                }
            };
            bar.Controls.Add(btnAutoScript);

            var card = MakeToolCard(tab);
            txtAutoLog = new RichTextBox();
            txtAutoLog.Dock = DockStyle.Fill;
            txtAutoLog.ReadOnly = true;
            txtAutoLog.BorderStyle = BorderStyle.None;
            txtAutoLog.Font = Theme.Mono;
            txtAutoLog.BackColor = Theme.Surface;
            txtAutoLog.ForeColor = Theme.Text;
            card.Controls.Add(txtAutoLog);

            lblAutoInfo = new Label();
            lblAutoInfo.AutoSize = false;
            lblAutoInfo.Font = Theme.Small;
            lblAutoInfo.ForeColor = Theme.TextSub;
            lblAutoInfo.Height = Theme.P(72);
            lblAutoInfo.Dock = DockStyle.Top;
            Txt(lblAutoInfo, "tools.auto.info");
            card.Controls.Add(lblAutoInfo);
        }

        private void RunAutoDry()
        {
            if (toolsRunning) return;
            toolsRunning = true;
            btnAutoDry.Enabled = false;
            lblToolsHint.Text = I18n.T("tools.running");
            Task.Factory.StartNew(delegate
            {
                string text = AutoClean.Run("dry");
                Ui(delegate
                {
                    txtAutoLog.Text = text;
                    lblToolsHint.Text = I18n.T("tools.auto.dryDone");
                    btnAutoDry.Enabled = true;
                    toolsRunning = false;
                    Log("无人值守试运行完成（未删除任何文件）");
                });
            }, TaskCreationOptions.LongRunning);
        }

        private void RefreshAutoLog()
        {
            if (txtAutoLog == null) return;
            string s = AutoClean.LastLog(40);
            txtAutoLog.Text = s.Length == 0 ? I18n.T("tools.auto.nolog") : s;
        }

        // ------------------------------------------------------------ tab 3: 排除规则
        private void BuildExclTab(Panel tab)
        {
            var bar = MakeToolBar(tab);
            btnExclBrowse = new FlatButton();
            btnExclBrowse.Kind = BtnKind.Secondary;
            Txt(btnExclBrowse, "tools.excl.browse");
            btnExclBrowse.Size = new Size(Theme.P(160), Theme.P(36));
            btnExclBrowse.Location = new Point(0, Theme.P(8));
            btnExclBrowse.Click += delegate { BrowseExclusion(); };
            bar.Controls.Add(btnExclBrowse);

            btnExclSave = new FlatButton();
            btnExclSave.Kind = BtnKind.Primary;
            Txt(btnExclSave, "tools.excl.save");
            btnExclSave.Size = new Size(Theme.P(132), Theme.P(36));
            btnExclSave.Location = new Point(Theme.P(168), Theme.P(8));
            btnExclSave.Click += delegate { SaveExclusions(); };
            bar.Controls.Add(btnExclSave);

            lblExclInfo = new Label();
            lblExclInfo.AutoSize = false;
            lblExclInfo.AutoEllipsis = true;
            lblExclInfo.Font = Theme.Small;
            lblExclInfo.ForeColor = Theme.TextSub;
            lblExclInfo.Location = new Point(Theme.P(312), Theme.P(8));
            lblExclInfo.Size = new Size(Theme.P(400), Theme.P(36));
            Txt(lblExclInfo, "tools.excl.idle");
            bar.Controls.Add(lblExclInfo);
            bar.Resize += delegate { lblExclInfo.Width = Math.Max(Theme.P(120), bar.Width - lblExclInfo.Left); };

            var card = MakeToolCard(tab);
            txtExclude = new TextBox();
            txtExclude.Multiline = true;
            txtExclude.ScrollBars = ScrollBars.Vertical;
            txtExclude.Dock = DockStyle.Fill;
            txtExclude.Font = Theme.Mono;
            txtExclude.BackColor = Theme.Surface;
            txtExclude.ForeColor = Theme.Text;
            txtExclude.BorderStyle = BorderStyle.None;
            card.Controls.Add(txtExclude);
        }

        private void RefreshExclusions()
        {
            if (txtExclude == null) return;
            string[] paths = Exclusions.Load();
            txtExclude.Text = Exclusions.ToText(paths);
            if (lblExclInfo != null) lblExclInfo.Text = I18n.F("tools.excl.count", paths.Length);
        }

        private void BrowseExclusion()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = I18n.T("tools.excl.pick");
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string t = txtExclude.Text.TrimEnd();
                if (t.Length > 0) t += Environment.NewLine;
                txtExclude.Text = t + d.SelectedPath + Environment.NewLine;
            }
        }

        private void SaveExclusions()
        {
            string[] paths = Exclusions.Parse(txtExclude.Text);
            Exclusions.Save(paths);
            lblExclInfo.Text = I18n.F("tools.excl.count", paths.Length);
            ShowBanner(BannerKind.Success, I18n.T("tools.excl.saved"), 5);
            Log("排除规则已保存，共 " + paths.Length + " 条");
        }

        /// <summary>工具箱是纯本地分析，不要求登录；只在特性开关明确禁用时提示。</summary>
        private bool RequireLoginSilent()
        {
            return true;
        }

        internal void RetextTools()
        {
            if (pageTools == null) return;
            ApplyTags(pageTools);
            FillSpaceDepth();
            if (cmbSpaceDrive != null) FillToolDrives(cmbSpaceDrive);
            if (cmbDupDrive != null) FillToolDrives(cmbDupDrive);
            FillDupMins();
            if (lvDup != null && lvDup.Columns.Count >= 3)
            {
                lvDup.Columns[0].Text = I18n.T("tools.dup.colsize");
                lvDup.Columns[1].Text = I18n.T("tools.dup.colgroup");
                lvDup.Columns[2].Text = I18n.T("tools.dup.colpath");
            }
            if (lblDupEmpty != null && lblDupEmpty.Visible) lblDupEmpty.Text = I18n.T("tools.dup.idle");
            if (lblSpaceHint != null && spaceResults.Count == 0) lblSpaceHint.Text = I18n.T("tools.space.idle");
            if (lblDupHint != null && dupResults.Count == 0) lblDupHint.Text = I18n.T("tools.dup.idle");
            if (toolTab == 2) RefreshAutoLog();
            if (toolTab == 3) RefreshExclusions();
            if (lblToolsHint != null) ShowToolTab(toolTab);
        }
    }
}
