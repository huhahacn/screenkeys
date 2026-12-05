# 项目架构规整：现状诊断与技能选型 {#restructure-skills}

全项目 4003 行 C# 里 `MainWindow.xaml.cs` 占 1751 行（43.7%），是唯一需要规整的上帝文件；Services 与 Views 已按职责分开。建议三技能接力：codebase-design 定边界、archify 画基线、writing-plans 出计划，执行沿用 Luna 拆单。

- 病灶单一：主窗口类混装按钮工厂、手势、气泡、面板、录屏、粘贴、配置接线七类职责。[](source:main)
- Services 层已有雏形：KeyboardSender 345 行、RecorderService 376 行、HoldGestureDetector 61 行，拆出去有现成落点。[](source:main)
- codebase-design 用 seam 与深模块词汇回答"缝开在哪、接口多大"，正对重新规整。
- 执行沿用本项目已验证的流程：小单串行、内容核对、构建测试、19/19 兜底。

@answer scope="00_screenkeys 架构规整 · 技能选型 · 确认后开工"
@meta locale=zh-CN
@source main title="源码现状（行数实测）" path=MainWindow.xaml.cs

## 现状诊断：问题集中在一处 {#diagnosis}

| 文件 | 行数 | 占比 | 判定 |
| --- | --- | --- | --- |
| MainWindow.xaml.cs | 1751 | 43.7% | 上帝文件，七类职责混装 {bad:拆} |
| RecorderService.cs | 376 | 9.4% | 职责单一 {good:健康} |
| KeyboardSender.cs | 345 | 8.6% | 职责单一，带 164 行测试 {good:健康} |
| MiniKeyboardWindow.xaml.cs | 228 | 5.7% | 独立窗口 {good:健康} |
| 其余 11 个文件 | 1303 | 32.6% | 服务与窗口各司其职 {good:健康} |
| 合计 | 4003 | 100% | 一个文件占掉近半 {#row-total} |

## 用什么技能 {#skills}

| 技能 | 角色 | 回答什么问题 |
| --- | --- | --- |
| codebase-design | 主技能 | 缝开在哪、模块接口多大、MainWindow 怎么切成深模块 |
| archify | 现状基线 | 规整前的组件图，规整后拿来对照 |
| writing-plans | 执行计划 | 把方案拆成可串行派发的小单 |
| delegate → Luna | 执行 | 沿用小单串行、内容核对、构建测试 |

## 执行顺序 {#steps}

@steps id=restructure-steps
| s1 | 画现状基线 | archify 出当前组件图，规整前后对照。 |
| s2 | 定模块边界 | codebase-design 读主窗口七类职责，给出拆分方案与缝的位置。 |
| s3 | 写执行计划 | writing-plans 拆成小单，每单限定 AllowedFiles。 |
| s4 | 串行执行 | 每单后 grep 核对、dotnet build、19/19 测试，再派下一单。 |

## 动工前要定的 {#confirm}

@callout id=open-question level=open-question title="三件事等你拍板"
顺序按 s1 到 s4 走吗？还是跳过基线图，直接进 s2 设计？
红线同意吗：只挪位置不改行为，19 个测试加手测清单兜底。
工作区还有 t15、t16 两单未提交，先提交再动工，还是边规整边攒？
