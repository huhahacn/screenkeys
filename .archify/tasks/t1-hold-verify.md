# 任务1（只读）：核查长按弹全键盘前先收起 3×3 面板

直接执行本任务，不加载任何 skill 或 steering。

## 任务
核查 ScreenKeys：长按悬浮条键盘键弹出全键盘时，若 3×3 小面板（KeyboardPanel）正浮起，是否先收起面板、再展开全键盘。只读，不改任何文件。

## 已知
- `MainWindow.xaml.cs` `OnKeyboardLongPress()` 约 502-528 行：`_keyboardPanelExpanded` 为 true 时先调 `SetKeyboardPanelExpanded(false)`（507-508 行），再 `new MiniKeyboardWindow` + `Show()`。
- 短按分支：`CreateKeyboardToggleButton` 约 487-500 行，松手 `hold.End()` 为 true 才开关面板，长按已触发时不再切换。

## 交付
≤10 行结论：该顺序是否已满足（满足/不满足 + file:行号）；若不满足给出最小修法（只写方案，不改文件）。
