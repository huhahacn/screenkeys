直接执行本任务，不加载任何 skill 或 steering。

# 任务：悬浮条键盘键长按弹出全键盘

## 任务
给 ScreenKeys 悬浮条的键盘开关按钮加长按手势：按住满 1 秒弹出全键盘窗口；短按（不足 1 秒松手）保持现有行为（开关 3×3 小面板）。

## 现象 / 目标
用户原话：「长按键盘键，就会弹出一个小的全键盘」。
做完后可观察到：
1. 短按键盘键 = 收放 3×3 小面板（与现在完全一致）。
2. 按住键盘键满 1 秒 = 弹出全键盘窗口（`Views/MiniKeyboardWindow`），点全键盘按键照常向前台窗口发键。
3. 全键盘开着时再长按 = 不重复开第二个窗口。
4. 3×3 面板开着时长按 = 先收面板再弹全键盘，不叠层。

## 已知（file:line 已核对，直接用）
- 键盘开关按钮：`MainWindow.xaml.cs:477-486` `CreateKeyboardToggleButton()`，当前是 `btn.Click += (_,_) => SetKeyboardPanelExpanded(!_keyboardPanelExpanded)`。
- 现成长按模式（照抄这个模式）：`MainWindow.xaml.cs:522-533` 复制/粘贴按钮——`PreviewMouseLeftButtonDown` 里 `e.Handled = true; _xxxHold.Begin();`，`PreviewMouseLeftButtonUp` 里 `e.Handled = true; if (_xxxHold.End()) 短按动作;`；到阈值由 detector 主动回调长按，不必等松手。
- 手势组件：`Services/HoldGestureDetector.cs`，构造传阈值 ms 与长按回调，提供 `Begin/End/Cancel`，`LongPressed` 标记本次是否已触发长按。
- 阈值常量：`MainWindow.xaml.cs:307` `HoldThresholdMs = 1000`，本功能沿用，不新增常量。
- 全键盘窗口（现成、目前全项目零引用）：`Views/MiniKeyboardWindow.xaml(.cs)`，`new MiniKeyboardWindow()` 后 `Show()` 即可；构造里 `Loaded += MakeNonActivatable`（不抢焦点），`Closing` 已有处理。
- 面板开合：`MainWindow.xaml.cs:884` `SetKeyboardPanelExpanded(bool)`；收面板：`MainWindow.xaml.cs:290` `CollapseAllPanels()`。
- 初始化手势 detector 的位置参考 `MainWindow.xaml.cs:69` `_copyPasteHold = new HoldGestureDetector(...)`；长按回调参考 `MainWindow.xaml.cs:565` `OnCopyPasteLongPress()`。
- `PreviewMouseLeftButtonDown` 里 `e.Handled = true` 会连带抑制 Button 的 Click，所以面板开合必须挪进短按分支（`End()` 返回 true 时执行），不要保留原 `btn.Click` 订阅，避免双触发。

## 边界
- 只许改这三个文件：`MainWindow.xaml.cs`、`Views/MiniKeyboardWindow.xaml`、`Views/MiniKeyboardWindow.xaml.cs`。其他文件一律不改（含 `Services/*`、`App.xaml`、`.gitignore`、todo、`.archify/*`）。
- 不执行任何 git 提交、推送。
- 允许运行：`dotnet build` 和 `dotnet test Services/KeyboardSender.Tests/KeyboardSender.Tests.csproj`。构建若因锁文件失败，直接报告，不要杀任何进程（主会话已提前关闭应用）。
- 全键盘尺寸：保持现成键位布局不重排；只允许小幅压缩字号/边距让它更紧凑。
- 不改 3×3 面板的任何现有行为、不改定位与底边锚定逻辑。

## 交付
结论先行，最多 30 行：
- 改了哪几处（文件:行号），长按/短按各自最终行为；
- `dotnet build` 结果与 `KeyboardSender.Tests` 贴 `total/passed/failed`；
- 未解决事项。
每条标 `[实测]` 或 `[推断]`。
