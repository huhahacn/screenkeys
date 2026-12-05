# 任务15：新建统一配置窗口（承接原右键自定义功能）

直接执行本任务，不加载任何 skill 或 steering。

## 任务
1. 新建 `Views/ConfigWindow.xaml` + `Views/ConfigWindow.xaml.cs`，构造签名固定为 `public ConfigWindow(MainWindow owner, List<HotkeyBinding> bindings)`。窗口内容：
   - 标题「ScreenKeys 配置」，**普通窗口**（保留系统标题栏即可），内容区深色 `#1B1B1F`、白字，尺寸约 420×520。
   - 按钮列表：遍历 `bindings`，每行 = `Name`（白字）+ `Combo`（灰字，如 `Ctrl+C`）+ 三个按钮 `[编辑] [重命名] [删除]`。
   - 底部：`[新增按钮]`、`[退出 ScreenKeys]`（退出调 `Application.Current.Shutdown()`）。
   - 每次操作后刷新列表（调用自身 `RefreshList()`）。
2. 操作全部复用 MainWindow 现有方法：编辑 → `_owner.Edit(binding)`、重命名 → `_owner.Rename(binding)`、删除 → `_owner.Delete(binding)`（自带确认框）、新增 → `_owner.AddButton_Click(this, new RoutedEventArgs())`；这些方法内部已做 `SaveBindings()+RebuildButtons()`。
3. `MainWindow.xaml.cs`：把 `Edit`、`Rename`、`Delete`、`AddButton_Click` 四个方法的 `private` 改成 `internal`（约 1340、1350、1360、1371 行），其余不动。
4. 列表来源：构造参数传入的 `bindings` 就是 MainWindow 的 `_bindings` 字段，只读引用、不复制。

## 已知
- 项目是 code-behind 风格（无 MVVM），列表行建议代码后台生成（参照 `MakeBindingButton` 的写法）；XAML 只放窗口骨架和固定区域。
- 全局按钮样式在 `App.xaml`（`#33FFFFFF` 底、悬停 `#55FFFFFF`、圆角模板），窗口内按钮自动继承——**不要写任何内联 Style**（那正是齿轮键悬停发白的根因）。
- `HotkeyEditorWindow` 支持改名+改快捷键（`editCombo:false` 只改名），复用勿改；它 Owner 是 MainWindow，从配置窗口调用没问题。
- 本任务**只建窗口+改方法可见性，不接线**（齿轮键接线是下一任务）；编译通过即可，窗口暂无调用方属正常。

## 边界
只改 `Views/ConfigWindow.xaml`、`Views/ConfigWindow.xaml.cs`、`MainWindow.xaml.cs`（仅四个方法可见性）；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤12 行：新文件结构、每行控件组成、四个方法可见性改动行号、build 结果。标 `[实测]`。
