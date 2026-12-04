# 长按键盘键弹出全键盘：计划与待定方向 {#hold-fullkbd}

悬浮条键盘键加长按手势：按住 1 秒弹出全键盘，短按保持现有 3×3 面板。全键盘窗口和手势组件在代码里都已存在，实现是接线活；「调用 kiro 模型执行」有两种理解，方向要你先定。

- 手势现成：`Services/HoldGestureDetector.cs` 已支撑复制/粘贴、截图/录屏两颗混合按钮，阈值 1 秒。[](source:holdgesture)
- 全键盘现成：`Views/MiniKeyboardWindow.xaml(.cs)` 是完整 QWERTY 加 F 区加方向键，当前零引用。[](source:minikbd)
- 短按行为不变，长按是纯增量，不碰面板定位和底边锚定逻辑。[](source:toggle)
- kiro 有两种接法：委派实现范围小，应用内执行指令范围大一个量级。

@answer scope="ScreenKeys 悬浮条 · 长按全键盘 · kiro 含义待定"
@meta locale=zh-CN
@source holdgesture title="Services/HoldGestureDetector.cs" path=Services/HoldGestureDetector.cs lines=1:40
@source minikbd title="Views/MiniKeyboardWindow.xaml.cs" path=Views/MiniKeyboardWindow.xaml.cs lines=24:40
@source toggle title="MainWindow.xaml.cs 键盘开关按钮" path=MainWindow.xaml.cs lines=477:486

## 现状：哪些代码直接可用？ {#reuse}

@facts id=reuse-facts
| 手势检测 | `Services/HoldGestureDetector.cs`，按下计时、到阈值回调、松手回报，阈值 `HoldThresholdMs = 1000` |
| 全键盘窗口 | `Views/MiniKeyboardWindow.xaml(.cs)`，七行键位：F 区、数字、QWERTY、修饰键、方向键 |
| 键盘按钮 | `MainWindow.xaml.cs` 的 `CreateKeyboardToggleButton()`，当前 Click 直接开关 3×3 面板 |
| 死代码状态 | 全项目零引用，旧 todo 把它列为待删项，本功能改为启用它 |

## 长按交互怎么走？ {#gesture}

@workflow id=gesture-flow title="键盘键手势分流"
| press | 按下键盘键 | backend |
| hold | 按住满 1 秒 | backend |
| tap | 松手（不足 1 秒） | backend |
| panel | 开关 3×3 面板 | frontend |
| fullkbd | 弹出全键盘 | frontend |
| press > tap | 短按 |
| press > hold | 长按 |
| tap > panel | 现状不变 |
| hold > fullkbd | 新增 |

分流方式和复制/粘贴按钮一致：`HoldGestureDetector` 到阈值才触发长按，短按在松手时回报。

## 两种理解差在哪？ {#kiro-meaning}

@comparison id=kiro-options columns="委派实现,应用内执行" label="「调用 kiro 模型执行」"
| 含义 | 把本功能的实现工作派给 Kiro CLI 执行 | 全键盘输入的指令交给 kiro 模型在本机执行 |
| 改动范围 | 只加手势接线，2 到 3 个文件 | 新增输入、触发、执行通道、结果回显 |
| 触发方式 | 无需新 UI | 要定：回车触发还是专门按钮 |
| 依赖 | 本机已有 `kiro-cli` 与委派脚本 | 应用要能起 kiro 进程并读输出 |
| 与现状关系 | 纯增量，风险低 | 应用目前零进程调用代码 {caution:大} |

## 如果选委派：怎么派？ {#dispatch}

@steps id=dispatch-steps
| s-confirm | 发确认单等你确认 | 目标、档位、允许文件定了才动手。 |
| s-dispatch | 派 Kiro Sonnet 执行 | `delegate.ps1 -Tool kiro -Model claude-sonnet-5.5`，`-AllowedFiles` 限定三个文件。 |
| s-verify | 验收 `CHANGED` 后构建 | `dotnet build` 零错误零警告，`KeyboardSender.Tests` 19/19。 |
| s-manual | 人工验证手感 | 短按开面板、长按 1 秒弹全键盘、按键落到前台窗口。 |

## 要你定的 {#decisions}

@callout id=open-question level=open-question title="先回答这三件事"
「调用 kiro 模型执行」指委派实现，还是应用内让 kiro 执行用户输入的指令？
若选委派：长按弹全键盘后，3×3 面板保留为短按行为，确认吗？
全键盘要不要压缩：现窗口键位偏宽，平板上够用还是要缩字号和边距？
