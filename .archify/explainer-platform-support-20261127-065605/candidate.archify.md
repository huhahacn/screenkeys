# ScreenKeys 支持 Mac 和 Linux 吗？ {#platform-support}

**不支持，目前只能在 Windows 上跑。** 界面用 WPF，按键注入用 `SendInput`，录屏用 ffmpeg `gdigrab`，三样全是 Windows 专属技术。换到 macOS 或 Linux，编译过不了，按钮点了也没反应；要移植就得重写系统交互层。

- 目标框架是 `net10.0-windows`、`UseWPF=true`，而 WPF 只支持 Windows。[](source:wpf)
- 按键注入用 `SendInput`，置顶和免抢焦点用 Win32 扩展样式。
- 录屏用 ffmpeg `gdigrab`，它只抓 Windows GDI 屏幕。
- 图标字体 Segoe MDL2 Assets 在其他系统上缺字，图标会变成方块。

@answer scope="当前工作区代码 · 未实际移植 · Linux 区分 X11 与 Wayland"
@meta locale=zh-CN
@source wpf title="WPF 官方文档" url=https://learn.microsoft.com/en-us/dotnet/desktop/wpf/
@source cgevent title="Apple: CGEventCreateKeyboardEvent" url=https://developer.apple.com/documentation/coregraphics/cgeventcreatekeyboardevent
@source xtest title="X11 XTest extension" url=https://www.x.org/releases/current/doc/man/man3/XTestFakeKeyEvent.3.xhtml
@source avalonia title="Avalonia UI" url=https://avaloniaui.net/
@source screencapturekit title="Apple: ScreenCaptureKit" url=https://developer.apple.com/documentation/screencapturekit
@source pipewire title="PipeWire" url=https://pipewire.org/

## 为什么换系统就跑不起来？ {#windows-bound}

| 子系统 | 当前实现（Windows 专属） | 换系统后的后果 |
| --- | --- | --- |
| 界面 | WPF，目标框架 `net10.0-windows` | 编译失败，界面层要整体重写 |
| 按键注入 | `SendInput`、`MapVirtualKey`（user32.dll） | 所有按钮点击无效 |
| 录屏 | ffmpeg `gdigrab` 抓 GDI 屏幕 | 录屏启动即报错 |
| 悬浮工具条 | `WS_EX_TOPMOST`、`WS_EX_NOACTIVATE` | 置顶、不抢焦点、拖动全失效 |
| 窗口激活 | `EnumWindows` + `SetForegroundWindow` | 发键前调不出目标窗口 |
| 图标 | Segoe MDL2 Assets 字体 | 图标显示成方块 |

## 移植时各平台要换什么？ {#port-map}

macOS 注入按键用 CGEvent，X11 用 XTest 扩展，两者都是平台公开 API。[](source:cgevent)[](source:xtest)

| 子系统 | macOS | Linux（X11） | Linux（Wayland） |
| --- | --- | --- | --- |
| 界面 | Avalonia，XAML 可大部分沿用[](source:avalonia) | 同 macOS | 同 macOS |
| 按键注入 | CGEvent，需辅助功能授权 | XTest 扩展 | 虚拟键盘协议或 uinput，受合成器限制{caution:难} |
| 录屏 | ScreenCaptureKit[](source:screencapturekit) | PipeWire portal[](source:pipewire) | PipeWire portal |
| 置顶悬浮 | NSWindow 层级 | `_NET_WM_STATE_ABOVE` | layer-shell，仅部分合成器支持{caution:碎片} |
| 窗口激活 | 系统激活 API | X11 激活请求 | xdg-activation，支持程度不一{caution:弱} |

## 要移植的话，怎么下手？ {#port-path}

@steps id=port-steps
| iface | 抽系统接口 | 把按键注入、录屏、窗口控制收进接口，界面代码先脱离具体 API。 |
| ui | 换 UI 框架 | WPF 换 Avalonia，XAML 和绑定语法接近，界面可大部分沿用。 |
| macos | 做 macOS 版 | CGEvent 注入、ScreenCaptureKit 录屏、NSWindow 置顶，处理辅助功能授权。 |
| x11 | 做 Linux X11 版 | XTest 注入、PipeWire 抓屏，功能可以对齐 Windows 版。 |
| wayland | 评估 Wayland | 先定目标发行版和合成器，受限功能单独给方案。 |

@callout id=wayland-risk level=warning title="Wayland 是最大的坑"
| Wayland 不让普通应用往别的窗口注入按键，只能走虚拟键盘协议或 uinput，支持程度看合成器。
| 悬浮置顶条要 layer-shell，GNOME 等主流合成器不支持，桌面之间行为不一致。
