# 任务16：齿轮键改为打开配置窗口 + 修复白色悬停

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `MainWindow.xaml` + `MainWindow.xaml.cs`：

1. **悬停修复**：删掉右端帽齿轮键 `CloseButton` 上的整段内联 `<Button.Style>...</Button.Style>`（约 124-135 行）。它把 `App.xaml` 的全局深色按钮样式顶掉、回退成 WPF 默认浅色模板，导致悬停整块发白；删后自动继承全局样式（`#33FFFFFF` 底、悬停 `#55FFFFFF`、圆角模板），与其他按钮一致。保留 `Content`/`Width`/`FontFamily`/`FontSize` 等其余属性，加 `ToolTip="配置"`。
2. **行为改配置**：`Click="CloseButton_Click"` 改成 `Click="ConfigButton_Click"`；`MainWindow.xaml.cs` 里删掉 `CloseButton_Click`（约 1585 行），新增：
   - 字段 `private ConfigWindow? _configWindow;`
   - `ConfigButton_Click`：若 `_configWindow` 为 null 或已关闭 → `_configWindow = new ConfigWindow(this, _bindings) { Owner = this }; _configWindow.Closed += (_, _) => _configWindow = null; _configWindow.Show();`；否则 `_configWindow.Activate()`。
3. 构造签名以任务15 实际为准：`ConfigWindow(MainWindow owner, List<HotkeyBinding> bindings)`（若实际不同，按实际适配，不要改 ConfigWindow 侧）。

## 已知
- 该键原本是**程序唯一退出入口**（`CloseButton_Click => Close()`，无托盘图标）；任务15 已把「退出 ScreenKeys」按钮放进配置窗口，改完退出路径 = 齿轮 → 配置窗口 → 退出。**不要再给齿轮保留关闭功能**。
- 齿轮图标 `E713`（Segoe MDL2 Assets）保留不动，它就是用户认知里的「配置」。
- 只动这一个按钮的样式与点击；其他按钮、端帽、面板一律不碰。

## 边界
只改 `MainWindow.xaml`、`MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤10 行：删除的样式行号、新字段/handler 行号、build 结果。标 `[实测]`。
