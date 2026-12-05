# 任务19：MainWindow 拆分（三）动作执行 → MainWindow.Actions.cs

直接执行本任务，不加载任何 skill 或 steering。

## 任务
把下列 19 个成员从 `MainWindow.xaml.cs` **原样剪切**到新文件 `MainWindow.Actions.cs`（结构同前两任务：`namespace ScreenKeys;` + `public partial class MainWindow` + 按需 using）：
`RunCopy`、`RunPaste`、`RunScreenshot`、`StartRecording`、`StartBackspaceRepeat`、`StopBackspaceRepeat`、`SendSlashMacroSequence`、`SmartPasteToTerminal`、`IsForegroundTerminal`、`ExtractUrlFromHtml`、`SaveClipboardImageTemp`、`TypeText`、`BeginRecordRegionFlow`、`AppendRecordRegionLog`、`ShowRecordingControl`、`PositionRecordingControlPanel`、`UpdateRecordingElapsedText`、`RecordingStopButton_Click`、`StopRecordingAndSave`

## 规则（纯代码搬移，零行为变化）
- 方法体、签名、注释一字不改；不重命名；不重构。
- `RecordingStopButton_Click` 是 XAML 事件处理器，partial 化后 XAML 接线照常工作——**不要动任何 .xaml**。
- 与 `MainWindow.Buttons.cs`、`MainWindow.Gestures.cs` 的互调是 partial 类内部调用，无需修改；跨文件调用的静态方法（如 `SmartPasteToTerminal`）同样保持原名。
- 原文件删除后收敛多余空行；配置操作（`Edit`/`Rename`/`Delete`/`AddButton_Click`/`SaveBindings`/`EditBinding`）**留在原文件**，不要动。
- `dotnet build` 0 错误、警告数不增加（ScreenKeys 已关闭）。

## 交付
≤10 行：新文件行数、19 个成员核对（grep 计数）、原文件净减行数、build 结果。标 `[实测]`。
