# 五个按键按指定顺序排列，Ctrl+Win 可切换按住状态

悬浮条依次显示 **Ctrl+Win、回车、粘贴、退格、ESC**。Backspace 将作为退格键正常解析；Ctrl+Win 按钮每点一次就按下或释放，并显示当前状态。

- Ctrl+Win 按下后保持为按住状态，直到再次点击、关闭程序或切换配置时释放。
- 自动把旧默认配置迁移成五键顺序。保留用户编辑过的配置，不覆盖。
- 重点检查退格按钮不崩溃，按住/释放顺序正确，拖动后仍可正常点击。

@answer scope="桌面悬浮条快捷键；状态按下由 SendInput 注入，程序退出时释放，测试使用空白文档"
@meta locale=zh-CN

## 新按钮顺序 {#buttons}

| 顺序 | 名称 | 按键 |
| --- | --- | --- |
| 1 | Ctrl+Win | `Ctrl+Win`，切换按住/释放 |
| 2 | 回车 | `Enter` |
| 3 | 粘贴 | `Ctrl+V` |
| 4 | 退格 | `Backspace` |
| 5 | ESC | `Escape` |

## Ctrl+Win 如何保持按下 {#toggle}

@workflow id=toggle-flow title="切换 Ctrl+Win 按住状态"
| idle | 未按下 | frontend |
| press | 点 Ctrl+Win | frontend |
| held | Ctrl 和 Win 保持按下 | backend |
| release | 再点一次 | frontend |
| clean | 释放 Ctrl 和 Win | backend |
| idle > press | | |
| press > held | | emphasis |
| held > release | 再点一次，或程序关闭 |
| release > clean | 发送 key-up，恢复键盘状态 |
| clean > idle | | |

退出程序时也必须释放仍按住的修饰键，避免目标系统残留 Ctrl 或 Win 状态。再次切换时按释放顺序反向发 key-up。

## 错误修正与验收 {#verify}

| 检查项 | 验收结果 |
| --- | --- |
| Backspace 解析 | `Backspace` 映射到 WPF `Key.Back`，按钮点击不会因无法识别而崩溃 |
| 默认顺序 | 首次启动及旧默认配置迁移后，显示上表五个按钮 |
| 用户配置 | 自定义配置继续保留，不因升级被覆盖 |
| Ctrl+Win 按住 | 第一次点击显示按下状态；第二次点击恢复未按下 |
| 清理 | 程序退出时释放已按下的修饰键 |
| 拖动后点击 | 拖动条目后各快捷键仍可点，不会误触发拖动 |

测试按键时先让空白目标应用获得焦点；不在有未保存内容的窗口测试 `Ctrl+V` 或 `Backspace`。
