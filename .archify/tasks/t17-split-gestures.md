# 任务17：MainWindow 拆分（一）手势与气泡 → MainWindow.Gestures.cs

直接执行本任务，不加载任何 skill 或 steering。

## 任务
把下列 14 个方法从 `MainWindow.xaml.cs` **原样剪切**到新文件 `MainWindow.Gestures.cs`：
`OnKeyboardLongPress`、`OnCopyPasteLongPress`、`CancelCopyPasteHold`、`OnEnterLongPress`、`ShowGoBubble`、`CreateGoBubbleButton`、`ShowPasteBubble`、`ShowRecordBubble`、`ShowActionBubble`、`HideActionBubble`、`CreatePasteBubbleButton`、`OnMediaLongPress`、`CancelMediaHold`、`CreateRecordBubbleButton`

## 规则（纯代码搬移，零行为变化）
- 新文件结构：`namespace ScreenKeys;`（文件级）+ `public partial class MainWindow`（可访问性与现文件一致，不写 `: Window` 以外的新东西，基类只在原文件写）+ 按需 `using` + 这 14 个方法。
- 方法体、签名、特性**一字不改**；不重命名；不顺手重构。
- 原文件里删除对应方法后收敛多余空行；字段（`_enterHold`、`_copyBubbleDelayTimer` 等）留在原文件——partial 类跨文件互访，不需要搬。
- `dotnet build` 0 错误、警告数不得比拆分前增加（ScreenKeys 已关闭）。

## 交付
≤10 行：新文件行数、14 个方法在新文件的行号范围、原文件净减行数、build 结果。标 `[实测]`。
