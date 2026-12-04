# 快捷截图与录屏：用现成工具，不用自己做 {#capture-tools}

Windows 11 自带的剪取工具已覆盖两个需求：Win+Shift+S 框选截图，Win+Shift+R 框选录屏，停止后保存。要更强的快捷键工作流，再装 ShareX。

- 按 Win+Shift+S 或 Win+Shift+R 就能框选，无需装任何软件。[](source:ms-snipping)
- ShareX 免费开源，一条自定义快捷键完成区域截图或录屏，停止后自动存文件。[](source:sharex)
- 自研要写框选覆盖层、屏幕采集和视频编码，工作量以周计。
- ScreenKeys 只需发系统快捷键或启动 ShareX，几行代码就能加按钮。

@answer scope="Windows 11 · 区域截图与录屏 · 依据微软官方文档与 ShareX 官网，本机未逐一实测"
@meta locale=zh-CN
@source ms-snipping title="Microsoft 支持：使用剪取工具捕获屏幕截图" url=https://support.microsoft.com/en-us/windows/apps/use-snipping-tool-to-capture-screenshots
@source sharex title="ShareX 官网" url=https://getsharex.com/

## 四个工具怎么选？ {#comparison}

| 需求 | Windows 剪取工具 | ShareX | Snipaste | OBS Studio |
| --- | --- | --- | --- | --- |
| 快捷键框选截图 | {good:Win+Shift+S} | 可自定义 | 可自定义 | {bad:无框选} |
| 快捷键框选录屏 | {good:Win+Shift+R} | {good:可自定义} | {bad:不支持} | {caution:只有开始/停止} |
| 停止后保存 | 截图自动，视频要手动 | {good:自动存文件} | 自动存文件 | {caution:手动保存} |
| 输出格式 | PNG、MP4 | PNG、MP4、GIF | PNG | MKV、MP4 |
| 价格 | 系统内置 | {good:免费开源} | 免费，高级功能付费 | 免费开源 |
| 适合谁 | 日常快拍 | 高频、批量、要 GIF | 只要截图和贴图 | 长时间多来源录制 |

两个需求都齐的是 Windows 剪取工具和 ShareX，先从这两个里选。

## 推荐路径怎么走？ {#recommended-flow}

@workflow id=capture-flow title="快捷键到保存"
| key | 按快捷键 | external |
| region | 框选区域 | backend |
| shot | 截图 | backend |
| rec | 开始录屏 | backend |
| stop | 停止录屏 | backend |
| save | 保存文件 | backend |
| key > region | |
| region > shot | Win+Shift+S |
| region > rec | Win+Shift+R |
| rec > stop | 点停止 |
| shot > save | 自动 |
| stop > save | emphasis |

@steps id=capture-steps
| shot | 截图 | 按 Win+Shift+S，拖出区域；图片进剪贴板并自动存入 Screenshots 文件夹。 | capture-flow | shot |
| rec | 开始录屏 | 按 Win+Shift+R，拖出区域，点 Start 开始。 | capture-flow | rec |
| stop | 停止并保存 | 在悬浮条点停止，回到剪取工具保存视频。 | capture-flow | stop |

三个步骤的快捷键与保存位置来自微软官方说明。[](source:ms-snipping)

## 想在 ScreenKeys 上加按钮？ {#screenkeys}

- [ ] 用现有 `KeyboardSender` 发送 Win+Shift+R 和 Win+Shift+S，给系统截图录屏加按钮。
- [ ] 或用进程启动 ShareX，把框选和保存交给它。
- [ ] 改动前备份 `%LOCALAPPDATA%\ScreenKeys\config.json`，验证结束后恢复。

@callout id=diy level=warning title="什么时候才自己做"
只有按钮要深度集成时才自研，例如录完直接进业务流程。
自研要写框选覆盖层、屏幕采集和视频编码，还要处理多显示器与 DPI。
日常需求用剪取工具或 ShareX，成本为零，稳定性由上游维护。
