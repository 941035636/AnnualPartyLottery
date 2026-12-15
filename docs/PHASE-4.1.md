# Phase 4.1 舞台视觉专项

## 审计与回退

修改前工作区干净。Git 标签 `phase-4.1-before-ui` 指向 Phase 4 提交 `4e239a7`。现有界面保存在 Main 场景，由编辑器脚本生成；项目未使用自定义 Prefab。中文字体继续使用 Noto Sans SC 和原有 SIL OFL 1.1 授权文件。沿用现有红色丝绸位图。

抽奖流程经过 `GalaScreens` 的主持人指令入口进入既有抽奖控制器，确认后的轮次结果传给 `NameSphere` 和 `WinnerScreen`。专项风险是放大后的裁切、远近卡片重叠、粒子干扰、按钮状态与中奖页排版，均通过渲染截图和原流程回归检查。

## 修改文件

| 文件 | 修改 |
| --- | --- |
| `Assets/Scenes/Main.unity`、`Assets/Editor/PhaseFour.cs` | 保存现有场景的舞台布局和透视相机，新增 Phase 4.1 独立构建入口 |
| `Assets/Scripts/UI/GalaSurface.cs`、`GalaGlow.cs`、`GalaAtmosphere.cs`、`GalaRing.cs` | 圆角渐变、柔光、浮金微粒和低亮动态轨道 |
| `Assets/Scripts/UI/UiKit.cs`、`GalaScreens.cs`、`WelcomeScreen.cs` | 红金调色、按钮状态、丝绸背景光层和欢迎页字体 |
| `Assets/Scripts/UI/LotteryScreen.cs` | 放大居中标题和舞台区域，弱化两侧框线，增大奖品图，加金色底座与进度条，更新统计时只缩放文字 |
| `Assets/Scripts/UI/WinnerScreen.cs` | 金色标题与奖项名、庆祝光层、姓名卡片逐个放大并保持原分页边界 |
| `Assets/Scripts/Animation/NameSphere.cs`、`NameCard.cs`、`GalaGold.shader`、`GalaOutput.shader` | 保留 Fibonacci 球面采样，以透视相机放大主体。加强前景对比、衰减后景、提高渲染纹理清晰度、改善半透明合成和礼花 |
| `Assets/Tests/PlayMode/GalaScreenTests.cs` | 滚动截图在停止按钮的颜色过渡结束后采集 |
| `README.md`、`docs/PHASE-4.1.md` | 阶段说明及验收证据 |

透视视场角从 38° 调至 29°，配合等比例显示区域，中心投影尺寸增加约 35%。抽奖引擎、数据模型、XLSX、JSON 配置、主持人指令处理和保存边界沿用 Phase 4。当前源码用会话内存保存彩排轮次，JSON 落盘和重启恢复仍由 Phase 5 交付。

## 2026-12-08 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode 核心业务 | PASS，38 项，含重复中奖限制、奖项切换、确认失败与同轮重试 |
| Unity PlayMode | PASS，7 项，覆盖单人及多人抽奖、24 人分页、奖项切换和结果保留 |
| 全流程 | PASS，1000 人中抽出 39 个不同工号，覆盖全部 5 个彩排奖项 |
| 中奖记录保存 | PASS，覆盖彩排会话提交与测试存储重试；JSON 文件及重启恢复为 NOT RUN |
| Unity 1920×1080 渲染 | PASS，检查等待、滚动、飞出、中奖与全场完成 |
| Windows x64 构建和独立启动 | PASS，独立程序加载 1000 名虚构人员及 5 个奖项 |
| 现场 LED、物理触控与目标机器运行指标 | NOT RUN |

最终 Unity 测试 45 项通过，0 失败，0 跳过。复用构建副本时出现过 TMP 字体材质加载异常，恢复源码字体资产与 TMP 资源后重新完整运行测试和构建。最终运行日志无脚本编译错误、着色器错误或业务运行异常。

截图位于 `Logs/Phase4.1-Screenshots/`，测试和启动日志位于 `Logs/Phase4.1-*`，Windows 彩排版位于 `Builds/Phase4.1/`。
