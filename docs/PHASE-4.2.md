# Phase 4.2 最终视觉精修

## 基线与范围

修改前工作区干净。恢复标签 `phase-4.2-before-ui` 指向 `ccaac87`。现有 Main 场景继续使用红色丝绸背景和 SIL OFL 1.1 授权的 Noto Sans SC。抽奖引擎、数据模型、人员名单读取、配置及提交存储接口延用现有代码。

## 文件与效果

| 文件 | 修改 |
| --- | --- |
| `Assets/Scenes/Main.unity`、`Assets/Editor/PhaseFour.cs` | 保存精修后的场景，单独输出 `Builds/Phase4.2/` |
| `Assets/Scripts/Animation/NameSphere.cs`、`GalaGold.shader`、`Assets/Scripts/UI/GalaRing.cs` | 姓名卡池上限 106 张，按深度衰减卡片和隐藏最暗背面，保留 Fibonacci 位置，使用真实 3D 轨道和侧边礼花 |
| `Assets/Scripts/UI/LotteryScreen.cs`、`UiKit.cs` | 半透三栏、亮金标题及数字、奖品底座、文字对比和状态文字间距 |
| `Assets/Scripts/UI/WinnerScreen.cs`、`GalaSunburst.cs`、`GalaCardTrim.cs` | 标题浮雕与弹出、金色放射光、金角和流光卡片。单人居中放大，10 人两行五列，更多继续分页 |
| `Assets/Scripts/UI/GalaScreens.cs` | 在轮次提交确认后起播视觉时间轴。中奖页出现时同步礼花与音效，首组卡片入场后才允许点击或按 Enter 继续 |
| `Assets/Tests/PlayMode/GalaScreenTests.cs` | 增加单人及 10 人截图，检查 106 张渲染上限，以及入场时 Enter 无法跳过 |

从主持人停止抽奖且现有提交接口返回成功起，默认用 2.5 秒减速。约 1.5 秒起增强舞台中央光效，最后约 0.72 秒预演最多 6 张已确认卡片。随后切到中奖页，标题和音效同步进入，姓名卡按确认顺序逐张弹出。礼花扩散后留下低强度动态粒子，获奖页面由主持人主动关闭。多人预演只取首批，正式展示包含本轮所有已确认结果。

当前彩排存储在程序进程内。回归覆盖轮次提交与故障重试。JSON 文件可靠保存和重启恢复尚未接入，因此本包继续作为 Windows 彩排版本。

## 实际运行截图

以下文件由 Unity PlayMode 实际驱动主持人流程并按 1920×1080 渲染。名单均为虚构测试数据。

- [欢迎](../Logs/Phase4.2-Screenshots/01-Welcome.png)
- [等待抽奖](../Logs/Phase4.2-Screenshots/02-Lottery.png)
- [正在抽奖](../Logs/Phase4.2-Screenshots/02b-Rolling.png)
- [单人中奖](../Logs/Phase4.2-Screenshots/03-Winner-1.png)
- [10 人中奖](../Logs/Phase4.2-Screenshots/03-Winners-10.png)
- [全部奖项完成](../Logs/Phase4.2-Screenshots/04-Complete.png)

## 2026-12-08 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode 与 PlayMode | PASS，38 + 7 项，0 失败、0 跳过 |
| 彩排流程 | PASS，1000 人、5 个奖项、39 个不同工号，覆盖分批、切换和名额限制 |
| 结果及交互 | PASS，验证实际结果卡、池外中奖、轮次提交及同轮重试。鼠标按钮和键盘指令通过 PlayMode 回归 |
| 字体、排布和揭晓 | PASS，逐项检查实跑截图，自动验证单人、两行五列、24 人分页和揭晓期间的继续保护 |
| Windows x64 构建与独立启动 | PASS，加载 1000 名虚构人员及 5 个奖项。最终日志未发现脚本编译、着色器或运行异常 |
| 正式 JSON 落盘及重启恢复 | NOT RUN，当前版本尚未接入 |
| 现场 LED、物理触控、音响及目标机器帧率 | NOT RUN，需在现场设备验收 |

日志位于 `Logs/Phase4.2-*`。提交信息为 `feat: complete phase 4.2 final gala visuals`。
