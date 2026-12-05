# 任务4：全键盘只保留一个 Shift（删右侧）

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs` 的 `Build()` 字母 Z 行（约 36 行）：`"Shift", "Z", …, "/", "Shift"` 删掉末尾第二个 `Shift`，只留行首一个。

## 已知
- `Press()` 的 `case "Shift"`（约 75 行）是开关 `_shift = !_shift`，与数量无关；`RefreshState()` 按标签匹配高亮，剩一个照常高亮。
- Z 行在 `AddRow(new[] { "Shift", "Z", …, "/", "Shift" })`，是横向 StackPanel，少一键自动变窄，无行宽硬编码。
- 该行末尾的 `/` 保留不动。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`。

## 交付
≤10 行：改动 file:行号、改后该行键序、`dotnet build` 结果。标 `[实测]`。
