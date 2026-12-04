# 飞书录屏快捷键失效：根因与三个方案 {#feishu-hotkey-diagnosis}

结论：问题出在**全局抢注**——某个提权程序注册了 `Alt+Shift+R`，系统把按键先交给它，窗口作用域的飞书永远收不到。ScreenKeys 与飞书本身都正常。解决办法是换一个没人抢的组合（推荐），或让占用者腾出这个键。

- ScreenKeys 侧全链路正常：激活飞书成功（日志 `fg=飞书`），键发送成功（`sent=6 err=0`）。
- 飞书确实不是全局热键：挂起全部 14 个飞书进程后 `Alt+Shift+R` 仍被占用，飞书从未注册它（你的判断正确）。
- `Alt+Shift+R` 被某进程全局注册（错误码 1409），已排查 100+ 进程，只剩两个拒绝访问的提权进程是嫌疑。
- 注入键在飞书前台送达后飞书无反应，与"按键被全局持有者吃掉"完全一致。

@answer scope="Windows 11 · 飞书 8.7 · 2026-11-25 排查 · 冻结探测均为挂起-探测-立即恢复"
@meta locale=zh-CN

## 证据链 {#evidence}

| 实验 | 结果 | 说明 |
| --- | --- | --- |
| ScreenKeys 发送日志 | `fg=飞书` + `sent=6 err=0` | 激活与发送都成功 {good:ScreenKeys 正常} |
| 探测 `Alt+Shift+R` 注册 | 1409 已被占用 | 对照组 `Alt+Shift+F10` 空闲 {good:探测有效} |
| 挂起 14 个飞书进程再探测 | 仍被占用 | 飞书**没有**全局注册此键 {good:窗口作用域确认} |
| 挂起 100+ 进程分三批 | 全部仍被占用 | 微信、讯飞、搜狗、钉钉、豆包、NVIDIA 等均排除 |
| 飞书前台 + 注入送达 | 飞书无反应 | 按键在到达飞书前已被吃掉 |
| 剩余无法挂起的进程 | 2 个提权进程 | 持有者就藏在这里 |

@callout id=suspects level=warning title="两个提权嫌疑（拒绝冻结，无法直接验证）"
- `KeyPodCIBENT_Svr`——企业终端管控软件（`C:\Program Files (x86)\SZRA\CIB ENT KeyPod\`），名字就带按键管控，头号嫌疑。
- `GameViewerServer`——GameViewer 远程工具的服务端进程。

## 三个方案怎么选 {#options}

| 方案 | 做法 | 成本 | 结论 |
| --- | --- | --- | --- |
| B 换键 | 飞书设置里把录屏改成空闲组合（`Alt+Shift+F` / `Alt+Shift+X` / `Alt+Shift+Q` 等），ScreenKeys 按钮同步改 | 你改飞书 10 秒 + 我改配置 | {good:推荐} |
| A 让键 | 关掉 KeyPod 或 GameViewer 对 `Alt+Shift+R` 的占用 | 取决于你能否动企业软件 | {caution:看权限} |
| C 换工具 | 录屏按钮改回系统 `Win+Shift+R`（剪取工具，真全局） | 我改配置 1 分钟 | {good:保底} |

@callout id=next level=note title="选定后我来收尾"
方案 B 选定组合后，我更新 `ShortcutCatalog` 默认值与迁移、按钮 ToolTip，激活飞书的逻辑已经就位（上一任务完成），改完直接验收。
