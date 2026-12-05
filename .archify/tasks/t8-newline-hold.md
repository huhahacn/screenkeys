# 任务8：换行按钮按住 1 秒自动发一次回车

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `MainWindow.xaml.cs` 里 3×3 面板「换行」按钮（`binding.Combo == "Shift+Enter"`）：
- 按下时启动一次性 1000ms 定时器（DispatcherTimer 或 HoldGestureDetector 均可）；
- **按住满 1 秒、未松手 → 立即 `KeyboardSender.SendCombo("Enter")` 发一次**，置 `_newlineAutoFired = true`，停表；之后继续按住不再有效果，松手也不补发；
- 松手进 Click：若 `_newlineAutoFired` 为 true → 只复位标记、什么都不发；否则维持现有规则（<500ms 发 Shift+Enter，≥500ms 发 Enter）；
- 新一次按下：复位 `_newlineAutoFired = false`、重启定时器；
- 松手必须停表（新增 PreviewMouseLeftButtonUp，或在 Click 开头停），并把停表加进 `CancelCopyPasteHold()`（约 612 行，窗口失焦/鼠标移出/RebuildButtons 都会走到）。

## 已知
- 现有记时：down 约 1179 行 `_newlinePressStart = DateTime.UtcNow`；Click 里 `duration >= NewlineHoldThresholdMs(500) ? "Enter" : "Shift+Enter"`。
- 新字段放 `_newlinePressStart`（约 27 行）附近；定时器初始化参照约 71-90 行 `_copyBubbleDelayTimer` 的写法。
- 发送只用 `KeyboardSender.SendCombo("Enter")`；不要改 500ms 松手规则本身。

## 边界
只改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤12 行：字段/定时器/挂钩点 file:行号、时序说明、build 结果。标 `[实测]`。
