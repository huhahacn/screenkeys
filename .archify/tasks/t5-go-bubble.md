# 任务5：回车按钮长按 1 秒浮起「go」气泡，点击输入 go+回车

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `MainWindow.xaml.cs`：长按悬浮条上的回车（Enter）按钮满 1 秒，在其上方浮起一个「go」动作气泡按钮（复用现有 ActionBubble 机制）。点「go」= 向前台输入位置依次输入字符 g、o，再发送 Enter。短按回车行为不变（照旧发 Enter）。

## 已知（全部复用现有机制）
- 长按范式：`CreateCopyPasteButton`（约 534 行）`PreviewMouseLeftButtonDown` 起 `HoldGestureDetector`（构造约 71 行，阈值 `HoldThresholdMs = 1000` 约 310 行），长按回调里再延 `BubbleDelayMs`（约 314 行）后 `ShowActionBubble`（约 640 行）。参考 `ShowPasteBubble`（约 622 行）、`CreatePasteBubbleButton`（约 705 行）。
- 回车按钮：`MakeBindingButton` 中 `binding.Combo == "Enter"` 的主条按钮（判定参照约 404 行）。3×3 面板里的「换行」是 Shift+Enter（约 1109、1156 行，500ms 判定），不要动它。
- 长按已触发后松手不能再发 Enter：参照退格的 `_suppressBackspaceClick` 抑制模式（约 1101-1107、1121-1126 行）。
- 取消路径：`CancelCopyPasteHold()`（约 612 行）里同步 `_keyboardHold.Cancel()` 的模式，把新建的 hold 检测器一并 Cancel。
- 「go」动作：`KeyboardSender.SendCharDirect('g')`、`SendCharDirect('o')`（Unicode 直发，绕过输入法），再 `KeyboardSender.SendCombo("Enter")`，随后 `HideActionBubble()`。
- 4 秒自动收起：`ShowActionBubble` 内已带 `ActionBubbleAutoHideMs` 计时器，不用另写。

## 边界
只改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤20 行：改动 file:行号、手势时序（按下 → 1s → 1.1s 浮起 → 点击动作 → 短按路径）、`dotnet build` 结果。标 `[实测]`。
