# Phase 0 工程初始化与验收

## 当前工程

- Windows 10 专业版 x64，现有 Unity 2020.3.35f1c2 LTS 已安装 Windows Standalone Build Support。复用当前工程和上级 Git 仓库。
- 原工程含模板场景、现成 UGUI 1.0.0、TextMeshPro 3.0.6 与 Test Framework 1.1.31。原场景保留，未登记为构建入口。
- 新增 `Assets/Scenes/Main.unity`，含主相机、EventSystem、以 1920×1080 为参考的 Canvas Scaler、等比舞台和红金欢迎面板。正文使用 Noto Sans SC 动态 TMP 字体，字体副本及 SIL OFL 1.1 位于 `Assets/Fonts/`。 [Google Fonts 字体来源](https://github.com/google/fonts/tree/main/ofl/notosanssc)
- `Assets/Editor/PhaseZero.cs` 提供场景生成和 Windows x64 批处理构建。工程资产包含从已安装 TMP 包导入的 Essential Resources。
- `Assets/Tests/PlayMode/` 包含场景与中文文字冒烟测试及压缩 XML 往返测试。`Config/` 和 `Resources/` 为外部配置及替换素材预留目录。
- `.gitignore` 排除本地 Unity 缓存、发布产物及运行记录。`AGENTS.md` 与 `README.md` 记录工程约束和开发入口。

## 批处理验收入口

以项目根目录为 `<project>`，使用与工程版本一致的 `Unity.exe`。

```text
Unity.exe -batchmode -projectPath "<project>" -runTests -testPlatform PlayMode -testResults "<project>/Logs/Phase0-playmode.xml" -logFile "<project>/Logs/Phase0-tests.log"
Unity.exe -batchmode -nographics -quit -projectPath "<project>" -executeMethod AnnualPartyLottery.Editor.PhaseZero.BuildWindows -logFile "<project>/Logs/Phase0-build.log"
```

## Phase 0 时的阶段计划

下表记录立项时的计划。当前阶段及后续执行顺序见 [Phase 5.0 记录](PHASE-5.0.md)。

| 阶段 | 实现和验收重点 |
| --- | --- |
| Phase 0 | 工程、主场景、中文字体、批处理与 Windows 构建冒烟 |
| Phase 1 | XLSX、JSON 数据模型及校验、外部路径、测试数据和日志 |
| Phase 2 | 无放回随机抽样、候选池、名额和状态机单元测试 |
| Phase 3 | 主持人界面、输入、奖项统计与中奖布局 |
| Phase 4 | 3D 姓名球、揭晓动画、粒子、音频与视觉优化 |
| Phase 5 | 权威 JSON、备份和恢复、导出、彩排隔离和失败重试 |
| Phase 6 | 端到端及故障测试、断网与目标硬件验收、Windows 彩排发布 |

Phase 0 提交后等待用户确认进入 Phase 1。

## 2026-12-07 验收

| 检查 | 结果 | 证据 |
| --- | --- | --- |
| 工程批处理导入、C# 编译、场景生成 | PASS | 同版本 Unity 退出码 0。见 `Logs/scene.log` |
| Main 场景进入 Play Mode、相机和 EventSystem、等比布局、三处中文文案字形和网格 | PASS | PlayMode 测试通过。见 `Logs/playmode.xml` |
| 无 Office 的 XLSX 技术验证 | PASS | Unity 运行时使用 `ZipArchive` 和 `XElement` 往返压缩的工作表 XML，保留字符串工号 `001`。完整工作簿解析安排在 Phase 1 |
| Windows Standalone x64 构建 | PASS | BuildReport 构建成功。见 `Logs/build.log` |
| Windows x64 独立程序启动 | PASS | PE 机器类型为 x64。以 1920×1080 启动参数运行 7 秒，D3D11 和 Mono 初始化成功。见 `Logs/Phase0-player.log` |
| 现场 LED、触控、完整抽奖流程、正式名单字形、断网与长时间运行 | NOT RUN | 现场硬件和正式名单尚未提供，抽奖业务按后续阶段实现 |

首次场景测试发现重复生成时引用了 TMP 默认字体，调整场景和字体加载顺序后，最终 PlayMode 结果为 2 通过、0 失败、0 跳过。编辑器启动时有本机 Unity Licensing Client 签名诊断，批处理测试和构建均成功结束。

本机冒烟构建位于 `Builds/Phase0/`。提交信息为 `feat: complete phase 0 project initialization`。
