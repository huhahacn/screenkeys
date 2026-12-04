# 飞书录屏按钮：已证实事实与下一步 {#feishu-record-final}

慢速注入也不起作用。**问题已定位在飞书侧**（不是 ScreenKeys 的发送方式），继续在 ScreenKeys 里调按键节奏没有意义。

- `WindowActivator` 激活飞书成功：日志 `fg=飞书`。
- 慢速注入时序正确：`Alt↓ → 60ms → Shift↓ → 60ms+120ms → R↓ → 逆序释放`，全程 `fg=飞书`，`elapsed=439ms`。
- 飞书仍无录屏覆盖层出现。键已经按人手节奏送达飞书窗口，仍不触发。

@answer scope="ScreenKeys 飞书录屏按钮 · 2026-11-25 · 三次方案（前台激活 / 瞬时注入 / 慢速注入）均已实测"
@meta locale=zh-CN

## 为什么能确定是飞书侧 {#why}

| 可能性 | 排除依据 |
| --- | --- |
| 键没发出 | 日志 6 次 `SendInput` 全部 `sent=1 err=0` {bad:已排除} |
| 前台不是飞书 | 每次 `fg=飞书` {bad:已排除} |
| 节奏太快 Electron 不认 | 慢速 439ms 逐键送达，仍无反应 {bad:已排除} |
| 飞书没在跑 | 13 个 Feishu 进程在跑 {bad:已排除} |
| 飞书快捷键不是 Alt+Shift+R | 你手动按键在飞书界面能触发，但电脑全局别的窗口按无效 {good:待你在飞书设置里确认绑定仍是这个} |

剩下的可能是：飞书当前会话禁用了该快捷键、改了绑定，或录制功能要走特定入口。也可能飞书过滤了 SendInput 合成键，只认硬件扫描码。

## 三个选择 {#options}

| 方案 | 做法 | 评价 |
| --- | --- | --- |
| A 换键 | 飞书设置里把录屏改成 `Alt+Shift+F`/`X`/`Q`（实测空闲），ScreenKeys 同步 | 只适合"键被抢"的情形；现在证据不支持，可能白改 |
| B 换工具 | 录屏按钮改回系统 `Win+Shift+R`（Windows 剪取工具，真全局热键、立刻可用） | {good:最稳，推荐} |
| C 加码 | 尝试 ScanCode 级注入（带 `KEYEVENTF_SCANCODE` 的硬件扫描码），看飞书认不认 | 成功率未知，工作量大，不保证 |

@callout id=recommend level=note title="我的建议"
选 B。飞书热键依赖它在前台，现在连 SendInput 也不认。把按钮改成系统 Win+Shift+R 更稳，能立刻唤起 Windows 区域录屏。ScreenKeys 的飞书激活逻辑可以留作它用，也可以一并清掉。
