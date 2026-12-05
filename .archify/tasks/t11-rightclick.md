# 任务11：右键 = 直接触发展开；删除所有按钮自定义菜单

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `MainWindow.xaml.cs`：

**A. 删掉所有 ContextMenu 挂载（3 处，只删挂载与菜单构建块）**
- `CreateCopyPasteButton`：`var menu = MakeContextMenu(copyBinding, btn);` 起到 `btn.ContextMenu = menu;` 止（含 `editPaste` MenuItem 块）。
- `CreateMediaButton`：同款块（含 `editRecord` MenuItem 块）。
- `MakeBindingButton`：单独一行 `btn.ContextMenu = MakeContextMenu(binding, btn);`。
- `MakeContextMenu`、`EditBinding` 等方法体**保留不删**（以后恢复入口用）；删完不应再有任何 `btn.ContextMenu =` 赋值。

**B. 四个带长按展开的按钮加右键 = 立即展开**（`PreviewMouseRightButtonDown`，`e.Handled = true` 防止残留右键行为）
- 回车（`MakeBindingButton` 的 Enter 特判块，现有 `PreviewMouseLeftButtonDown/Up` 附近）：先 `_enterBubbleDelayTimer.Stop()`，再 `ShowGoBubble()`（`_enterButton` 已在此块赋值）。
- 换行（同方法的 `Shift+Enter` 特判块）：`KeyboardSender.SendCombo("Enter")`——直接执行回车，等于跳过 1 秒等待。
- 复制（`CreateCopyPasteButton`，现有 `_copyPasteHold` 的 Preview handler 附近）：先 `_copyBubbleDelayTimer.Stop()`，再 `ShowPasteBubble()`。
- 截图（`CreateMediaButton`，现有 `_mediaHold` 的 Preview handler 附近）：`ShowRecordBubble()`。

## 已知
- 四个按钮的长按展开分别是：go 气泡 / 1 秒自动回车 / 粘贴气泡 / 录屏气泡；右键 = 立即触发展开，结果与长按一致。
- `ShowGoBubble`/`ShowPasteBubble`/`ShowRecordBubble` 内部都有 null 守卫，可直接调。
- 触屏长按被系统映射为右键，所以这同时解决"触屏长按弹菜单、不触发展开"的问题。
- 菜单删除后 `HotkeyEditorWindow` 暂无入口——用户明确接受，**不要为它新增任何入口**。
- 回车块的左键 Preview handler **不要再加回 `e.Handled = true`**（那是已修复的短按回车 bug）。

## 边界
只改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤12 行：A 的 3 处删除行号、B 的 4 个 handler 行号、build 结果。标 `[实测]`。
