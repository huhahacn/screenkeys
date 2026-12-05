# 任务10：全键盘 ✕ 推到最右端 + 行距改 1px

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs` 的 `Build()`：
1. **✕ 贴最右**：现在 `((StackPanel)Rows.Children[0]).Children.Add(close);`（约 52 行）把 ✕ 紧挨着 `F12` 追加（左簇）。改成：把第一行包进一个两列 `Grid`——列0 `Auto` 放原按键行，列1 `*` 放 ✕（`HorizontalAlignment = Right`、`VerticalAlignment = Center`），让 ✕ 贴住窗口内容区最右侧，与左边按键之间留出空白。
2. **行距 1px**：`AddRow` 里 `Margin = new Thickness(0, 1, 0, 1)`（行间净 2px）改成 `new Thickness(0, 0, 0, 1)`（每行下方 1px，行间净 1px；不要用 0.5，避免半像素渲染）。

## 已知
- 垂直 `StackPanel`（`Rows`）里每行的横向 StackPanel 会拉伸到"最宽行"的宽度，所以第一行外包 Grid 后，列1 的 Right 对齐 = 窗口最右端。
- 实现建议：把 `AddRow` 的"建行"部分抽成一个返回 `StackPanel` 的私有方法（或让 `AddRow` 直接返回行），第一行特殊处理：`new Grid` + `ColumnDefinitions(Auto, *)`，col0 放按键行、col1 放 `close`；其余行走原路径。第一行仍要走 `AddRow` 的 small 样式（MinWidth 28 / FontSize 9）。
- `RefreshState()` 遍历 `Rows.Children.OfType<StackPanel>()`：包进 Grid 的第一行会被跳过——第一行没有 Shift/Caps/Ctrl/Alt，无需高亮，**安全，不要为此改 RefreshState**。
- `close` 保留自己的 `Click += (_, _) => Close()`、`Tag = "✕"`；拖拽豁免（`FindVisualParent<Button>`）对 Grid 内的 Button 照常生效。
- 第一行键数不变（`Esc` + 10 符号 + `F11` + `F12` + ✕）。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`；不改其他文件；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤10 行：改动 file:行号、第一行新结构、✕ 定位方式、行距新值、build 结果。标 `[实测]`。
