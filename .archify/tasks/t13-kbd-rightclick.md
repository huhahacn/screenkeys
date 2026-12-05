# 任务13：小键盘键右键直接弹出全键盘

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `MainWindow.xaml.cs` 的 `CreateKeyboardToggleButton()`（约 480-500 行）：给键盘键加一个 `PreviewMouseRightButtonDown` handler——`e.Handled = true;` 然后调用 `OnKeyboardLongPress()`。效果：右键 = 立即弹全键盘，跳过 1 秒长按等待。

## 已知
- `OnKeyboardLongPress()`（约 502 行起）自带 `_fullKeyboard is not null` 守卫（不会开出第二个）和"3×3 面板浮起先收再弹"逻辑，直接调即可，不要复制其内部代码。
- 该按钮从未挂过 ContextMenu，右键现在无任何行为；`e.Handled = true` 纯防御。
- 左键短按开关 3×3 面板、左键长按 1 秒弹全键盘的现有逻辑**一行都不要动**。
- 写法与任务11的四个右键 handler 保持一致（`PreviewMouseRightButtonDown`、lambda 内 `e.Handled = true`）。

## 边界
只改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤6 行：handler 插入位置行号、调用方式、build 结果。标 `[实测]`。
