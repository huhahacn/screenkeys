# 任务7：修复短按回车失效

直接执行本任务，不加载任何 skill 或 steering。

## 任务
`MainWindow.xaml.cs` 中 Enter 按钮的两个 Preview 处理器（约 1146-1160 行）各有一句 `e.Handled = true;`，它抑制了 Button 原生 Click，而短按回车的发送逻辑在 `btn.Click` 里 → 短按完全没反应。**删掉这两句 `e.Handled = true;`**，其余逻辑（`_enterHold.Begin()/End()`、`_suppressEnterClick`、`_enterBubbleDelayTimer.Stop()`）一律不动。

## 已知
- 本项目实证：Preview 里 `e.Handled=true` 会抑制原生 Click（见 `todo_261204.md` 键盘键一行）。复制按钮能工作是因为它把短按逻辑放在 Up 里，而回车的短按逻辑在 Click 里。
- 删后时序：Down→`Begin()`；短按 Up→`End()=true` 不置 suppress→Click 发 Enter（唯一一次）；长按 1s→`OnEnterLongPress` 置 suppress→Up→`End()=false` 再置 suppress→Click 被 `_suppressEnterClick` 分支吞掉。不会双发。

## 边界
只改 `MainWindow.xaml.cs`，只删那两句；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤8 行：删除处行号、build 结果。标 `[实测]`。
