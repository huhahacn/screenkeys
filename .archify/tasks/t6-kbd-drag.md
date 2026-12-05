# 任务6：全键盘窗口支持空白区域拖拽移动

直接执行本任务，不加载任何 skill 或 steering。

## 任务
改 `Views/MiniKeyboardWindow.xaml.cs`（必要时可动同目录 `.xaml`）：在全键盘窗口的**非按钮区域**（根 Border 背景、行间空白、窗口任意空白处）按下并拖动时，移动整个窗口；按在键钮（Button 及其内容）上仍是正常点按，不触发拖拽；右上角 ✕ 关闭按钮不受影响。

## 已知
- `Views/MiniKeyboardWindow.xaml`：无边框窗口（`WindowStyle="None"`、`SizeToContent="WidthAndHeight"`），根节点 `Border CornerRadius="12"` 包一个 `Rows` StackPanel；当前除 `KeyDown`/`Closing` 外无任何鼠标处理，窗口位置在弹出时算死（`MainWindow.xaml.cs` `OnKeyboardLongPress` 约 516-525 行），用户无法挪。
- 本项目现成拖法：`MainWindow.xaml.cs:288` `DragHandle_MouseLeftButtonDown` → `DragMove()`（约 294 行）；主条同为无边框+非激活窗口，该模式在本项目可用。
- 实现要点：
  - 挂 `MouseLeftButtonDown`（窗口级或根 Border 均可，在 code-behind 构造里挂即可，不强求改 xaml）。
  - 判断 `e.OriginalSource` 是否位于某个 `Button` 内（向上遍历 VisualTree 找 `Button` 祖先）；是则 return 不拖，让按钮正常点击。
  - 非按钮区域才 `DragMove()`；WPF `DragMove()` 要求左键处于按下状态，标准写法 `if (e.ButtonState == MouseButtonState.Pressed) DragMove();`。
  - 该窗口 `Loaded` 里 `WindowStyles.MakeNonActivatable(this)`，非激活不影响 DragMove（主条已验证同模式）。
- 边界：只改 `Views/MiniKeyboardWindow.xaml.cs` 和 `Views/MiniKeyboardWindow.xaml`；不改 `MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤12 行：改动 file:行号、事件挂在哪、按钮豁免怎么判的、`dotnet build` 结果。标 `[实测]`。
