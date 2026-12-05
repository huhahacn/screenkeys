# 任务3：全键盘字母默认小写，Shift/Caps 才大写

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs`：字母键默认显示并输出小写；按 Shift 或开着 Caps 时输出大写。

## 已知
- 根因：`Build()` 里字母标签本身是大写（约 34-36 行 `"Q".."Z"`），且 `KeyboardSender.SendChar` 见大写字符自动补 Shift（`Services/KeyboardSender.cs` 243 行 `if (shift || char.IsUpper(c))`），所以现在不按 Shift 也出大写。
- `Press()` 约 136-143 行已有 `var shift = _shift ^ _caps; SendChar(shift ? char.ToUpperInvariant(c) : c, shift && char.IsLetter(c))` —— 只要把标签改成小写，这行即自动正确：默认发小写，`_shift`/`_caps` 任一为真发大写。
- 改法：三行 `AddRow` 里的字母标签 `"A".."Z"` → `"a".."z"`（数字、符号、功能键标签不动）。
- `RefreshState()`（约 164-186 行）只按 `Shift/Caps/Ctrl/Alt` 标签匹配高亮，不受影响；`Press()` 约 152 行的一次性 Shift 复位逻辑不变。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`。

## 交付
≤15 行：改动点 file:行号、三种状态（默认 / Shift / Caps）各发什么、`dotnet build` 结果。标 `[实测]`。
