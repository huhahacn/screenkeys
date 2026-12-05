# 任务14：全键盘位置持久化——拖过的位置下次启动记住

直接执行本任务，不加载任何 skill 或 steering。

## 任务
三个文件配合实现"全键盘窗口位置跨启动记忆"：

**1. `Services/ConfigStore.cs` 新增两个 static 方法**
- `SaveKbdPosition(double left, double top)`：写 `%LocalAppData%\ScreenKeys\kbd-position.json`（与 config.json 同目录），内容形如 `{"Left":123.0,"Top":456.0}`；沿用现有 `Save()` 的 tmp + `File.Move(overwrite: true)` 原子写法。
- `LoadKbdPosition()`：返回可空的坐标（如 `(double Left, double Top)?`）；文件不存在、JSON 解析失败、字段缺失 → 返回 null，不抛异常（包 try/catch，参照现有 `Load()`）。
- 用一个小 record/class 承载坐标（可嵌在 ConfigStore 内部）；**不要动现有 `Load()/Save(List<HotkeyBinding>)` 的顶层数组格式**。

**2. `Views/MiniKeyboardWindow.xaml.cs` 保存时机**
- `Window_MouseLeftButtonDown` 里 `DragMove()` 返回后（= 一次拖拽结束）调 `ConfigStore.SaveKbdPosition(Left, Top)`。
- 现有 `Window_Closing` 里再存一次兜底。

**3. `MainWindow.xaml.cs` `OnKeyboardLongPress` 的 `kb.Loaded` handler（约 544-553 行）恢复**
- 先 `ConfigStore.LoadKbdPosition()`：
  - **有值** → clamp 进虚拟屏（`SystemParameters.VirtualScreenLeft/Top/Width/Height`）后设 `kb.Left/Top`，跳过原默认定位。clamp：`left` 夹到 `[vsLeft, vsLeft + vsWidth - kb.ActualWidth]`（`ActualWidth <= 0` 时直接用存档值），`top` 同理用 `vsHeight - kb.ActualHeight`。
  - **无值** → 走现有"条下方居中、放不下翻上方"逻辑，一字不改。

## 已知
- `ConfigStore.FilePath` 现指向 config.json；新方法是 static，路径在方法内重新拼（构造路径的逻辑照抄），`MiniKeyboardWindow` 无需注入实例。
- 恢复用 `VirtualScreen*`（多显示器整体边界）；现有默认定位用的 `WorkArea`（主屏）保持不动。
- 该窗口只有 t6 的 `DragMove` 一个移动入口，存 `DragMove()` 之后即可覆盖所有移动。
- 不要动主条（MainWindow 自身）的位置逻辑——主条本来就不记忆，用户没要求。

## 边界
只改 `Services/ConfigStore.cs`、`Views/MiniKeyboardWindow.xaml.cs`、`MainWindow.xaml.cs`；不提交、不推送；允许 `dotnet build`（ScreenKeys 已关闭）。

## 交付
≤15 行：三个文件各改了什么（file:行号）、存档文件与格式、恢复优先级与 clamp 规则、build 结果。标 `[实测]`。
