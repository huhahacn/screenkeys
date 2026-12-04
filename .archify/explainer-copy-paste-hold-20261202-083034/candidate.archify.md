# 两颗混合按钮：短按执行主操作，按住 1 秒浮起第二操作 {#tap-hold}

两颗按钮已按同一套手势落地。复制/粘贴：短按复制，按住浮起「粘贴」。截图/录屏：短按截图，按住浮起「录屏」。两颗都在 1.1 秒浮起，点浮起的按钮才执行第二操作，执行完自动回到主操作外观。

- 主操作（复制 / 截图）在松手时才发，长按不会先触发一次主操作。
- 长按只负责「亮出第二操作」，做不做由手指再确认一次，误触不会覆盖剪贴板或开始录屏。
- 浮起的按钮保留 4 秒，超时自动收起，宿主按钮回到 ▲ 主操作态。
- 共用一套 `HoldGestureDetector`、一颗气泡 `ActionBubble`，阈值只有一个。

@answer scope="WPF · MainWindow.xaml.cs · 鼠标手势"
@meta locale=zh-CN

## 手势和状态怎么走？ {#flow}

@workflow id=gesture title="混合按钮的手势判定"
| press | 按下，记时间 | frontend |
| bubble | 满 1.1 秒浮起第二操作 | backend |
| action | 点浮起的按钮 | backend |
| main | 1 秒内松手：主操作 | backend |
| reset | 收回、回 ▲ 主操作态 | frontend |
| press > bubble | 按住不放 | emphasis |
| press > main | 1 秒内松手 |
| bubble > action | 点一下 |
| action > reset | 做完即收 |
| main > reset | 松手即回 |

关键时序：1.0 秒判定为长按，1.1 秒浮起，中间 100 毫秒留给「手还在按着、但已经不想粘贴」的松手。

## 要改哪几处代码？ {#code-points}

| 位置 | 作用 | 状态 |
| --- | --- | --- |
| `Services/HoldGestureDetector.cs` | 按下计时、达到阈值回调、松手回报短按 | 已建 |
| `MainWindow.xaml.cs` `CreateCopyPasteButton` | 按下计时、松手判长短、小三角与图标 | 已改 |
| `MainWindow.xaml` `PasteBubble` | 浮起的粘贴按钮容器，位置对齐第三个按钮 | 已加 |
| `ShowPasteBubble` / `HidePasteBubble` | 淡入淡出、▼ 切换、4 秒自动收起 | 已加 |
| 旧的 `ClipboardPanel` 与 `SetClipboardPanelExpanded` | 展开式两子按钮 | 已删 |
| `IsCopyPasteBinding` | 用 Ctrl+C、Ctrl+V 两条配置合成一颗按钮 | 已改 |

阈值都在 `MainWindow.xaml.cs`：`CopyPasteHoldThresholdMs = 1000`、`CopyPasteBubbleDelayMs = 100`、`PasteBubbleAutoHideMs = 4000`。

## 为什么这样比「按住满 1 秒直接执行」好 {#why}

| 对照 | 满 1 秒直接粘贴 | 浮起后再点 |
| --- | --- | --- |
| 误触代价 | 手指多停一下就把剪贴板内容灌进文档、就开录屏 | 最多多浮一个按钮，点错才执行 |
| 用户可见 | 1 秒内没有任何反馈，只能事后看图标 | 浮起的按钮本身就是「现在可执行」的信号 |
| 松手时机 | 做完才发现松早了 | 执不执行由第二次点击决定 |
| 手感 | 长按即执行，不可撤回 | 多一次点击，换来一次确认 |

代价是多一次点击，以及「浮起」这件事本身需要学一次。气泡 4 秒后自动收起，误开也不会一直挡在主条上方。

## 还剩这几件 {#checklist}

- [x] 1 秒判定长按，1.1 秒浮起粘贴按钮
- [x] 浮起期间第三个按钮显示 ▼ + 粘贴图标 + 高亮，收起后回 ▲
- [x] 点粘贴后立刻收起气泡，回单按钮样式
- [x] 短按复制保留「✅ 已复制」提示
- [x] 截图/录屏照同样方式合并：短按发 Ctrl+Alt+A，浮起「录屏」走内置选区录制
- [x] 录屏中媒体按钮禁用，停止后恢复；旧配置里 Alt+Shift+R 仍按普通热键发
- [ ] 在平板上试一次：1 秒按住手感、浮起位置是否够得着
- [ ] 截图热键本身是否有效（Ctrl+Alt+A 需要目标程序接；Windows 自带是 Win+Shift+S）
