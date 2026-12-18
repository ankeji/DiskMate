using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DiskMate
{
    /// <summary>
    /// 极简多语言表。查找顺序：当前语言 → 英文 → 简体中文 → key 本身。
    /// 数据来自 I18n / LangMore / LangMore2 三个文件的 "key|value" 文本块。
    /// </summary>
    internal static class I18n
    {
        public static string Lang = "zh-CN";

        /// <summary>
        /// 命令行强制语言（--lang=xx-XX），只用于截图与自测，真实用户不会走到这里。
        /// </summary>
        public static string Forced = null;

        /// <summary>给命令行探针用：立刻生效，且让 LoadSaved 不要覆盖它。</summary>
        public static void ForceLang(string code)
        {
            Forced = code;
            if (!string.IsNullOrEmpty(code) && Array.IndexOf(order, code) >= 0) Lang = code;
        }

        public static event EventHandler Changed;

        private static Dictionary<string, Dictionary<string, string>> data;
        private static readonly string[] order = { "zh-CN", "zh-TW", "en-US", "ja-JP", "ko-KR", "de-DE", "fr-FR", "es-ES", "pt-BR", "ru-RU" };

        public static string[] Codes { get { return order; } }

        public static string NativeName(string code)
        {
            switch (code)
            {
                case "zh-CN": return "简体中文";
                case "zh-TW": return "繁體中文";
                case "en-US": return "English";
                case "ja-JP": return "日本語";
                case "ko-KR": return "한국어";
                case "de-DE": return "Deutsch";
                case "fr-FR": return "Français";
                case "es-ES": return "Español";
                case "pt-BR": return "Português";
                case "ru-RU": return "Русский";
            }
            return code;
        }

        public static string ShortName(string code)
        {
            int i = code.IndexOf('-');
            return i > 0 ? code.Substring(0, i).ToUpperInvariant() : code.ToUpperInvariant();
        }

        private static void Ensure()
        {
            if (data != null) return;
            data = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            Add("zh-CN", ZhCn);
            Add("zh-TW", ZhTw);
            Add("en-US", En);
            LangData.LoadMore(data, Add);
            AddCommon();
            AddUpdate();
            AddDonate();
            AddWechat();
            AddDrive();
            AddAnnounce();
        }

        /// <summary>向已有语言表里追加键（Add 是整表覆盖，这里不能复用）</summary>
        private static void MergeAdd(string code, string blob)
        {
            Dictionary<string, string> d;
            if (!data.TryGetValue(code, out d))
            {
                d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                data[code] = d;
            }
            foreach (string raw in blob.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int i = line.IndexOf('|');
                if (i <= 0) continue;
                d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
        }

        /// <summary>公告弹窗（其它语言回落到英文）</summary>
        private static void AddAnnounce()
        {
            MergeAdd("zh-CN",
                "announce.gotit|我已知晓\n" +
                "announce.level.info|公告\n" +
                "announce.level.warn|提醒\n" +
                "announce.level.important|重要\n" +
                "big.delete|删除选中\n" +
                "big.delNone|先在列表里勾选要删除的文件\n" +
                "big.delTitle|删除文件\n" +
                "big.delAsk|将把 {0} 个文件（共 {1}）移到回收站，之后还能从回收站还原。确定继续？\n" +
                "big.delOk|移到回收站\n" +
                "big.delDone|已删除 {0} 个文件，释放 {1}\n" +
                "big.noneAfterDel|列表已清空，可以换个盘再扫");
            MergeAdd("zh-TW",
                "announce.gotit|我已知曉\n" +
                "announce.level.info|公告\n" +
                "announce.level.warn|提醒\n" +
                "announce.level.important|重要\n" +
                "big.delete|刪除選取\n" +
                "big.delNone|先在清單裡勾選要刪除的檔案\n" +
                "big.delTitle|刪除檔案\n" +
                "big.delAsk|將把 {0} 個檔案（共 {1}）移到資源回收筒，之後還能還原。確定繼續？\n" +
                "big.delOk|移到回收筒\n" +
                "big.delDone|已刪除 {0} 個檔案，釋放 {1}\n" +
                "big.noneAfterDel|清單已清空，可以換個磁碟再掃");
            MergeAdd("en-US",
                "announce.gotit|Got it\n" +
                "announce.level.info|Notice\n" +
                "announce.level.warn|Heads-up\n" +
                "announce.level.important|Important\n" +
                "big.delete|Delete selected\n" +
                "big.delNone|Tick the files you want to delete first\n" +
                "big.delTitle|Delete files\n" +
                "big.delAsk|{0} file(s) ({1} in total) will be moved to the Recycle Bin and can still be restored. Continue?\n" +
                "big.delOk|Move to Recycle Bin\n" +
                "big.delDone|Deleted {0} file(s), freed {1}\n" +
                "big.noneAfterDel|List is empty — pick another drive to scan");
        }

        /// <summary>侧边栏磁盘占用条词条。</summary>
        private static void AddDrive()
        {
            string[,] rows =
            {
                { "zh-CN", "drive.free", "{0} 可用" },
                { "zh-CN", "drive.total", "总容量 {0}" },
                { "zh-CN", "drive.none", "{0}: 不可用" },

                { "zh-TW", "drive.free", "{0} 可用" },
                { "zh-TW", "drive.total", "總容量 {0}" },
                { "zh-TW", "drive.none", "{0}: 不可用" },

                { "en-US", "drive.free", "{0} free" },
                { "en-US", "drive.total", "Total {0}" },
                { "en-US", "drive.none", "{0}: unavailable" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Dictionary<string, string> d;
                if (!data.TryGetValue(rows[i, 0], out d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    data[rows[i, 0]] = d;
                }
                d[rows[i, 1]] = rows[i, 2];
            }
        }
        /// <summary>赞助弹窗词条（其余语言回退英文）。</summary>
        private static void AddDonate()
        {
            string[,] rows =
            {
                { "zh-CN", "donate.btn", "捐赠支持" },
                { "zh-CN", "donate.title", "支持 DiskMate" },
                { "zh-CN", "donate.sub", "DiskMate 一直免费、无广告、不收集任何数据。如果它帮你腾出了空间，可以请作者喝杯咖啡。" },
                { "zh-CN", "donate.alipay", "支付宝" },
                { "zh-CN", "donate.weixin", "微信" },
                { "zh-CN", "donate.scanHint", "扫码即可，金额随意；点图片可放大，关闭本窗口不影响使用" },
                { "zh-CN", "donate.kofi", "海外 · 用 Ko-fi" },
                { "zh-CN", "donate.kofiHint", "中国大陆以外可用 Ko-fi 赞助：" },
                { "zh-CN", "donate.close", "关闭" },
                { "zh-CN", "donate.done", "我已捐赠" },
                { "zh-CN", "contact.btn", "问题反馈" },
                { "zh-CN", "contact.title", "问题反馈" },
                { "zh-CN", "contact.sub", "扫码添加作者微信，问题反馈、功能建议都可以直接说。" },
                { "zh-CN", "contact.hint", "点图片可放大，用微信「扫一扫」识别" },
                { "zh-CN", "contact.close", "关闭" },

                { "zh-CN", "nav.feedback", "问题反馈" },
                { "zh-CN", "page.feedback.sub", "大家的反馈和处理进度都在这里，也可以直接提交新问题" },
                { "zh-CN", "fb.new", "写反馈" },
                { "zh-CN", "fb.refresh", "刷新" },
                { "zh-CN", "fb.status.all", "全部状态" },
                { "zh-CN", "fb.status.open", "待处理" },
                { "zh-CN", "fb.status.processing", "处理中" },
                { "zh-CN", "fb.status.resolved", "已解决" },
                { "zh-CN", "fb.col.status", "状态" },
                { "zh-CN", "fb.col.title", "标题" },
                { "zh-CN", "fb.col.author", "提交人" },
                { "zh-CN", "fb.col.time", "提交时间" },
                { "zh-CN", "fb.idle", "点「刷新」加载最新反馈" },
                { "zh-CN", "fb.loading", "正在加载反馈…" },
                { "zh-CN", "fb.loadFail", "加载失败，检查网络后重试" },
                { "zh-CN", "fb.count", "共 {0} 条反馈，点一行查看详情" },
                { "zh-CN", "fb.empty", "还没有人反馈，点「写反馈」说两句" },
                { "zh-CN", "fb.mine", "我" },
                { "zh-CN", "fb.detail.hint", "选中上面的反馈，这里显示详细内容和官方回复" },
                { "zh-CN", "fb.reply", "官方回复" },
                { "zh-CN", "fb.submitted", "已提交，感谢反馈" },
                { "zh-CN", "fbd.title", "写反馈" },
                { "zh-CN", "fbd.sub", "标题 50 字以内，内容 500 字以内；提交后处理进度会显示在列表里" },
                { "zh-CN", "fbd.label.title", "标题" },
                { "zh-CN", "fbd.label.content", "详细描述" },
                { "zh-CN", "fbd.cancel", "取消" },
                { "zh-CN", "fbd.submit", "提交" },
                { "zh-CN", "fbd.sending", "提交中…" },
                { "zh-CN", "fbd.needTitle", "请填写标题" },
                { "zh-CN", "fbd.needContent", "请填写反馈内容" },
                { "zh-CN", "fbd.failed", "提交失败，稍后再试" },

                { "zh-TW", "donate.btn", "捐贈支持" },
                { "zh-TW", "donate.title", "支持 DiskMate" },
                { "zh-TW", "donate.sub", "DiskMate 一直免費、無廣告、不收集任何資料。如果它幫你騰出了空間，可以請作者喝杯咖啡。" },
                { "zh-TW", "donate.alipay", "支付寶" },
                { "zh-TW", "donate.weixin", "微信" },
                { "zh-TW", "donate.scanHint", "掃碼即可，金額隨意；點圖片可放大，關閉本視窗不影響使用" },
                { "zh-TW", "donate.kofi", "海外 · 用 Ko-fi" },
                { "zh-TW", "donate.kofiHint", "中國大陸以外可用 Ko-fi 贊助：" },
                { "zh-TW", "donate.close", "關閉" },
                { "zh-TW", "donate.done", "我已捐贈" },
                { "zh-TW", "contact.btn", "問題回報" },
                { "zh-TW", "contact.title", "問題回報" },
                { "zh-TW", "contact.sub", "掃碼加入作者微信，問題回報、功能建議都可以直接說。" },
                { "zh-TW", "contact.hint", "點圖片可放大，用微信「掃一掃」辨識" },
                { "zh-TW", "contact.close", "關閉" },

                { "zh-TW", "nav.feedback", "問題回報" },
                { "zh-TW", "page.feedback.sub", "大家的回報與處理進度都在這裡，也可以直接提出新問題" },
                { "zh-TW", "fb.new", "寫回報" },
                { "zh-TW", "fb.refresh", "重新整理" },
                { "zh-TW", "fb.status.all", "全部狀態" },
                { "zh-TW", "fb.status.open", "待處理" },
                { "zh-TW", "fb.status.processing", "處理中" },
                { "zh-TW", "fb.status.resolved", "已解決" },
                { "zh-TW", "fb.col.status", "狀態" },
                { "zh-TW", "fb.col.title", "標題" },
                { "zh-TW", "fb.col.author", "回報人" },
                { "zh-TW", "fb.col.time", "回報時間" },
                { "zh-TW", "fb.idle", "點「重新整理」載入最新回報" },
                { "zh-TW", "fb.loading", "正在載入回報…" },
                { "zh-TW", "fb.loadFail", "載入失敗，檢查網路後再試" },
                { "zh-TW", "fb.count", "共 {0} 筆回報，點一列查看詳情" },
                { "zh-TW", "fb.empty", "還沒有人回報，點「寫回報」說兩句" },
                { "zh-TW", "fb.mine", "我" },
                { "zh-TW", "fb.detail.hint", "選取上方的回報，這裡顯示詳細內容與官方回覆" },
                { "zh-TW", "fb.reply", "官方回覆" },
                { "zh-TW", "fb.submitted", "已送出，感謝回報" },
                { "zh-TW", "fbd.title", "寫回報" },
                { "zh-TW", "fbd.sub", "標題 50 字以內，內容 500 字以內；送出後處理進度會顯示在列表裡" },
                { "zh-TW", "fbd.label.title", "標題" },
                { "zh-TW", "fbd.label.content", "詳細描述" },
                { "zh-TW", "fbd.cancel", "取消" },
                { "zh-TW", "fbd.submit", "送出" },
                { "zh-TW", "fbd.sending", "送出中…" },
                { "zh-TW", "fbd.needTitle", "請填寫標題" },
                { "zh-TW", "fbd.needContent", "請填寫回報內容" },
                { "zh-TW", "fbd.failed", "送出失敗，稍後再試" },

                { "en-US", "donate.btn", "Donate" },
                { "en-US", "donate.title", "Support DiskMate" },
                { "en-US", "donate.sub", "DiskMate is free, ad-free and collects no data. If it freed up some space for you, you can buy the author a coffee." },
                { "en-US", "donate.alipay", "Alipay" },
                { "en-US", "donate.weixin", "WeChat" },
                { "en-US", "donate.scanHint", "Scan to donate any amount; click an image to zoom" },
                { "en-US", "donate.kofi", "Buy me a coffee" },
                { "en-US", "donate.kofiHint", "Ko-fi opens in your browser:" },
                { "en-US", "donate.close", "Close" },
                { "en-US", "donate.done", "I've donated" },
                { "en-US", "contact.btn", "Feedback" },
                { "en-US", "contact.title", "Feedback" },
                { "en-US", "contact.sub", "Scan to add the author on WeChat for bug reports and feature requests." },
                { "en-US", "contact.hint", "Click the image to zoom, then scan it in WeChat" },
                { "en-US", "contact.close", "Close" },

                { "en-US", "nav.feedback", "Feedback" },
                { "en-US", "page.feedback.sub", "Everyone's reports and their status live here - post yours too" },
                { "en-US", "fb.new", "New feedback" },
                { "en-US", "fb.refresh", "Refresh" },
                { "en-US", "fb.status.all", "All statuses" },
                { "en-US", "fb.status.open", "Open" },
                { "en-US", "fb.status.processing", "In progress" },
                { "en-US", "fb.status.resolved", "Resolved" },
                { "en-US", "fb.col.status", "Status" },
                { "en-US", "fb.col.title", "Title" },
                { "en-US", "fb.col.author", "From" },
                { "en-US", "fb.col.time", "Submitted" },
                { "en-US", "fb.idle", "Hit Refresh to load the latest feedback" },
                { "en-US", "fb.loading", "Loading feedback…" },
                { "en-US", "fb.loadFail", "Load failed, check your network and retry" },
                { "en-US", "fb.count", "{0} items - click a row for details" },
                { "en-US", "fb.empty", "No feedback yet - be the first to post one" },
                { "en-US", "fb.mine", "me" },
                { "en-US", "fb.detail.hint", "Select a row above to see the full text and any reply" },
                { "en-US", "fb.reply", "Reply" },
                { "en-US", "fb.submitted", "Submitted, thanks for the feedback" },
                { "en-US", "fbd.title", "New feedback" },
                { "en-US", "fbd.sub", "Title up to 50 characters, body up to 500; progress shows up in the list" },
                { "en-US", "fbd.label.title", "Title" },
                { "en-US", "fbd.label.content", "Details" },
                { "en-US", "fbd.cancel", "Cancel" },
                { "en-US", "fbd.submit", "Submit" },
                { "en-US", "fbd.sending", "Submitting…" },
                { "en-US", "fbd.needTitle", "Please enter a title" },
                { "en-US", "fbd.needContent", "Please describe the problem" },
                { "en-US", "fbd.failed", "Submit failed, please retry later" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Dictionary<string, string> d;
                if (!data.TryGetValue(rows[i, 0], out d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    data[rows[i, 0]] = d;
                }
                d[rows[i, 1]] = rows[i, 2];
            }
        }

        /// <summary>微信专清词条（其余语言回退英文）。</summary>
        private static void AddWechat()
        {
            string[,] rows =
            {
                { "zh-CN", "wechat.btn", "微信专清" },
                { "zh-CN", "wechat.title", "微信专清" },
                { "zh-CN", "wechat.sub", "只清理可再生的缓存，聊天记录不会被动；每个人的微信目录可能不同，可手动指定。" },
                { "zh-CN", "wechat.path", "微信数据目录" },
                { "zh-CN", "wechat.detect", "自动检测" },
                { "zh-CN", "wechat.browse", "选择目录…" },
                { "zh-CN", "wechat.none", "没找到微信目录，请点「选择目录…」指定你自己的微信文件位置（通常在 文档\\WeChat Files）" },
                { "zh-CN", "wechat.scanning", "正在扫描缓存…" },
                { "zh-CN", "wechat.total", "合计" },
                { "zh-CN", "wechat.clean", "立即清理" },
                { "zh-CN", "wechat.nothing", "这个目录下没有可清理的缓存" },
                { "zh-CN", "wechat.pick", "请先勾选要清理的类别（点列表最左边的方框）" },
                { "zh-CN", "wechat.done", "已清理 {0}" },
                { "zh-CN", "wechat.partial", "释放 {1}，还有 {0} 个文件没删掉（多半正被微信占用，退出微信后重试）" },
                { "zh-CN", "wechat.forceTitle", "强制删除" },
                { "zh-CN", "wechat.forceAsk", "有 {0} 个文件（共 {1}）删不掉，多半正被微信或杀毒软件占用。用管理员权限直接删除？这样不会进回收站，删除后无法恢复。" },
                { "zh-CN", "wechat.forceOk", "强制删除" },
                { "zh-CN", "wechat.forceMode", "直接删除，不进回收站" },
                { "zh-CN", "wechat.delTitleForce", "直接删除微信文件" },
                { "zh-CN", "wechat.delAskForce", "把 {0:N0} 个文件（共 {1}）用管理员权限直接删除？不会进回收站，删除后无法恢复。" },
                { "zh-CN", "wechat.delOkForce", "直接删除" },
                { "zh-CN", "wechat.runningHint", "注意：检测到微信正在运行，建议先完全退出微信（任务栏退出后，任务管理器里可能还有 Weixin.exe / WeChatAppEx.exe 残留）。" },
                { "zh-CN", "wechat.killTitle", "关闭微信后重试" },
                { "zh-CN", "wechat.killAsk", "还有 {0} 个文件删不掉，正被 {1} 占用。关闭微信（包括后台的 WeChatAppEx）后重试？未发送的消息可能丢失。" },
                { "zh-CN", "wechat.killAskNoLocker", "还有 {0} 个文件删不掉。关闭微信（包括后台的 WeChatAppEx）后重试？" },
                { "zh-CN", "wechat.killOk", "关闭微信并重试" },
                { "zh-CN", "wechat.killing", "正在关闭微信并重试…" },
                { "zh-CN", "wechat.forcing", "正在用管理员权限强制删除…" },
                { "zh-CN", "wechat.close", "关闭" },
                { "zh-CN", "wechat.scan", "开始扫描" },
                { "zh-CN", "wechat.cleanSel", "清理选中" },
                { "zh-CN", "wechat.col.cat", "类别" },
                { "zh-CN", "wechat.col.count", "文件数" },
                { "zh-CN", "wechat.col.size", "大小" },
                { "zh-CN", "wechat.col.note", "说明" },
                { "zh-CN", "wechat.cat.image", "图片" },
                { "zh-CN", "wechat.cat.image.sub", "聊天里的普通图片、表情、头像" },
                { "zh-CN", "wechat.cat.video", "视频" },
                { "zh-CN", "wechat.cat.video.sub", "聊天里的视频与短视频" },
                { "zh-CN", "wechat.cat.audio", "音频" },
                { "zh-CN", "wechat.cat.audio.sub", "语音消息与音频文件" },
                { "zh-CN", "wechat.cat.file", "文件" },
                { "zh-CN", "wechat.cat.file.sub", "聊天收发的文档、压缩包（默认不勾选）" },
                { "zh-CN", "wechat.cat.cache", "缓存" },
                { "zh-CN", "wechat.cat.cache.sub", "加密的聊天图片/视频（.dat）、缩略图与临时文件，最大的一块" },
                { "zh-CN", "wechat.cat.db", "聊天记录" },
                { "zh-CN", "wechat.cat.db.sub", "微信数据库（db_storage），只统计不清理" },
                { "zh-CN", "wechat.pathNone", "未设置" },
                { "zh-CN", "wechat.hint.idle", "点「开始扫描」，按图片 / 视频 / 音频 / 文件 / 缓存分类统计" },
                { "zh-CN", "wechat.progress", "正在扫描… 已检查 {0:N0} 个文件" },
                { "zh-CN", "wechat.scanDone", "扫描完成：{0:N0} 个文件，可清理 {1}" },
                { "zh-CN", "wechat.selTotal", "已选 {0}" },
                { "zh-CN", "wechat.cleaning", "正在移到回收站…" },
                { "zh-CN", "wechat.delTitle", "清理微信文件" },
                { "zh-CN", "wechat.delAsk", "把 {0:N0} 个文件（共 {1}）移到回收站？微信里对应的图片 / 视频 / 文件会失效，但还能从回收站还原。" },
                { "zh-CN", "wechat.delOk", "移到回收站" },
                { "zh-CN", "wechat.empty", "还没有扫描：先选微信目录，再点「开始扫描」" },
                { "zh-CN", "login.required", "登录后才能使用该功能" },
                { "zh-CN", "page.wechat.sub", "独立页面：扫描微信缓存占用，只清可再生文件；聊天记录永远不会被动" },
                { "zh-CN", "wechat.wip", "开发中…" },
                { "zh-CN", "wechat.wip.sub", "微信专清正在开发，上线后会在这里直接可用。想早点用上？点下面的按钮催更。" },
                { "zh-CN", "wechat.nudge", "催更" },

                { "zh-TW", "wechat.btn", "微信專清" },
                { "zh-TW", "wechat.title", "微信專清" },
                { "zh-TW", "wechat.sub", "只清理可再生的快取，聊天記錄不會被動；每個人的微信目錄可能不同，可手動指定。" },
                { "zh-TW", "wechat.path", "微信資料目錄" },
                { "zh-TW", "wechat.detect", "自動偵測" },
                { "zh-TW", "wechat.browse", "選擇目錄…" },
                { "zh-TW", "wechat.none", "沒找到微信目錄，請點「選擇目錄…」指定你自己的微信檔案位置（通常在 文件\\WeChat Files）" },
                { "zh-TW", "wechat.scanning", "正在掃描快取…" },
                { "zh-TW", "wechat.total", "合計" },
                { "zh-TW", "wechat.clean", "立即清理" },
                { "zh-TW", "wechat.nothing", "這個目錄下沒有可清理的快取" },
                { "zh-TW", "wechat.pick", "請先勾選要清理的類別（點列表最左邊的方框）" },
                { "zh-TW", "wechat.done", "已清理 {0}" },
                { "zh-TW", "wechat.partial", "釋放 {1}，還有 {0} 個檔案沒刪掉（多半正被微信佔用，結束微信後重試）" },
                { "zh-TW", "wechat.forceTitle", "強制刪除" },
                { "zh-TW", "wechat.forceAsk", "有 {0} 個檔案（共 {1}）刪不掉，多半正被微信或防毒軟體佔用。用管理員權限直接刪除？這樣不會進資源回收筒，刪除後無法還原。" },
                { "zh-TW", "wechat.forceOk", "強制刪除" },
                { "zh-TW", "wechat.forceMode", "直接刪除，不進資源回收筒" },
                { "zh-TW", "wechat.delTitleForce", "直接刪除微信檔案" },
                { "zh-TW", "wechat.delAskForce", "把 {0:N0} 個檔案（共 {1}）用管理員權限直接刪除？不會進資源回收筒，刪除後無法還原。" },
                { "zh-TW", "wechat.delOkForce", "直接刪除" },
                { "zh-TW", "wechat.runningHint", "注意：偵測到微信正在執行，建議先完全結束微信（工作列結束後，工作管理員裡可能還有 Weixin.exe / WeChatAppEx.exe 殘留）。" },
                { "zh-TW", "wechat.killTitle", "關閉微信後重試" },
                { "zh-TW", "wechat.killAsk", "還有 {0} 個檔案刪不掉，正被 {1} 佔用。關閉微信（含背景的 WeChatAppEx）後重試？未送出的訊息可能遺失。" },
                { "zh-TW", "wechat.killAskNoLocker", "還有 {0} 個檔案刪不掉。關閉微信（含背景的 WeChatAppEx）後重試？" },
                { "zh-TW", "wechat.killOk", "關閉微信並重試" },
                { "zh-TW", "wechat.killing", "正在關閉微信並重試…" },
                { "zh-TW", "wechat.forcing", "正在用管理員權限強制刪除…" },
                { "zh-TW", "wechat.close", "關閉" },
                { "zh-TW", "wechat.scan", "開始掃描" },
                { "zh-TW", "wechat.cleanSel", "清理選取" },
                { "zh-TW", "wechat.col.cat", "類別" },
                { "zh-TW", "wechat.col.count", "檔案數" },
                { "zh-TW", "wechat.col.size", "大小" },
                { "zh-TW", "wechat.col.note", "說明" },
                { "zh-TW", "wechat.cat.image", "圖片" },
                { "zh-TW", "wechat.cat.image.sub", "聊天圖片、表情與頭像快取" },
                { "zh-TW", "wechat.cat.video", "影片" },
                { "zh-TW", "wechat.cat.video.sub", "聊天裡的影片與短影音" },
                { "zh-TW", "wechat.cat.audio", "音訊" },
                { "zh-TW", "wechat.cat.audio.sub", "語音訊息與音訊檔案" },
                { "zh-TW", "wechat.cat.file", "檔案" },
                { "zh-TW", "wechat.cat.file.sub", "聊天收發的文件、壓縮檔（預設不勾選）" },
                { "zh-TW", "wechat.cat.cache", "快取" },
                { "zh-TW", "wechat.cat.cache.sub", "加密的聊天圖片/影片（.dat）、縮圖與暫存檔，最大的一塊" },
                { "zh-TW", "wechat.cat.db", "聊天記錄" },
                { "zh-TW", "wechat.cat.db.sub", "微信資料庫（db_storage），只統計不清理" },
                { "zh-TW", "wechat.pathNone", "未設定" },
                { "zh-TW", "wechat.hint.idle", "點「開始掃描」，依圖片 / 影片 / 音訊 / 檔案 / 快取分類統計" },
                { "zh-TW", "wechat.progress", "正在掃描… 已檢查 {0:N0} 個檔案" },
                { "zh-TW", "wechat.scanDone", "掃描完成：{0:N0} 個檔案，可清理 {1}" },
                { "zh-TW", "wechat.selTotal", "已選 {0}" },
                { "zh-TW", "wechat.cleaning", "正在移到資源回收筒…" },
                { "zh-TW", "wechat.delTitle", "清理微信檔案" },
                { "zh-TW", "wechat.delAsk", "把 {0:N0} 個檔案（共 {1}）移到資源回收筒？微信裡對應的圖片 / 影片 / 檔案會失效，但還能還原。" },
                { "zh-TW", "wechat.delOk", "移到回收筒" },
                { "zh-TW", "wechat.empty", "還沒有掃描：先選微信目錄，再點「開始掃描」" },
                { "zh-TW", "login.required", "登入後才能使用該功能" },
                { "zh-TW", "page.wechat.sub", "獨立頁面：掃描微信快取佔用，只清可再生檔案；聊天記錄永遠不會被動" },
                { "zh-TW", "wechat.wip", "開發中…" },
                { "zh-TW", "wechat.wip.sub", "微信專清正在開發，上線後會在這裡直接可用。想早點用上？點下面的按鈕催更。" },
                { "zh-TW", "wechat.nudge", "催更" },

                { "en-US", "wechat.btn", "WeChat Cleanup" },
                { "en-US", "wechat.title", "WeChat Cleanup" },
                { "en-US", "wechat.sub", "Only regenerable caches are removed; chat history is untouched. Everyone's WeChat folder differs, so you can point to yours." },
                { "en-US", "wechat.path", "WeChat data folder" },
                { "en-US", "wechat.detect", "Auto detect" },
                { "en-US", "wechat.browse", "Choose folder…" },
                { "en-US", "wechat.none", "No WeChat folder found. Click \"Choose folder…\" and pick yours (usually Documents\\WeChat Files)." },
                { "en-US", "wechat.scanning", "Scanning caches…" },
                { "en-US", "wechat.total", "Total" },
                { "en-US", "wechat.clean", "Clean now" },
                { "en-US", "wechat.nothing", "No cleanable cache in this folder" },
                { "en-US", "wechat.pick", "Tick a category first (the box on the far left of the row)" },
                { "en-US", "wechat.done", "Freed {0}" },
                { "en-US", "wechat.partial", "Freed {1}; {0} file(s) could not be removed (likely locked by WeChat - quit it and retry)" },
                { "en-US", "wechat.forceTitle", "Force delete" },
                { "en-US", "wechat.forceAsk", "{0} file(s) ({1}) could not be removed - likely locked by WeChat or antivirus. Delete them with administrator rights? This skips the Recycle Bin and cannot be undone." },
                { "en-US", "wechat.forceOk", "Force delete" },
                { "en-US", "wechat.forceMode", "Delete directly, skip Recycle Bin" },
                { "en-US", "wechat.delTitleForce", "Delete WeChat files directly" },
                { "en-US", "wechat.delAskForce", "Delete {0:N0} file(s) ({1}) with administrator rights? This skips the Recycle Bin and cannot be undone." },
                { "en-US", "wechat.delOkForce", "Delete now" },
                { "en-US", "wechat.runningHint", "Note: WeChat is still running. Quit it completely first - Weixin.exe / WeChatAppEx.exe often stay in the background." },
                { "en-US", "wechat.killTitle", "Close WeChat and retry" },
                { "en-US", "wechat.killAsk", "{0} file(s) could not be deleted because they are locked by {1}. Close WeChat (including the background WeChatAppEx processes) and retry? Unsent messages may be lost." },
                { "en-US", "wechat.killAskNoLocker", "{0} file(s) could not be deleted. Close WeChat (including background processes) and retry?" },
                { "en-US", "wechat.killOk", "Close WeChat and retry" },
                { "en-US", "wechat.killing", "Closing WeChat and retrying…" },
                { "en-US", "wechat.forcing", "Force deleting with administrator rights…" },
                { "en-US", "wechat.close", "Close" },
                { "en-US", "wechat.scan", "Scan" },
                { "en-US", "wechat.cleanSel", "Clean selected" },
                { "en-US", "wechat.col.cat", "Category" },
                { "en-US", "wechat.col.count", "Files" },
                { "en-US", "wechat.col.size", "Size" },
                { "en-US", "wechat.col.note", "Notes" },
                { "en-US", "wechat.cat.image", "Images" },
                { "en-US", "wechat.cat.image.sub", "Chat pictures, stickers and avatars" },
                { "en-US", "wechat.cat.video", "Videos" },
                { "en-US", "wechat.cat.video.sub", "Videos and short clips from chats" },
                { "en-US", "wechat.cat.audio", "Audio" },
                { "en-US", "wechat.cat.audio.sub", "Voice messages and audio files" },
                { "en-US", "wechat.cat.file", "Files" },
                { "en-US", "wechat.cat.file.sub", "Documents and archives received in chats (unchecked by default)" },
                { "en-US", "wechat.cat.cache", "Cache" },
                { "en-US", "wechat.cat.cache.sub", "Encrypted chat images/videos (.dat), thumbnails and temp files - usually the biggest part" },
                { "en-US", "wechat.cat.db", "Chat history" },
                { "en-US", "wechat.cat.db.sub", "WeChat databases (db_storage) - measured only, never cleaned" },
                { "en-US", "wechat.pathNone", "not set" },
                { "en-US", "wechat.hint.idle", "Hit Scan to break the folder down into images / videos / audio / files / cache" },
                { "en-US", "wechat.progress", "Scanning… {0:N0} files checked" },
                { "en-US", "wechat.scanDone", "Done: {0:N0} files checked, {1} can be cleaned" },
                { "en-US", "wechat.selTotal", "Selected {0}" },
                { "en-US", "wechat.cleaning", "Moving to Recycle Bin…" },
                { "en-US", "wechat.delTitle", "Clean WeChat files" },
                { "en-US", "wechat.delAsk", "Move {0:N0} files ({1} in total) to the Recycle Bin? Those images / videos / files will stop working in WeChat, but can be restored from the bin." },
                { "en-US", "wechat.delOk", "Move to Recycle Bin" },
                { "en-US", "wechat.empty", "Not scanned yet: pick your WeChat folder, then hit Scan" },
                { "en-US", "login.required", "Sign in to use this feature" },
                { "en-US", "page.wechat.sub", "Scans WeChat cache by category. Chat history is never touched" },
                { "en-US", "wechat.wip", "In development…" },
                { "en-US", "wechat.wip.sub", "WeChat Cleanup is still being built and will land right here. Want it sooner? Hit the button below to nudge us." },
                { "en-US", "wechat.nudge", "Nudge us" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Dictionary<string, string> d;
                if (!data.TryGetValue(rows[i, 0], out d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    data[rows[i, 0]] = d;
                }
                d[rows[i, 1]] = rows[i, 2];
            }
        }

        /// <summary>更新相关词条（其余语言回退英文）。</summary>
        private static void AddUpdate()
        {
            string[,] rows =
            {
                { "zh-CN", "update.btn", "v{0} · 检查更新" },
                { "zh-CN", "update.check", "检查更新" },
                { "zh-CN", "update.notesSample", "1. 新增应用内更新：左下角一键检查、下载、校验、替换\n2. 修复窄窗口下详情面板压住按钮的问题\n3. 新增 10 种界面语言" },
                { "zh-CN", "update.notConfigured", "未配置更新地址（AppInfo.ManifestUrl），改了就能用" },
                { "zh-CN", "update.availableBtn", "更新到 v{0}" },
                { "zh-CN", "update.checking", "正在检查更新…" },
                { "zh-CN", "update.uptodate", "已是最新版本 {0}" },
                { "zh-CN", "update.failed", "检查更新失败：{0}" },
                { "zh-CN", "update.banner", "发现新版本 {0}，点左下角版本按钮查看" },
                { "zh-CN", "update.newTitle", "发现新版本 v{0}" },
                { "zh-CN", "update.currentTo", "当前版本 {0} → 最新版本 {1}" },
                { "zh-CN", "update.notes", "更新内容" },
                { "zh-CN", "update.later", "稍后" },
                { "zh-CN", "update.install", "下载并安装" },
                { "zh-CN", "update.downloading0", "正在下载…" },
                { "zh-CN", "update.downloading", "正在下载… {0}%（{1} / {2}）" },
                { "zh-CN", "update.verifying", "正在校验文件…" },
                { "zh-CN", "update.installing", "正在启动更新程序，DiskMate 即将重启…" },
                { "zh-CN", "update.downloadFailed", "下载失败：{0}" },
                { "zh-CN", "update.hashFailed", "校验失败（{0}），文件可能不完整，请重试" },

                { "zh-TW", "update.btn", "v{0} · 檢查更新" },
                { "zh-TW", "update.check", "檢查更新" },
                { "zh-TW", "update.notesSample", "1. 新增應用程式內更新\n2. 修正窄視窗下版面重疊\n3. 新增 10 種介面語言" },
                { "zh-TW", "update.notConfigured", "尚未設定更新網址（AppInfo.ManifestUrl）" },
                { "zh-TW", "update.availableBtn", "更新至 v{0}" },
                { "zh-TW", "update.checking", "正在檢查更新…" },
                { "zh-TW", "update.uptodate", "已是最新版本 {0}" },
                { "zh-TW", "update.failed", "檢查更新失敗：{0}" },
                { "zh-TW", "update.banner", "發現新版本 {0}，點左下角版本按鈕查看" },
                { "zh-TW", "update.newTitle", "發現新版本 v{0}" },
                { "zh-TW", "update.currentTo", "目前版本 {0} → 最新版本 {1}" },
                { "zh-TW", "update.notes", "更新內容" },
                { "zh-TW", "update.later", "稍後" },
                { "zh-TW", "update.install", "下載並安裝" },
                { "zh-TW", "update.downloading0", "正在下載…" },
                { "zh-TW", "update.downloading", "正在下載… {0}%（{1} / {2}）" },
                { "zh-TW", "update.verifying", "正在驗證檔案…" },
                { "zh-TW", "update.installing", "正在啟動更新程式，DiskMate 即將重新啟動…" },
                { "zh-TW", "update.downloadFailed", "下載失敗：{0}" },
                { "zh-TW", "update.hashFailed", "驗證失敗（{0}），檔案可能不完整，請重試" },

                { "en-US", "update.btn", "v{0} · Check for updates" },
                { "en-US", "update.check", "Check for updates" },
                { "en-US", "update.notesSample", "1. In-app updates: check, download, verify and swap in one click\n2. Fixed detail panel overlapping buttons on short windows\n3. Added 10 interface languages" },
                { "en-US", "update.notConfigured", "No update URL configured (AppInfo.ManifestUrl)" },
                { "en-US", "update.availableBtn", "Update to v{0}" },
                { "en-US", "update.checking", "Checking for updates…" },
                { "en-US", "update.uptodate", "You are on the latest version {0}" },
                { "en-US", "update.failed", "Update check failed: {0}" },
                { "en-US", "update.banner", "Version {0} is available — click the version button at the bottom left" },
                { "en-US", "update.newTitle", "Version {0} available" },
                { "en-US", "update.currentTo", "Current {0} → latest {1}" },
                { "en-US", "update.notes", "What's new" },
                { "en-US", "update.later", "Later" },
                { "en-US", "update.install", "Download and install" },
                { "en-US", "update.downloading0", "Downloading…" },
                { "en-US", "update.downloading", "Downloading… {0}% ({1} / {2})" },
                { "en-US", "update.verifying", "Verifying file…" },
                { "en-US", "update.installing", "Starting the updater, DiskMate will restart…" },
                { "en-US", "update.downloadFailed", "Download failed: {0}" },
                { "en-US", "update.hashFailed", "Verification failed ({0}); the file may be incomplete, please retry" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Dictionary<string, string> d;
                if (!data.TryGetValue(rows[i, 0], out d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    data[rows[i, 0]] = d;
                }
                d[rows[i, 1]] = rows[i, 2];
            }
        }

        /// <summary>各语言共用的零散词条（确定 / 取消）。</summary>
        private static void AddCommon()
        {
            string[,] rows =
            {
                { "zh-CN", "取消", "知道了" },
                { "zh-TW", "取消", "知道了" },
                { "en-US", "Cancel", "Got it" },
                { "ja-JP", "キャンセル", "了解" },
                { "ko-KR", "취소", "확인" },
                { "de-DE", "Abbrechen", "Verstanden" },
                { "fr-FR", "Annuler", "Compris" },
                { "es-ES", "Cancelar", "Entendido" },
                { "pt-BR", "Cancelar", "Entendi" },
                { "ru-RU", "Отмена", "Понятно" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Dictionary<string, string> d;
                if (!data.TryGetValue(rows[i, 0], out d))
                {
                    d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    data[rows[i, 0]] = d;
                }
                d["common.cancel"] = rows[i, 1];
                d["common.gotit"] = rows[i, 2];
            }
        }

        private static void Add(string code, string blob)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = blob.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int i = line.IndexOf('|');
                if (i <= 0) continue;
                d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
            data[code] = d;
        }

        private static string Lookup(string code, string key)
        {
            Dictionary<string, string> d;
            if (!data.TryGetValue(code, out d)) return null;
            string v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        public static string T(string key)
        {
            return T(key, null);
        }

        public static string T(string key, string fallback)
        {
            Ensure();
            string v = Lookup(Lang, key);
            if (v != null) return v;
            if (!string.Equals(Lang, "en-US", StringComparison.OrdinalIgnoreCase))
            {
                v = Lookup("en-US", key);
                if (v != null) return v;
            }
            v = Lookup("zh-CN", key);
            if (v != null) return v;
            return fallback ?? key;
        }

        public static string F(string key, params object[] args)
        {
            string s = T(key);
            try { return string.Format(s, args); }
            catch { return s; }
        }

        public static void Set(string code)
        {
            Ensure();
            if (Array.IndexOf(order, code) < 0) code = SystemDefault();
            Lang = code;
            Save(code);
            if (Changed != null) Changed(null, EventArgs.Empty);
        }

        // ---------------------------------------------------------- persistence
        private static string SettingsPath
        {
            get
            {
                return Path.Combine(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskMate"), "settings.ini");
            }
        }

        /// <summary>
        /// 系统语言对应的默认界面语言：中文系统按简/繁区分，其它一律英文。
        /// 依据 CurrentUICulture（系统界面语言），拿不到时退回 CurrentCulture。
        /// </summary>
        public static string SystemDefault()
        {
            try
            {
                CultureInfo ci = CultureInfo.CurrentUICulture;
                if (ci == null || string.IsNullOrEmpty(ci.Name)) ci = CultureInfo.CurrentCulture;
                return FromCulture(ci);
            }
            catch { return "en-US"; }
        }

        /// <summary>任意 Culture 映射到支持的界面语言；非中文一律英文，避免半翻译界面混排。</summary>
        internal static string FromCulture(CultureInfo ci)
        {
            if (ci == null) return "en-US";
            if (!string.Equals(ci.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase))
                return "en-US";
            string name = (ci.Name ?? "").ToLowerInvariant();
            // zh-TW / zh-HK / zh-MO / zh-Hant-* 走繁体，其余中文（zh-CN / zh-SG / zh-Hans-*）走简体
            if (name.StartsWith("zh-tw") || name.StartsWith("zh-hk") || name.StartsWith("zh-mo") ||
                name.IndexOf("hant", StringComparison.Ordinal) >= 0)
                return "zh-TW";
            return "zh-CN";
        }

        public static void LoadSaved()
        {
            // 先按系统语言给默认值：settings.ini 里存过用户的选择，则以那个为准
            Lang = SystemDefault();
            if (!string.IsNullOrEmpty(Forced) && Array.IndexOf(order, Forced) >= 0)
            {
                Lang = Forced;
                return;
            }
            try
            {
                string p = SettingsPath;
                if (!File.Exists(p)) p = FallbackSettingsPath;
                if (!File.Exists(p)) return;
                foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    if (line.Substring(0, i).Trim() != "lang") continue;
                    string code = line.Substring(i + 1).Trim();
                    if (Array.IndexOf(order, code) < 0) code = SystemDefault();
                    Lang = code;
                }
            }
            catch { }
        }

        /// <summary>AppData 不可写时（受限权限、绿色运行）退回到 exe 同目录。</summary>
        private static string FallbackSettingsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini"); }
        }

        private static void Save(string code)
        {
            // 只更新 lang 一项，保留 settings.ini 里的其它配置（如 wechat.path）
            Theme.WriteSetting("lang", code);
            if (File.Exists(SettingsPath)) return;   // 已写进 AppData
            try { File.WriteAllText(FallbackSettingsPath, "lang=" + code + Environment.NewLine, Encoding.UTF8); }
            catch { }
        }

        // ============================================================ 简体中文（源语言）
        private const string ZhCn =
@"app.title|DiskMate · C 盘清理助手
app.tagline|C 盘清理助手
nav.clean|清理体检
nav.big|大文件
nav.log|日志
page.clean.sub|先扫描、再勾选：扫描只统计文件大小，不删除任何内容
page.big.sub|列出磁盘上的超大文件，双击可打开所在目录；勾选后可直接删除到回收站
page.log.sub|所有扫描与清理动作的完整记录，同时写入本地日志文件
welcome.title|先扫描，再决定删什么
welcome.desc|扫描会把 C 盘上可清理的缓存、临时文件和旧驱动逐项列出，并标注每一项的风险等级与删除后果。没有你的勾选，一个文件都不会删。
welcome.features|只统计数据  ·  标注风险与后果  ·  勾选后才清理  ·  全程写入日志
welcome.start|开始扫描
welcome.hint|扫描只读取文件大小，不会删除、移动或修改任何内容 · 按 F5 也可以开始
scan.title|正在扫描 C 盘
scan.preparing|准备中…
scan.current|正在统计：{0}
scan.cancel|取消扫描
scan.cancelling|正在停止…
scan.cancelled|已取消扫描，未产生任何修改
scan.done|扫描完成：发现 {0} 项可清理内容，合计 {1}
scan.failed|扫描失败：{0}
work.title|正在清理
work.preparing|准备中…
work.finishing|正在收尾…
work.current|正在清理：{0}
work.hint|清理过程不要关闭程序，结束后会显示释放了多少空间
clean.title|确认清理这 {0} 项？
clean.sub|预计释放 {0} · 删除后无法撤销，请确认下列内容
clean.stay|再看看
clean.go|开始清理
clean.warnHigh|其中 {0} 项高风险：删除后无法通过任何方式恢复。
clean.warnMid|其中 {0} 项中风险：删除有副作用，请确认已看过说明。
clean.allLow|全部为低风险项，只包含缓存与临时文件。
clean.tip|清理过程会写入日志，可在「日志」页查看每一项的结果。
sel.none|未勾选任何项目
sel.some|已选 {0} 项 · {1}
account.entry|登录 / 注册
item.recycle.note|清空后无法恢复
item.hiber.note|关闭后可释放，副作用是快速启动失效
item.drivers.note|只保留最新版本，正在使用的驱动不会被删
btn.selectLow|全选低风险
btn.selectNone|取消全选
btn.clean|清理选中项
btn.cleanN|清理选中项（{0}）
btn.rescan|重新扫描
search.ph|搜索清理项
col.name|清理项目
col.cat|类别
col.size|大小
col.risk|风险
empty.none|没有可清理的内容
empty.filter|没有匹配的项目，换个关键词或取消筛选试试
det.title|项目详情
det.impact|删除后果
det.advice|建议
det.path|位置
det.add|加入清理
det.remove|取消选择此项
det.open|打开所在文件夹
det.nothing|未选择项目
det.hint|在左侧点选任意一项，这里会显示它会删掉什么、有什么后果。
stat.total|可清理总量
stat.low|低风险
stat.mid|中风险
stat.high|高风险
stat.items|{0} 个清理项
stat.filtering|筛选中
stat.count|{0} 项
risk.low|低风险
risk.mid|中风险
risk.high|高风险
big.btn|扫描大文件
big.scanning|扫描中…
big.idle|还没有扫描。点击「扫描大文件」列出占用空间最大的文件。
big.none|没有找到大于 {0} 的文件，换个更小的阈值试试。
big.progress|正在扫描… 已检查 {0:N0} 个文件，命中 {1} 个
big.done|检查了 {0:N0} 个文件，找到 {1} 个大于 {2} 的文件
big.cancel|扫描已取消
big.revealFail|文件已不存在，已打开它所在的文件夹
big.pause|暂停
big.resume|继续
big.paused|已暂停 · 已检查 {0:N0} 个文件，命中 {1} 个
big.busy|正在清理，稍后再扫大文件
big.open|打开位置
big.colsize|大小
big.colpath|路径
big.th100|100 MB 以上
big.th200|200 MB 以上
big.th500|500 MB 以上
big.th1g|1 GB 以上
account.title|DiskMate 账号
account.sub|登录后可同步偏好设置、接收更新提醒
account.login|登录
account.register|注册
account.email|邮箱
account.email.ph|请输入邮箱地址
account.password|密码
account.login.pass.ph|请输入密码
account.captcha|图形验证码
account.captcha.ph|图片里的 4 位数字
account.sendcode|获取验证码
account.resend|重新获取({0}s)
account.mailcode|邮箱验证码
account.mailcode.ph|6 位数字
account.mailcode.hint|收不到？看下垃圾邮件
account.pass.ph|至少 8 位，含字母和数字
account.signup|注册并登录
account.logged|当前登录账号
account.logout|退出登录
account.close|关闭
account.nickname|昵称
account.nickname.ph|怎么称呼你
account.identity|身份
account.identity.student|学生
account.identity.worker|打工人
account.identity.other|其他
account.note|登录状态保存在本机，删除 %LOCALAPPDATA%\DiskMate\session.ini 即退出。
account.forgot|忘记密码？用邮箱验证码重置
account.newpass|新密码
account.confirm|确认密码
account.confirm.ph|再输入一次新密码
account.reset.submit|重置密码并登录
account.reset.back|返回登录
account.reset.sending|正在发送验证码…
account.reset.working|正在重置密码…
account.reset.done|密码已重置，已自动登录
account.reset.err.email|请先填写正确的邮箱
account.reset.err.code|请填 6 位邮箱验证码
account.reset.err.weak|密码至少 8 位，且要含字母和数字
account.reset.err.match|两次输入的密码不一致
account.reset.tip|重置密码后，其它设备上的登录会失效。
account.captcha.refresh|图片验证码已刷新，请填入 4 位数字后再试
account.captcha.need|请填写图片里的 4 位数字
account.changepass|重置密码
log.copy|复制全部
log.open|打开日志目录
log.clear|清空显示
log.copied|日志已复制到剪贴板
toast.cleanDone|清理完成：释放 {0}，磁盘可用空间增加 {1}
toast.pickNone|还没有勾选任何项目，先在列表里点选要清理的内容
toast.lang|界面语言已切换
admin.chipYes|管理员
admin.chipNo|受限权限
admin.yes|已获得管理员权限
admin.no|普通权限（部分项目需管理员）
lastScan.none|本次未扫描
lastScan.prefix|上次扫描 {0}
lang.label|语言
cat.temp|临时
cat.dev|开发
cat.app|应用
cat.browser|浏览器
cat.sys|系统
step.temp-user|用户临时文件
step.temp-win|系统临时文件
step.pkg|包管理器缓存
step.dev|Python / .NET / Java 缓存
step.crash|崩溃转储与错误报告
step.updaters|更新器残留安装包
step.chrome|Chrome 缓存
step.edge|Edge 缓存
step.gfx|图形与缩略图缓存
step.sys|系统预读取与字体缓存
step.recycle|回收站
step.hiber|休眠文件
step.drivers|旧驱动包（较慢）
item.temp-user.name|用户临时文件
item.temp-user.impact|只删除临时文件，程序下次运行时会自动重建，不涉及任何个人数据。
item.temp-user.advice|放心删，建议每次都勾上。
item.temp-win.name|系统临时文件
item.temp-win.impact|Windows 临时目录，系统重启或程序运行时会自动重建。
item.temp-win.advice|放心删。
item.npm.name|npm 缓存
item.npm.impact|删除的只是包缓存。下次安装依赖会重新下载，耗时变长，不影响已装好的项目。
item.npm.advice|放心删；网络不好时建议保留。
item.yarn.name|Yarn 缓存
item.yarn.impact|只是依赖包缓存，重新安装时会重新下载。
item.yarn.advice|放心删。
item.pnpm.name|pnpm 缓存
item.pnpm.impact|只是依赖包缓存，重新安装时会重新下载。
item.pnpm.advice|放心删。
item.pip.name|pip 缓存
item.pip.impact|Python 包下载缓存，重新安装依赖时重新下载。
item.pip.advice|放心删。
item.nuget.name|NuGet 包缓存
item.nuget.impact|.NET 包缓存，还原项目时会重新下载。
item.nuget.advice|放心删；离线环境保留。
item.gradle.name|Gradle 缓存
item.gradle.impact|Java 构建缓存，下次构建会重新下载。
item.gradle.advice|放心删；经常构建的项目可保留。
item.npminstall.name|npm tarball 缓存
item.npminstall.impact|脚手架下载的包压缩包，再次安装时会重新拉取。
item.npminstall.advice|放心删。
item.crash.name|崩溃转储
item.crash.impact|程序崩溃时生成的转储文件，只在排查崩溃问题时有价值。
item.crash.advice|放心删，除非你正在排查某个软件的崩溃。
item.updaters.name|更新器残留安装包
item.updaters.impact|各类软件下载的安装包，安装完成后就不再使用。
item.updaters.advice|放心删。
item.thumb.name|缩略图 / 图标缓存
item.thumb.impact|缩略图和图标缓存，资源管理器会按需重建，首次打开图片文件夹会稍慢。
item.thumb.advice|放心删。
item.d3d.name|DirectX 着色器缓存
item.d3d.impact|显卡着色器缓存，游戏或图形程序重启后会重新生成。
item.d3d.advice|放心删；删后首次进游戏可能稍慢。
item.prefetch.name|预读取文件（Prefetch）
item.prefetch.impact|系统预读取记录，删除后常用程序首次启动会慢一点，之后自动重建。
item.prefetch.advice|可以删，但收益通常不大。
item.fontcache.name|字体缓存
item.fontcache.impact|字体缓存，系统会按需重建，个别软件首次显示字体可能稍慢。
item.fontcache.advice|放心删。
item.chrome.name|Chrome 缓存
item.chrome.impact|清除网页缓存。书签、密码、登录状态不受影响；离线网页和部分图片需要重新加载。
item.chrome.advice|先完全退出浏览器再清，否则被占用的文件会被跳过。
item.edge.name|Edge 缓存
item.edge.impact|清除网页缓存。书签、密码、登录状态不受影响；离线网页需要重新加载。
item.edge.advice|先完全退出浏览器再清。
item.drivers.name|旧驱动包（{0} 个重复版本）
item.drivers.impact|删除同型号驱动的历史版本，每个驱动保留最新版。删除后无法回滚，正在使用的驱动会被系统拒绝删除。
item.drivers.advice|空间紧张时清。清完建议重启一次，确认显示和声音正常。
item.hiber.name|休眠文件 hiberfil.sys
item.hiber.impact|关闭休眠后不能使用「休眠」，同时「快速启动」失效，开机慢几秒。
item.hiber.advice|不用休眠的机器可以关，随时能再打开。
item.recycle.name|回收站
item.recycle.impact|回收站里的文件将被永久删除，无法通过任何方式恢复。
item.recycle.advice|清空前先打开回收站，确认里面没有你还在找的文件。
item.appcache-im.name|即时通讯缓存
item.appcache-im.note|QQ / 钉钉 / 飞书 / 企业微信的缓存目录，不含聊天记录与账号数据
item.appcache-im.impact|只清理白名单里的缓存目录，聊天记录、账号数据、配置与工程文件都不在其中；应用下次启动会按需重建缓存。
item.appcache-im.advice|建议先退出对应应用再清，否则被占用的文件会被跳过。
item.appcache-browser.name|其它浏览器缓存
item.appcache-browser.note|Firefox / Brave / Opera / Vivaldi 的网页缓存；书签、密码、登录状态不受影响
item.appcache-browser.impact|只清理白名单里的缓存目录，书签、密码与登录状态不受影响；离线网页和部分图片需要重新加载。
item.appcache-browser.advice|建议先完全退出浏览器再清，否则被占用的文件会被跳过。
item.appcache-ide.name|编辑器与 IDE 缓存
item.appcache-ide.note|VS Code / JetBrains / Android Studio 的缓存与旧日志，插件与项目设置不受影响
item.appcache-ide.impact|只清理缓存与旧日志，插件、项目设置与代码都不在其中；下次启动会按需重建，首次打开可能稍慢。
item.appcache-ide.advice|建议先退出编辑器再清。
item.appcache-media.name|游戏与媒体缓存
item.appcache-media.note|Steam / Epic / Adobe / 剪映的下载与媒体缓存，已安装的游戏和工程文件不受影响
item.appcache-media.impact|只清理下载缓存与媒体缓存，已安装的游戏、工程和素材文件都不在其中；需要时会重新生成。
item.appcache-media.advice|建议先退出对应程序再清。
item.winupdate.name|Windows 更新下载缓存
item.winupdate.note|已下载但尚未安装的更新包，系统会在需要时重新下载
item.winupdate.impact|删除已下载但尚未安装的更新包，Windows 会在需要时重新下载；不影响已装好的更新，也无法卸载更新。
item.winupdate.advice|系统正在安装更新时不要清；空间紧张时清这一项通常能释放 1 GB 以上。
lock.title|有程序正在占用缓存文件
lock.ask|检测到 {0} 正在运行，被占用的文件会被跳过。要不要先关闭这些程序再清理？
lock.ok|关闭并继续
lock.skipped|已取消清理，未产生任何修改
trend.first|首次扫描，下次就能看到空间变化趋势
trend.same|与上次扫描基本持平
trend.down|比上次少 {0}
trend.up|比上次多 {0}，主要来自 {1}
trend.upPlain|比上次多 {0}
trend.who2|{0}、{1}
log.report|复制清理报告
log.reportOk|最近一次清理报告已复制
log.reportNone|还没有清理报告，先清一次再试
big.locked|有 {0} 个文件没删掉，可能正被 {1} 占用；关闭后重试
big.lockedNoProc|有 {0} 个文件没删掉（被占用或无权限）
nav.tools|空间分析
page.tools.sub|目录大小排行、重复文件、无人值守清理与排除规则
tools.tab.space|空间分布
tools.tab.dup|重复文件
tools.tab.auto|无人值守
tools.tab.excl|排除规则
tools.space.idle|选盘符与层级，点「开始分析」；单击条目可在资源管理器打开，列表可滚动
tools.dup.idle|选盘符与最小体积，点「开始查找」；每组默认保留第一个副本
tools.auto.idle|只清低风险项，不弹窗、不联网
tools.excl.idle|每行一个目录，扫描、清理、空间分析与重复文件查找都会跳过
tools.running|正在处理，再点一次按钮可停止
tools.progress|已检查 {0} 个文件 / 目录 {1}
tools.space.d1|1 层目录
tools.space.d2|2 层目录
tools.space.d3|3 层目录
tools.space.run|开始分析
tools.space.done|共 {0} 个目录，单击任意条目可打开（可滚动查看全部）
tools.space.none|没有可统计的目录
tools.space.empty|点「开始分析」查看目录大小排行
tools.dup.run|开始查找
tools.dup.delete|删除选中
tools.dup.colsize|大小
tools.dup.colgroup|组
tools.dup.colpath|路径
tools.dup.done|{0} 组重复，可省 {1}
tools.dup.none|没有找到重复文件
tools.dup.delTitle|确认删除重复副本
tools.dup.delAsk|把 {0} 个文件（{1}）移到回收站？每组保留的第一个副本默认不勾选。
tools.dup.delOk|移到回收站
tools.dup.deleted|已把 {0} 个文件移到回收站
tools.auto.dry|试运行一次
tools.auto.copy|复制计划任务命令
tools.auto.script|生成任务脚本
tools.auto.copied|命令已复制，粘贴到管理员命令行执行
tools.auto.scriptFail|脚本生成失败
tools.auto.info|--autoclean=low 只清低风险目录项，不弹窗、不登录、不联网，结果写到本机 logs 下的 autoclean.log。复制命令或生成脚本后用管理员身份运行一次，即可注册每天 03:00 的计划任务。
tools.auto.nolog|还没有自动清理记录，点「试运行一次」看看会清什么（不会删除）。
tools.auto.dryDone|试运行完成，没有删除任何文件
tools.excl.browse|添加目录…
tools.excl.save|保存规则
tools.excl.pick|选择要排除的目录
tools.excl.count|当前生效 {0} 条
tools.excl.saved|排除规则已保存";

        // ============================================================ 繁體中文
        private const string ZhTw =
@"app.title|DiskMate · C 槽清理助手
app.tagline|C 槽清理助手
nav.clean|清理健檢
nav.big|大檔案
nav.log|日誌
page.clean.sub|先掃描、再勾選：掃描只統計檔案大小，不刪除任何內容
page.big.sub|列出磁碟上的超大檔案，雙擊可開啟所在資料夾；勾選後可直接刪除到資源回收筒
page.log.sub|所有掃描與清理動作的完整記錄，同時寫入本機日誌檔
welcome.title|先掃描，再決定刪什麼
welcome.desc|掃描會把 C 槽上可清理的快取、暫存檔和舊驅動逐項列出，並標註每一項的風險等級與刪除後果。沒有你的勾選，一個檔案都不會刪。
welcome.features|只統計資料  ·  標註風險與後果  ·  勾選後才清理  ·  全程寫入日誌
welcome.start|開始掃描
welcome.hint|掃描只讀取檔案大小，不會刪除、移動或修改任何內容 · 按 F5 也可以開始
scan.title|正在掃描 C 槽
scan.preparing|準備中…
scan.current|正在統計：{0}
scan.cancel|取消掃描
scan.cancelling|正在停止…
scan.cancelled|已取消掃描，未產生任何修改
scan.done|掃描完成：發現 {0} 項可清理內容，合計 {1}
scan.failed|掃描失敗：{0}
work.title|正在清理
work.preparing|準備中…
work.finishing|正在收尾…
work.current|正在清理：{0}
work.hint|清理過程請勿關閉程式，結束後會顯示釋放多少空間
clean.title|確認清理這 {0} 項？
clean.sub|預計釋放 {0} · 刪除後無法復原，請確認下列內容
clean.stay|再看看
clean.go|開始清理
clean.warnHigh|其中 {0} 項高風險：刪除後無法透過任何方式復原。
clean.warnMid|其中 {0} 項中風險：刪除有副作用，請確認已看過說明。
clean.allLow|全部為低風險項目，只包含快取與暫存檔。
clean.tip|清理過程會寫入日誌，可在「日誌」頁查看每一項的結果。
sel.none|未勾選任何項目
sel.some|已選 {0} 項 · {1}
account.entry|登入 / 註冊
item.recycle.note|清空後無法還原
item.hiber.note|關閉後可釋放，副作用是快速啟動失效
item.drivers.note|只保留最新版本，使用中的驅動程式不會被刪
btn.selectLow|全選低風險
btn.selectNone|取消全選
btn.clean|清理選取項目
btn.cleanN|清理選取項目（{0}）
btn.rescan|重新掃描
search.ph|搜尋清理項目
col.name|清理項目
col.cat|類別
col.size|大小
col.risk|風險
empty.none|沒有可清理的內容
empty.filter|沒有符合的項目，換個關鍵字或取消篩選試試
det.title|項目詳情
det.impact|刪除後果
det.advice|建議
det.path|位置
det.add|加入清理
det.remove|取消選取此項
det.open|開啟所在資料夾
det.nothing|未選擇項目
det.hint|在左側點選任一項，這裡會顯示它會刪掉什麼、有什麼後果。
stat.total|可清理總量
stat.low|低風險
stat.mid|中風險
stat.high|高風險
stat.items|{0} 個清理項目
stat.filtering|篩選中
stat.count|{0} 項
risk.low|低風險
risk.mid|中風險
risk.high|高風險
big.btn|掃描大檔案
big.scanning|掃描中…
big.idle|還沒有掃描。點擊「掃描大檔案」列出占用空間最大的檔案。
big.none|沒有找到大於 {0} 的檔案，換個更小的閾值試試。
big.progress|正在掃描… 已檢查 {0:N0} 個檔案，命中 {1} 個
big.done|檢查了 {0:N0} 個檔案，找到 {1} 個大於 {2} 的檔案
big.cancel|掃描已取消
big.revealFail|檔案已不存在，已開啟它所在的資料夾
big.pause|暫停
big.resume|繼續
big.paused|已暫停 · 已檢查 {0:N0} 個檔案，命中 {1} 個
big.busy|正在清理，稍後再掃大檔案
big.open|開啟位置
big.colsize|大小
big.colpath|路徑
big.th100|100 MB 以上
big.th200|200 MB 以上
big.th500|500 MB 以上
big.th1g|1 GB 以上
account.title|DiskMate 帳號
account.sub|登入後可同步偏好設定、接收更新提醒
account.login|登入
account.register|註冊
account.email|電子郵件
account.email.ph|請輸入電子郵件
account.password|密碼
account.login.pass.ph|請輸入密碼
account.captcha|圖形驗證碼
account.captcha.ph|圖片裡的 4 位數字
account.sendcode|取得驗證碼
account.resend|重新取得({0}s)
account.mailcode|信箱驗證碼
account.mailcode.ph|6 位數字
account.mailcode.hint|收不到？檢查垃圾郵件
account.pass.ph|至少 8 位，含字母和數字
account.signup|註冊並登入
account.logged|目前登入帳號
account.logout|登出
account.close|關閉
account.nickname|暱稱
account.nickname.ph|怎麼稱呼你
account.identity|身分
account.identity.student|學生
account.identity.worker|上班族
account.identity.other|其他
account.note|登入狀態保存在本機，刪除 %LOCALAPPDATA%\DiskMate\session.ini 即登出。
account.forgot|忘記密碼？用信箱驗證碼重設
account.newpass|新密碼
account.confirm|確認密碼
account.confirm.ph|再輸入一次新密碼
account.reset.submit|重設密碼並登入
account.reset.back|返回登入
account.reset.sending|正在寄送驗證碼…
account.reset.working|正在重設密碼…
account.reset.done|密碼已重設，已自動登入
account.reset.err.email|請先填寫正確的電子郵件
account.reset.err.code|請填 6 位信箱驗證碼
account.reset.err.weak|密碼至少 8 位，且要含字母和數字
account.reset.err.match|兩次輸入的密碼不一致
account.reset.tip|重設密碼後，其它裝置上的登入會失效。
account.captcha.refresh|圖形驗證碼已更新，請填入 4 位數字後再試
account.captcha.need|請填寫圖片裡的 4 位數字
account.changepass|重設密碼
log.copy|複製全部
log.open|開啟日誌資料夾
log.clear|清空顯示
log.copied|日誌已複製到剪貼簿
toast.cleanDone|清理完成：釋放 {0}，磁碟可用空間增加 {1}
toast.pickNone|還沒有勾選任何項目，先在列表裡點選要清理的內容
toast.lang|介面語言已切換
admin.chipYes|管理員
admin.chipNo|受限權限
admin.yes|已取得管理員權限
admin.no|一般權限（部分項目需管理員）
lastScan.none|本次未掃描
lastScan.prefix|上次掃描 {0}
lang.label|語言
cat.temp|暫存
cat.dev|開發
cat.app|應用程式
cat.browser|瀏覽器
cat.sys|系統
step.temp-user|使用者暫存檔
step.temp-win|系統暫存檔
step.pkg|套件管理器快取
step.dev|Python / .NET / Java 快取
step.crash|當機傾印與錯誤報告
step.updaters|更新器殘留安裝檔
step.chrome|Chrome 快取
step.edge|Edge 快取
step.gfx|圖形與縮圖快取
step.sys|系統預讀與字型快取
step.recycle|資源回收筒
step.hiber|休眠檔案
step.drivers|舊驅動套件（較慢）
item.temp-user.name|使用者暫存檔
item.temp-user.impact|只刪除暫存檔，程式下次執行時會自動重建，不涉及任何個人資料。
item.temp-user.advice|放心刪，建議每次都勾選。
item.temp-win.name|系統暫存檔
item.temp-win.impact|Windows 暫存目錄，系統重新啟動時會自動重建。
item.temp-win.advice|放心刪。
item.npm.name|npm 快取
item.npm.impact|刪除的只是套件快取，下次安裝相依套件會重新下載，不影響已安裝的專案。
item.npm.advice|放心刪；網路不好時建議保留。
item.yarn.name|Yarn 快取
item.yarn.impact|只是相依套件快取，重新安裝時會重新下載。
item.yarn.advice|放心刪。
item.pnpm.name|pnpm 快取
item.pnpm.impact|只是相依套件快取，重新安裝時會重新下載。
item.pnpm.advice|放心刪。
item.pip.name|pip 快取
item.pip.impact|Python 套件下載快取，重新安裝時會再下載。
item.pip.advice|放心刪。
item.nuget.name|NuGet 套件快取
item.nuget.impact|.NET 套件快取，還原專案時會重新下載。
item.nuget.advice|放心刪；離線環境建議保留。
item.gradle.name|Gradle 快取
item.gradle.impact|Java 建置快取，下次建置會重新下載。
item.gradle.advice|放心刪；經常建置的專案可保留。
item.npminstall.name|npm tarball 快取
item.npminstall.impact| scaff 下載的套件壓縮檔，再次安裝時會重新取得。
item.npminstall.advice|放心刪。
item.crash.name|當機傾印
item.crash.impact|程式當機時產生的傾印檔，只在排查當機問題時有價值。
item.crash.advice|放心刪，除非你正在排查某個軟體的當機。
item.updaters.name|更新器殘留安裝檔
item.updaters.impact|各軟體下載的安裝檔，安裝完成後就不再使用。
item.updaters.advice|放心刪。
item.thumb.name|縮圖 / 圖示快取
item.thumb.impact|縮圖與圖示快取，檔案總管會視需要重建，首次開啟圖片資料夾會稍慢。
item.thumb.advice|放心刪。
item.d3d.name|DirectX 著色器快取
item.d3d.impact|顯示卡著色器快取，遊戲或繪圖程式重新啟動後會重建。
item.d3d.advice|放心刪；刪後首次進遊戲可能稍慢。
item.prefetch.name|預讀檔案（Prefetch）
item.prefetch.impact|系統預讀記錄，刪除後常用程式首次啟動會慢一點，之後自動重建。
item.prefetch.advice|可以刪，但效益通常不大。
item.fontcache.name|字型快取
item.fontcache.impact|字型快取，系統會視需要重建，個別軟體首次顯示字型可能稍慢。
item.fontcache.advice|放心刪。
item.chrome.name|Chrome 快取
item.chrome.impact|清除網頁快取。書籤、密碼、登入狀態不受影響；離線網頁需重新載入。
item.chrome.advice|先完全關閉瀏覽器再清，否則被占用的檔案會被略過。
item.edge.name|Edge 快取
item.edge.impact|清除網頁快取。書籤、密碼、登入狀態不受影響；離線網頁需重新載入。
item.edge.advice|先完全關閉瀏覽器再清。
item.drivers.name|舊驅動套件（{0} 個重複版本）
item.drivers.impact|刪除同型號驅動的歷史版本，每個驅動保留最新版。刪除後無法回復，正在使用的驅動會被系統拒絕。
item.drivers.advice|空間吃緊時清。清完建議重新開機，確認顯示與音效正常。
item.hiber.name|休眠檔案 hiberfil.sys
item.hiber.impact|關閉休眠後無法使用「休眠」，同時「快速啟動」失效，開機會慢幾秒。
item.hiber.advice|不用休眠的機器可以關，隨時能再開啟。
item.recycle.name|資源回收筒
item.recycle.impact|資源回收筒裡的檔案將被永久刪除，無法透過任何方式復原。
item.recycle.advice|清空前先開啟資源回收筒，確認裡面沒有你還在找的檔案。
item.appcache-im.name|即時通訊快取
item.appcache-im.note|QQ / 釘釘 / 飛書 / 企業微信的快取目錄，不含聊天記錄與帳號資料
item.appcache-im.impact|只清理白名單裡的快取目錄，聊天記錄、帳號資料、設定與專案檔都不在其中；應用程式下次啟動會依需求重建快取。
item.appcache-im.advice|建議先結束對應應用程式再清，否則被佔用的檔案會被略過。
item.appcache-browser.name|其它瀏覽器快取
item.appcache-browser.note|Firefox / Brave / Opera / Vivaldi 的網頁快取；書籤、密碼、登入狀態不受影響
item.appcache-browser.impact|只清理白名單裡的快取目錄，書籤、密碼與登入狀態不受影響；離線網頁和部分圖片需要重新載入。
item.appcache-browser.advice|建議先完全結束瀏覽器再清，否則被佔用的檔案會被略過。
item.appcache-ide.name|編輯器與 IDE 快取
item.appcache-ide.note|VS Code / JetBrains / Android Studio 的快取與舊日誌，外掛與專案設定不受影響
item.appcache-ide.impact|只清理快取與舊日誌，外掛、專案設定與程式碼都不在其中；下次啟動會依需求重建，首次開啟可能稍慢。
item.appcache-ide.advice|建議先結束編輯器再清。
item.appcache-media.name|遊戲與媒體快取
item.appcache-media.note|Steam / Epic / Adobe / 剪映的下載與媒體快取，已安裝的遊戲和專案檔不受影響
item.appcache-media.impact|只清理下載快取與媒體快取，已安裝的遊戲、專案和素材檔都不在其中；需要時會重新產生。
item.appcache-media.advice|建議先結束對應程式再清。
item.winupdate.name|Windows 更新下載快取
item.winupdate.note|已下載但尚未安裝的更新套件，系統會在需要時重新下載
item.winupdate.impact|刪除已下載但尚未安裝的更新套件，Windows 會在需要時重新下載；不影響已裝好的更新，也無法解除安裝更新。
item.winupdate.advice|系統正在安裝更新時不要清；空間緊張時清這一項通常能釋放 1 GB 以上。
lock.title|有程式正在佔用快取檔案
lock.ask|偵測到 {0} 正在執行，被佔用的檔案會被略過。要不要先關閉這些程式再清理？
lock.ok|關閉並繼續
lock.skipped|已取消清理，未產生任何修改
trend.first|首次掃描，下次就能看到空間變化趨勢
trend.same|與上次掃描基本持平
trend.down|比上次少 {0}
trend.up|比上次多 {0}，主要來自 {1}
trend.upPlain|比上次多 {0}
trend.who2|{0}、{1}
log.report|複製清理報告
log.reportOk|最近一次清理報告已複製
log.reportNone|還沒有清理報告，先清一次再試
big.locked|有 {0} 個檔案沒刪掉，可能正被 {1} 佔用；關閉後重試
big.lockedNoProc|有 {0} 個檔案沒刪掉（被佔用或無權限）
nav.tools|空間分析
page.tools.sub|目錄大小排行、重複檔案、無人值守清理與排除規則
tools.tab.space|空間分佈
tools.tab.dup|重複檔案
tools.tab.auto|無人值守
tools.tab.excl|排除規則
tools.space.idle|選磁碟與層級，點「開始分析」；單擊項目可在檔案總管開啟，清單可捲動
tools.dup.idle|選磁碟與最小體積，點「開始尋找」；每組預設保留第一個副本
tools.auto.idle|只清低風險項目，不彈窗、不連網
tools.excl.idle|每行一個目錄，掃描、清理、空間分析與重複檔案尋找都會跳過
tools.running|正在處理，再點一次按鈕可停止
tools.progress|已檢查 {0} 個檔案 / 目錄 {1}
tools.space.d1|1 層目錄
tools.space.d2|2 層目錄
tools.space.d3|3 層目錄
tools.space.run|開始分析
tools.space.done|共 {0} 個目錄，單擊任意項目可開啟（可捲動查看全部）
tools.space.none|沒有可統計的目錄
tools.space.empty|點「開始分析」查看目錄大小排行
tools.dup.run|開始尋找
tools.dup.delete|刪除選取
tools.dup.colsize|大小
tools.dup.colgroup|組
tools.dup.colpath|路徑
tools.dup.done|{0} 組重複，可省 {1}
tools.dup.none|沒有找到重複檔案
tools.dup.delTitle|確認刪除重複副本
tools.dup.delAsk|把 {0} 個檔案（{1}）移到資源回收筒？每組保留的第一個副本預設不勾選。
tools.dup.delOk|移到資源回收筒
tools.dup.deleted|已把 {0} 個檔案移到資源回收筒
tools.auto.dry|試跑一次
tools.auto.copy|複製排程命令
tools.auto.script|產生排程腳本
tools.auto.copied|命令已複製，貼到管理員命令列執行
tools.auto.scriptFail|腳本產生失敗
tools.auto.info|--autoclean=low 只清低風險目錄項，不彈窗、不登入、不連網，結果寫到本機 logs 下的 autoclean.log。複製命令或產生腳本後以管理員身分執行一次，即可註冊每天 03:00 的排程工作。
tools.auto.nolog|還沒有自動清理紀錄，點「試跑一次」看看會清什麼（不會刪除）。
tools.auto.dryDone|試跑完成，沒有刪除任何檔案
tools.excl.browse|新增目錄…
tools.excl.save|儲存規則
tools.excl.pick|選擇要排除的目錄
tools.excl.count|目前生效 {0} 條
tools.excl.saved|排除規則已儲存";

        // ============================================================ English
        private const string En =
@"app.title|DiskMate · C: Drive Cleanup
app.tagline|C: drive cleanup tool
nav.clean|Scan & Clean
nav.big|Large Files
nav.log|Log
page.clean.sub|Scanning measures sizes only — it never deletes anything.
page.big.sub|Biggest files on the chosen drive; double-click opens the folder.
page.log.sub|Full record of every scan and cleanup, mirrored to a local log file.
welcome.title|Scan first, decide later
welcome.desc|A scan lists the caches, temp files and old drivers on your C: drive one by one, with a risk level and the exact consequence of deleting each one. Nothing is removed until you tick it.
welcome.features|Measures only  ·  Risk and consequences  ·  Clean only what you pick  ·  Everything logged
welcome.start|Start scan
welcome.hint|Scanning only reads file sizes. Nothing is deleted, moved or modified. F5 also works.
scan.title|Scanning C: drive
scan.preparing|Preparing…
scan.current|Measuring: {0}
scan.cancel|Cancel scan
scan.cancelling|Stopping…
scan.cancelled|Scan cancelled. Nothing was changed.
scan.done|Scan complete: {0} items, {1} in total
scan.failed|Scan failed: {0}
work.title|Cleaning
work.preparing|Preparing…
work.finishing|Wrapping up…
work.current|Cleaning: {0}
work.hint|Keep this window open. You will see how much space was freed when it finishes.
clean.title|Clean these {0} items?
clean.sub|About {0} will be freed · Deleting cannot be undone, please review the list
clean.stay|Go back
clean.go|Start cleanup
clean.warnHigh|{0} of them are high risk: deleted data cannot be recovered in any way.
clean.warnMid|{0} of them are medium risk: deletion has side effects. Please read the notes.
clean.allLow|All items are low risk: caches and temporary files only.
clean.tip|Every step is written to the log, which you can review on the Log page.
sel.none|Nothing selected
sel.some|{0} chosen · {1}
account.entry|Sign in / Sign up
item.recycle.note|Emptying it is permanent — there is no undo
item.hiber.note|Disabling hibernation frees the space; Fast Startup stops working
item.drivers.note|Only older duplicates are removed; drivers in use are untouched
btn.selectLow|Select low risk
btn.selectNone|Clear selection
btn.clean|Clean selected
btn.cleanN|Clean selected ({0})
btn.rescan|Rescan
search.ph|Search items
col.name|Item
col.cat|Category
col.size|Size
col.risk|Risk
empty.none|Nothing to clean
empty.filter|No matching items. Try another keyword or clear the filter.
det.title|Item details
det.impact|What happens
det.advice|Advice
det.path|Location
det.add|Add to cleanup
det.remove|Remove from cleanup
det.open|Open folder
det.nothing|No item selected
det.hint|Pick any item on the left to see what it deletes and what the consequences are.
stat.total|Cleanable
stat.low|Low risk
stat.mid|Medium risk
stat.high|High risk
stat.items|{0} items
stat.filtering|Filtering
stat.count|{0} items
risk.low|Low
risk.mid|Medium
risk.high|High
big.btn|Scan large files
big.scanning|Scanning…
big.idle|Not scanned yet. Click ""Scan large files"" to list the biggest files.
big.none|No files larger than {0}. Try a lower threshold.
big.progress|Scanning… {0:N0} files checked, {1} found
big.done|Checked {0:N0} files, found {1} larger than {2}
big.cancel|Scan cancelled
big.revealFail|That file is gone - opened its folder instead
big.pause|Pause
big.resume|Resume
big.paused|Paused - {0:N0} files checked, {1} found
big.busy|Cleanup is running, try again afterwards
big.open|Reveal
big.colsize|Size
big.colpath|Path
big.th100|Larger than 100 MB
big.th200|Larger than 200 MB
big.th500|Larger than 500 MB
big.th1g|Larger than 1 GB
account.title|DiskMate Account
account.sub|Sign in to sync your preferences and get update notices
account.login|Sign in
account.register|Sign up
account.email|Email
account.email.ph|Enter your email
account.password|Password
account.login.pass.ph|Enter your password
account.captcha|Image code
account.captcha.ph|4 digits in the image
account.sendcode|Send code
account.resend|Resend({0}s)
account.mailcode|Email code
account.mailcode.ph|6 digits
account.mailcode.hint|Check your spam folder
account.pass.ph|8+ chars with letters and digits
account.signup|Sign up & sign in
account.logged|Signed in as
account.logout|Sign out
account.close|Close
account.nickname|Nickname
account.nickname.ph|What should we call you
account.identity|You are
account.identity.student|Student
account.identity.worker|Worker
account.identity.other|Other
account.note|Login state is stored locally. Delete %LOCALAPPDATA%\DiskMate\session.ini to sign out.
account.forgot|Forgot your password? Reset it by email
account.newpass|New password
account.confirm|Confirm password
account.confirm.ph|Type the new password again
account.reset.submit|Reset password & sign in
account.reset.back|Back to sign in
account.reset.sending|Sending code…
account.reset.working|Resetting password…
account.reset.done|Password reset. You are signed in.
account.reset.err.email|Enter a valid email first
account.reset.err.code|Enter the 6-digit code
account.reset.err.weak|8+ chars with letters and digits
account.reset.err.match|The two passwords do not match
account.reset.tip|Resetting the password signs you out on other devices.
account.captcha.refresh|Captcha refreshed. Enter the 4 digits above and try again.
account.captcha.need|Enter the 4 digits shown in the image
account.changepass|Reset password
log.copy|Copy all
log.open|Open log folder
log.clear|Clear view
log.copied|Log copied to clipboard
toast.cleanDone|Cleanup finished: {0} freed, {1} more free space
toast.pickNone|Nothing is selected yet. Tick the items you want to clean first.
toast.lang|Interface language changed
admin.chipYes|Admin
admin.chipNo|Limited
admin.yes|Running as administrator
admin.no|Standard user (some items need admin)
lastScan.none|Not scanned yet
lastScan.prefix|Last scan {0}
lang.label|Language
cat.temp|Temp
cat.dev|Dev
cat.app|Apps
cat.browser|Browser
cat.sys|System
step.temp-user|User temp files
step.temp-win|System temp files
step.pkg|Package manager caches
step.dev|Python / .NET / Java caches
step.crash|Crash dumps and reports
step.updaters|Leftover installers
step.chrome|Chrome cache
step.edge|Edge cache
step.gfx|Graphics and thumbnail caches
step.sys|Prefetch and font cache
step.recycle|Recycle Bin
step.hiber|Hibernation file
step.drivers|Old driver packages (slow)
item.temp-user.name|User temp files
item.temp-user.impact|Only temporary files are removed. Programs recreate them on the next run; no personal data is involved.
item.temp-user.advice|Safe to delete, tick it every time.
item.temp-win.name|System temp files
item.temp-win.impact|Windows temp folder. Windows recreates these files automatically.
item.temp-win.advice|Safe to delete.
item.npm.name|npm cache
item.npm.impact|Only package caches. Dependencies are re-downloaded next time, which is slower but does not break installed projects.
item.npm.advice|Safe to delete; keep it on a poor connection.
item.yarn.name|Yarn cache
item.yarn.impact|Dependency cache only, re-downloaded on the next install.
item.yarn.advice|Safe to delete.
item.pnpm.name|pnpm cache
item.pnpm.impact|Dependency cache only, re-downloaded on the next install.
item.pnpm.advice|Safe to delete.
item.pip.name|pip cache
item.pip.impact|Downloaded Python packages, fetched again on the next install.
item.pip.advice|Safe to delete.
item.nuget.name|NuGet package cache
item.nuget.impact|.NET package cache, restored again when building.
item.nuget.advice|Safe to delete; keep it for offline work.
item.gradle.name|Gradle cache
item.gradle.impact|Java build cache, downloaded again on the next build.
item.gradle.advice|Safe to delete; keep it for frequent builds.
item.npminstall.name|npm tarball cache
item.npminstall.impact|Archived packages downloaded by scaffolding tools, fetched again when needed.
item.npminstall.advice|Safe to delete.
item.crash.name|Crash dumps
item.crash.impact|Dumps created when programs crash. Only useful while diagnosing a crash.
item.crash.advice|Safe to delete unless you are debugging a crash right now.
item.updaters.name|Leftover installers
item.updaters.impact|Installers downloaded by applications and never needed again.
item.updaters.advice|Safe to delete.
item.thumb.name|Thumbnail and icon cache
item.thumb.impact|Rebuilt on demand by Explorer; the first open of a photo folder may be slightly slower.
item.thumb.advice|Safe to delete.
item.d3d.name|DirectX shader cache
item.d3d.impact|GPU shader cache, regenerated when games or graphics apps restart.
item.d3d.advice|Safe to delete; the first game launch may be slower.
item.prefetch.name|Prefetch data
item.prefetch.impact|Startup hints for frequently used programs. The first launch after deletion is slower, then it rebuilds itself.
item.prefetch.advice|Can be deleted, but the gain is usually small.
item.fontcache.name|Font cache
item.fontcache.impact|System font cache, rebuilt on demand. Some apps may be briefly slower to draw text.
item.fontcache.advice|Safe to delete.
item.chrome.name|Chrome cache
item.chrome.impact|Web cache only. Bookmarks, passwords and sign-in state are untouched; offline pages need a reload.
item.chrome.advice|Close Chrome completely first, otherwise locked files are skipped.
item.edge.name|Edge cache
item.edge.impact|Web cache only. Bookmarks, passwords and sign-in state are untouched; offline pages need a reload.
item.edge.advice|Close Edge completely first.
item.drivers.name|Old driver packages ({0} duplicates)
item.drivers.impact|Removes older versions of the same driver and keeps the newest one. This cannot be rolled back; drivers in use are refused by Windows.
item.drivers.advice|Clean when space is tight, then reboot once to confirm display and audio.
item.hiber.name|Hibernation file hiberfil.sys
item.hiber.impact|Disables Hibernate and Fast Startup, so booting takes a few seconds longer.
item.hiber.advice|Fine on desktops that never hibernate; reversible at any time.
item.recycle.name|Recycle Bin
item.recycle.impact|Files in the Recycle Bin are deleted permanently and cannot be recovered.
item.recycle.advice|Open the Recycle Bin first and make sure nothing there is still needed.
item.appcache-im.name|Messaging app caches
item.appcache-im.note|Cache folders of QQ, DingTalk, Lark and WeCom; chat history and account data are excluded
item.appcache-im.impact|Only whitelisted cache folders are cleaned. Chat history, account data, settings and project files are never included; apps rebuild the cache on next launch.
item.appcache-im.advice|Close the apps first, otherwise locked files are skipped.
item.appcache-browser.name|Other browser caches
item.appcache-browser.note|Web caches of Firefox, Brave, Opera and Vivaldi; bookmarks, passwords and sign-in state are untouched
item.appcache-browser.impact|Only whitelisted cache folders are cleaned. Bookmarks, passwords and sign-in state are untouched; offline pages and some images need a reload.
item.appcache-browser.advice|Close the browser completely first, otherwise locked files are skipped.
item.appcache-ide.name|Editor and IDE caches
item.appcache-ide.note|Caches and old logs of VS Code, JetBrains and Android Studio; extensions and project settings are untouched
item.appcache-ide.impact|Only caches and old logs are cleaned. Extensions, project settings and source files are never included; the first launch after cleaning may be a bit slower.
item.appcache-ide.advice|Close the editor first.
item.appcache-media.name|Game and media caches
item.appcache-media.note|Download and media caches of Steam, Epic, Adobe and CapCut; installed games and project files are untouched
item.appcache-media.impact|Only download and media caches are cleaned. Installed games, projects and source assets are never included; they are regenerated when needed.
item.appcache-media.advice|Close the corresponding app first.
item.winupdate.name|Windows Update download cache
item.winupdate.note|Update packages downloaded but not installed yet; Windows re-downloads them when needed
item.winupdate.impact|Removes downloaded-but-not-installed update packages; Windows re-downloads them when needed. Already installed updates are unaffected and cannot be uninstalled this way.
item.winupdate.advice|Do not clean while Windows is installing updates. Usually frees 1 GB or more when space is tight.
lock.title|An app is holding cache files
lock.ask|{0} is running, so locked files would be skipped. Close these apps before cleaning?
lock.ok|Close and continue
lock.skipped|Cleaning cancelled, nothing was changed
trend.first|First scan - the next one will show how space changed
trend.same|About the same as last scan
trend.down|{0} less than last scan
trend.up|{0} more than last scan, mostly from {1}
trend.upPlain|{0} more than last scan
trend.who2|{0}, {1}
log.report|Copy cleanup report
log.reportOk|Latest cleanup report copied
log.reportNone|No cleanup report yet - run a cleanup first
big.locked|{0} files could not be deleted, possibly held by {1}; close them and retry
big.lockedNoProc|{0} files could not be deleted (locked or no permission)
nav.tools|Space analysis
page.tools.sub|Directory sizes, duplicates, unattended cleanup and exclusions
tools.tab.space|Space map
tools.tab.dup|Duplicates
tools.tab.auto|Auto clean
tools.tab.excl|Exclusions
tools.space.idle|Pick a drive and depth, then Start. Click a row to open it in Explorer; the list scrolls.
tools.dup.idle|Pick a drive and minimum size, then Find. The first copy in each group is kept.
tools.auto.idle|Low-risk items only, no dialogs and no network calls
tools.excl.idle|One directory per line. Scan, cleanup, space map and duplicate search all skip them.
tools.running|Working - click the button again to stop
tools.progress|{0} files checked / {1} dirs
tools.space.d1|Depth 1
tools.space.d2|Depth 2
tools.space.d3|Depth 3
tools.space.run|Start analysis
tools.space.done|{0} directories - click any row to open (scroll for the full list)
tools.space.none|No directories to measure
tools.space.empty|Click Start analysis to see the directory size ranking
tools.dup.run|Find duplicates
tools.dup.delete|Delete selected
tools.dup.colsize|Size
tools.dup.colgroup|Group
tools.dup.colpath|Path
tools.dup.done|{0} duplicate groups, {1} reclaimable
tools.dup.none|No duplicates found
tools.dup.delTitle|Delete duplicate copies
tools.dup.delAsk|Move {0} files ({1}) to the Recycle Bin? The first copy of each group is never checked by default.
tools.dup.delOk|Move to Recycle Bin
tools.dup.deleted|Moved {0} files to the Recycle Bin
tools.auto.dry|Dry run
tools.auto.copy|Copy task command
tools.auto.script|Write task script
tools.auto.copied|Command copied - paste it into an admin command prompt
tools.auto.scriptFail|Could not write the script
tools.auto.info|--autoclean=low clears only low-risk directories, with no windows, no login and no network calls. Results go to autoclean.log in the local logs folder. Copy the command or write the script, then run it once as admin to register a daily 03:00 task.
tools.auto.nolog|No auto-clean log yet. Use Dry run to preview what would be cleaned (nothing is deleted).
tools.auto.dryDone|Dry run finished - nothing was deleted
tools.excl.browse|Add a folder...
tools.excl.save|Save rules
tools.excl.pick|Choose a folder to exclude
tools.excl.count|{0} rules active
tools.excl.saved|Exclusion rules saved";
    }
}
