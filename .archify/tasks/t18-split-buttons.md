# 任务18：MainWindow 拆分（二）按钮工厂 → MainWindow.Buttons.cs

直接执行本任务，不加载任何 skill 或 steering。

## 任务
把下列 25 个成员从 `MainWindow.xaml.cs` **原样剪切**到新文件 `MainWindow.Buttons.cs`（结构同上一任务：`namespace ScreenKeys;` + `public partial class MainWindow` + 按需 using）：
`RebuildButtons`、`CreateToggleContent`、`UpdateToggleIndicator`、`CreateKeyboardToggleButton`、`CreateCopyPasteButton`、`SetCopyPasteFace`、`CreateMediaButton`、`SetMediaFace`、`CreateFixedKeyBinding`、`SizePanelButton`、`AddButtonToPanel`、`IsKeyboardPanelBinding`、`IsCopyPasteBinding`、`IsMediaBinding`、`IsRecordRegionBinding`、`IsRecordBinding`、`IsInsidePanel`、`IconFaceOf`、`MakeBindingButton`、`MakeContextMenu`、`IsControlWinBinding`、`IsBackspaceBinding`、`ApplyButtonsInterlock`、`UpdateControlWinButton`、`UpdateRecordButtonState`

## 规则（纯代码搬移，零行为变化）
- 方法体、签名、注释、空行结构一字不改；不重命名；不重构。
- 原文件删除后收敛多余空行；字段与 XAML 生成成员留在原文件（partial 跨文件互访）。
- 与 `MainWindow.Gestures.cs`（上一任务已建）的相互调用是 partial 类内部调用，无需任何修改。
- `dotnet build` 0 错误、警告数不增加（ScreenKeys 已关闭）。

## 交付
≤10 行：新文件行数、25 个成员全部就位的核对方式（如 grep 计数）、原文件净减行数、build 结果。标 `[实测]`。
