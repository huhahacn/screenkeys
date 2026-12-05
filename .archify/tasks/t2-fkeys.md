# 任务2：全键盘 F1–F10 换成 10 个缺失符号

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs` 的 `Build()` 首行（约 32 行）：删掉 F1–F10，原位置改放 10 个当前打不出来的符号键，顺序：`!` `@` `#` `$` `%` `^` `&` `*` `(` `)`。保留行首 `Esc` 与行尾 `F11`、`F12`。

## 已知
- 现行：`AddRow(new[] { "Esc", "F1", …, "F10", "F11", "F12" }, small: true);`
- 符号发送断点：`Press()` default 分支（约 135-146 行）对单字符走 `KeyboardSender.SendChar(c, _shift)`，而 `Services/KeyboardSender.cs` 的 `VkOfChar` 对 `!@#$%^&*()` 全返回 0 → 静默丢弃。
- 修法：在 `Press()` 里对这 10 个符号特判，改用 `KeyboardSender.SendCharDirect(c)`（Unicode 直发，绕过布局与输入法；用法见 `MainWindow.xaml.cs` 里 Oem2 斜杠分支）。Ctrl/Alt/Shift 修饰对这些键忽略即可。
- `F11`/`F12` 走同文件约 144 行的 F 键分支，保留不动。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`；不提交、不推送；允许运行 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤15 行：改动点 file:行号、10 个键的最终顺序、`dotnet build` 结果（0 警告 0 错误）。标 `[实测]`。
