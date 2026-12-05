# 任务12：全键盘末行拆分——方向键并入 Shift 行、导航键并入 Ctrl 行

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs` 的 `Build()`，处理最后一行 `AddRow(new[] { "PgUp", "PgDn", "Home", "End", "Ins", "Del", "←", "↑", "↓", "→" }, small: true);`：
1. **方向键放斜杠右侧**：在 `Shift z x c v b n m , . /` 那一行（倒数第三行）末尾、`"/"` 之后追加 `"←", "↑", "↓", "→"`（保持原顺序）。
2. **其余按钮并入 Ctrl 行**：在 `Ctrl Win Alt Space Alt Fn Ctrl` 那一行（倒数第二行）末尾追加 `"PgUp", "PgDn", "Home", "End", "Ins", "Del"`。
3. **删除原最后一行** 的整个 `AddRow(...)` 调用。改完键盘共 6 行。

## 已知
- 两目标行都是**非 small** 样式（MinWidth 34 / FontSize 12）；并入后这些键自动用目标行样式，与行内其他键统一，不用手动设尺寸。
- 键的发送全靠 `Press()` 按 label 分发（`←`/`↑`/`↓`/`→`、`PgUp`、`Home`、`Ins` 等 case 都已存在），移动行不改 label 就不需要动 `Press()`。
- `RefreshState()` 按 label 匹配高亮，与所在行无关，不受影响。
- 窗口宽度 = 最宽行（数字行约 520px 不变）；新 Shift 行约 520px、Ctrl 行约 460px，**窗口不会变宽**。
- 第一行 Grid + ✕ 贴右的结构（上一任务改的）不要动。

## 边界
只改 `Views/MiniKeyboardWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤10 行：改动行号、两行新键序、确认末行已删、build 结果。标 `[实测]`。
