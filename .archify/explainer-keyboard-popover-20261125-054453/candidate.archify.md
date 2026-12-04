# 键盘按钮与上浮按键区：怎么做 {#keyboard-popover}

最稳妥的做法是**在同一个窗口里画一个上浮面板**：主条和面板是同一个透明窗口里的两个 Border。点击键盘按钮时窗口向上长、底边不动，样式直接复用现有悬浮条。这样不引入新窗口，也不抢焦点。

- 退格、ESC 从主行移进面板，继续用 `MakeBindingButton` 渲染，按住重复等行为原样保留。
- 键盘按钮是固定 UI，插在「复制」之后，点击切换面板显隐。
- 位置逻辑现成：`Top = 工作区底 − 窗口高 − 16`，展开后重新定位一次，底边就钉在任务栏上方。
- 不改 `config.json` 结构，无需迁移，用户自定义顺序照旧生效。

@answer scope="ScreenKeys 悬浮条 · 键盘按钮与上浮按键区 · 只给方案，未改代码"
@meta locale=zh-CN

## 三种做法怎么选？ {#approach}

| 做法 | 样式复用 | 焦点与置顶 | 改动量 | 结论 |
| --- | --- | --- | --- | --- |
| 单窗口双 Border | {good:直接复用} | {good:同一 HWND，不抢焦点} | 小 | {good:推荐} |
| WPF Popup | 要复制一份样式 | 独立 HWND，点外部关闭要另做 | 中 | 保留备选 |
| 第二个 Window | 要复制一份样式 | 单独管置顶与激活 | 大 | 不用 |

主条是无边框、置顶、不抢焦点的窗口，Popup 会带出自己的 HWND 和一套关闭逻辑。画在同一窗口里这些全部继承，代价只是多排一个 Border。

## 结构长什么样？ {#structure}

@tree id=ui-tree title="窗口结构"
| win | MainWindow（透明 · 置顶 · 不抢焦点） | - |
| grid | Grid 纵向排列 | win |
| pop | 上浮面板 Border（平时 Collapsed） | grid |
| popkeys | 退格 · ESC 按钮 | pop |
| bar | 现有悬浮条 Border | grid |
| keys | Ctrl+Win · 回车 · 粘贴 · 复制 · 键盘 · 录屏 | bar |

- 面板 Border 抄主条参数：`Background #CC1B1B1F`、`CornerRadius 16`、`BorderBrush #44FFFFFF`，按钮走 `App.xaml` 全局样式，风格天然一致。
- 面板与主条之间留 6~8 px 间隙，透明窗口背景透出去，看起来是两块浮起的圆角条。
- 键盘按钮用 Segoe MDL2 Assets 的键盘图标或 ⌨ 字符，套同一个 Button 样式。
- 拖动手柄照常拖动整个组合；展开状态下拖动不受影响。
- 三个重定位钩子（`WorkArea` 事件、`WM_DISPLAYCHANGE`、`WM_DPICHANGED`）不要动。

## 实施步骤 {#steps}

@steps id=impl-steps
| layout | 加面板布局 | `MainWindow.xaml` 里在主条上方加一个 Border，平时 `Visibility=Collapsed`，内放水平 `StackPanel`。 |
| render | 分区渲染 | `RebuildButtons` 按 `Combo` 把 `Backspace`、`Escape` 渲染进面板，其余进主行；键盘按钮按 `Ctrl+C` 定位插在其后。 |
| position | 展开重定位 | 面板显隐后各调一次 `PositionNearBottom`，窗口向上长、底边不动。 |
| toggle | 开关与收起 | 点键盘按钮切换；收起时调 `StopBackspaceRepeat`；点面板内按键不自动收起。 |
| verify | 验证 | 构建加 17 项测试，截图看面板在主条上方；试退格按住重复、ESC 发送。 |

@callout id=config-note level=note title="为什么不改配置结构"
退格与 ESC 仍留在 `config.json` 里，顺序、改名、编辑都不受影响，只是渲染到另一个容器——和现有 `IsBackspaceBinding` 按 `Combo` 特判的风格一致。以后要让用户自定义哪些键进面板，再给 `HotkeyBinding` 加 `Group` 字段并做迁移。
