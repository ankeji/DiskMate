## DiskMate v1.1.4

### 中文

这一版回答一个老问题：**C 盘到底被谁吃掉了**，同时把日常清理变得更省心。左侧新增「空间分析」页，扫描覆盖面扩到常见应用缓存，清理前会帮你处理占用进程，每次扫描和清理都会留下可查的记录。

1. **新增「空间分析」页**，四个标签，全部纯本地、不要求登录：
   - **空间分布**：后序遍历算出目录子树大小，画出目录大小横条排行。不跳过 `C:\Windows`（只读、忽略权限异常）、不跟进符号链接，能看到 C 盘真实构成；列表可滚动，单击任意条目即可在资源管理器打开，方向键 / PageUp / PageDown / 回车同样可用。
   - **重复文件**：按大小分组 → 头尾 64KB SHA256 → 全文件 SHA256 三级收敛，内容完全相同才算重复。硬链接、符号链接、系统目录、排除目录一律跳过；每组默认保留第一个副本、其余勾选，删除一律进回收站。
   - **无人值守**：`--autoclean=low` 只清低风险纯目录项，不弹窗、不联网、不登录；`--autoclean=dry` 只统计不删除。页面可试运行、复制 schtasks 命令或生成脚本来注册每天 03:00 的任务计划，结果只写本机 `logs\autoclean.log`。
   - **排除规则**：每行一个目录写进 `settings.ini` 的 `exclude.paths`，对清理体检、大文件、空间分布、重复文件和无人值守统一生效，公司项目的 `node_modules` 之类可以永久排除。
2. **通用应用缓存扫描器**：在 Chrome / Edge 和各类开发者缓存之外，新增一份已知应用缓存白名单，覆盖 QQ、钉钉、飞书、企业微信、其它 Chromium 浏览器、VS Code、JetBrains、Steam / Epic、Adobe、Docker / WSL 等，只认明确的 `Cache` / `Code Cache` / `GPUCache` / `cache2` / `Media Cache` 目录名，不碰聊天记录、配置和账号数据。同时补上 `C:\Windows\SoftwareDistribution\Download` 更新下载缓存（README 提过、但清理体检里一直缺的一项）。新项一律中风险、默认不勾选。
3. **占用进程检测通用化**：把微信专清里「检测占用 → 提示关闭 → 一键结束 → 自动重试」抽成公共组件。清理体检在确认框之前检查勾选项挂的进程；大文件删除失败时只给诊断（可能由谁占用），**不主动杀进程**，避免误伤正在编辑的文档。
4. **扫描历史趋势 + 结构化清理报告**：每次扫描把结果写进本机 `history.txt`（最多 60 条，不上传），结果页副标题会显示「比上次多 2.3 GB，主要来自 npm 缓存、VS Code 缓存」；清理完成生成 `logs\clean-report-*.txt`（逐项预计/实际释放、目录清单、失败与跳过），日志页新增「复制清理报告」按钮。
5. 微信收款码更新为「两钱十八钱五 (**吉)」，赞助弹窗与文档里的组合码截图同步更新。
6. 简 / 繁 / 英三语文案齐全（本轮新增 72 条词条），按钮宽度按语言自适应。

> 新功能延续原有原则：**先扫给你看、由你勾选**，只删进回收站，不新增开机自启、不常驻托盘；无人值守需要你显式开启。所有数据留在本机，不上传。

### English

This release answers the question everyone eventually asks: **what is actually eating my C: drive** — and makes routine cleanup less of a chore. A new "Space analysis" page joins the sidebar, cache coverage expands to everyday apps, locked processes are handled for you, and every scan and cleanup leaves a record you can inspect.

1. **New "Space analysis" page** with four tabs. All of them are purely local and require no sign-in:
   - **Space map**: a post-order walk computes each directory's subtree size and draws a horizontal bar ranking. Unlike the big-file page, it does not skip `C:\Windows` (read-only, permission errors swallowed) and never follows reparse points, so you see the real shape of the drive. The list scrolls; click any row to open it in Explorer, or use arrow keys / PageUp / PageDown / Enter.
   - **Duplicates**: group by size → hash the first and last 64 KB with SHA256 → hash the whole file. Only byte-identical files count. Hard links, symlinks, system folders and excluded paths are skipped; the first copy of each group is kept by default and the rest are checked for deletion, always via the Recycle Bin.
   - **Auto clean**: `--autoclean=low` clears only low-risk directory items with no dialogs, no network calls and no login; `--autoclean=dry` only reports. The page can dry-run, copy a schtasks command or write a script to register a daily 03:00 task. Results go only to the local `logs\autoclean.log`.
   - **Exclusions**: one directory per line, stored in `exclude.paths` in `settings.ini` and applied to the health scan, big files, space map, duplicate search and auto clean alike — handy for permanently excluding a work project's `node_modules`.
2. **General app-cache scanner**: beyond Chrome / Edge and the developer caches already covered, a whitelist of known app cache paths now covers QQ, DingTalk, Lark, WeCom, other Chromium browsers, VS Code, JetBrains, Steam / Epic, Adobe and Docker / WSL. It only matches explicit `Cache`, `Code Cache`, `GPUCache`, `cache2` or `Media Cache` folders — never chat history, config or account data. It also adds the Windows Update download cache at `C:\Windows\SoftwareDistribution\Download`, a gap the README mentioned but the scan never actually covered. New items are medium risk and unchecked by default.
3. **Shared locked-process guard**: the WeChat cleaner's "detect → prompt → terminate → retry" flow is now shared. The health scan checks processes attached to your selection before the confirmation dialog; if big-file deletion fails it only reports a likely locker and **never kills anything**, so an open document is safe.
4. **Scan history & structured cleanup report**: every scan appends to a local `history.txt` (up to 60 entries, never uploaded), and the results page subtitle can say "2.3 GB more than last time, mostly npm cache and VS Code cache". Each cleanup writes `logs\clean-report-*.txt` with per-item estimated/actual savings, directory lists and failures, plus a "Copy cleanup report" button on the log page.
5. The WeChat donation QR code has been updated, along with the combined QR screenshots used in the docs.
6. Full Simplified / Traditional Chinese and English copy (72 new strings this round) with language-aware button widths.

> The principles are unchanged: **scan first, you decide what to delete**, deletion goes to the Recycle Bin, no startup hooks and no tray resident. Auto clean is opt-in. All of this stays on your machine — nothing is uploaded.
