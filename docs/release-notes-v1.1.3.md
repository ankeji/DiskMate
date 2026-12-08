## DiskMate v1.1.3

### 中文

这一版补上「忘记密码」——之前忘了密码就只能重装或找客服，现在在登录页就能自己找回来。

1. **登录页新增「忘记密码？用邮箱验证码重置」**：在登录按钮下方单独一行，不用先登录也能点
2. **重置流程只要三步**：填注册邮箱 → 收 6 位验证码 → 设新密码（两次输入一致，至少 8 位且含字母和数字），提交后**直接登录**，不用再登一遍
3. **验证码有冷却和图形码**：60 秒内不能重复获取；同一邮箱请求过于频繁时会出现 4 位图形码，防止被人刷邮件
4. **重置后旧登录失效**：其它设备上的登录状态会被吊销，若发现账号异常，改密码就是最快的止损方式
5. **已登录用户也能改**：登录后的账号页保留「重置密码」入口，邮箱会自动填好，方便定期换密码
6. 界面全量中英（含繁体）文案，按钮宽度按语言自适应，英文界面不截断

> 服务端接口沿用 `/api/auth/send-code`（purpose=reset）与 `/api/auth/reset-password`，老版本后端也能配合使用，无需额外升级。

### English

This release adds "forgot password". Before, forgetting your password meant reinstalling or emailing support — now you can recover it right from the sign-in screen.

1. **New "Forgot your password? Reset it by email" entry** on the sign-in screen, on its own line under the sign-in button — no need to be signed in to use it
2. **Three steps**: enter your registered email → enter the 6-digit code → set a new password (typed twice, 8+ characters with letters and digits). You are **signed in automatically** when it succeeds
3. **Cooldown and captcha**: you cannot request a code twice within 60 seconds, and a 4-digit image captcha appears if requests for the same mailbox come too fast, so nobody can use it to spam you
4. **Old sessions are revoked**: resetting the password signs you out everywhere else — the fastest way to cut off a compromised account
5. **Signed-in users can change it too**: the account page keeps a "Reset password" entry with your email pre-filled, handy for rotating passwords now and then
6. Fully localized (Simplified / Traditional Chinese and English) with language-aware button widths, so nothing is truncated in English

> It uses the existing `/api/auth/send-code` (purpose=reset) and `/api/auth/reset-password` endpoints, so it works with the current backend — no server upgrade required.
