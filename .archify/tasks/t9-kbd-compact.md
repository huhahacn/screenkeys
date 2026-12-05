# 任务9：全键盘✕并入第一行 + 行距收紧到 2px

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs` 的 `Build()`：
1. **✕ 关闭按钮不再单独占一行**：删掉 `Rows.Children.Add(close)` 那一行代码；把 ✕ 按钮追加到第一行（`Esc` + 符号 + `F11` `F12` 那行）的末尾。✕ 必须保留自己的 `Click += Close`，**不能**走 `KeyButton_Click`——用 `((StackPanel)Rows.Children[0]).Children.Add(close)` 手动加，不要用 `AddRow`。
2. **行距收紧**：`AddRow` 里 `Margin = new Thickness(0, 2, 0, 2)`（行间共 4px）改成 `new Thickness(0, 1, 0, 1)`（行间共 2px）。

## 已知
- `Build()` 现状（约 20-45 行）：先建 `close`（`Content="\u2715"`、FontSize 10、MinWidth 28、HorizontalAlignment.Right）并 `Rows.Children.Add(close)` 单独一行，然后 7 个 `AddRow(...)`。删单独行后 `Rows.Children[0]` 就是第一行。
- `AddRow`（约 47-65 行）：每行横向 StackPanel，`Margin = new Thickness(0, 2, 0, 2)`。
- `RefreshState()`（约 170-195 行）遍历 `Rows.Children.OfType<StackPanel>()`，对每个子 Button 取 `(string)b.Tag` 做 switch 高亮——✕ 并入行后会被遍历到：给 close 设 `Tag = "✕"`（不匹配任何修饰键标签即安全；null 也走 `_ => false`，但显式设 Tag 更稳）。
- `KeyButton_Click` 只在 `AddRow` 内挂；手动 `Children.Add(close)` 不会挂上，✕ 只响应自己的 Close。
- 第一行是 `small: true`（MinWidth 28 / FontSize 9）；✕ 现有尺寸接近，保持现状即可。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`（必要时可微调同目录 `.xaml`）；不改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤10 行：改动 file:行号、✕ 挂在哪个容器、行距新数值、build 结果。标 `[实测]`。
