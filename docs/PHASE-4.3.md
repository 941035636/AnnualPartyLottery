# Phase 4.3 金色能量球

## 基线与实现

恢复标签 `phase-4.3-before-energy` 指向 `87c69ff`。工程为 Unity 2020.3.35f1c2、内置渲染管线。现有姓名卡和摄像机都在 3D 特效层中，输出给 Screen Space Overlay Canvas 的中央 RawImage。沿用原场景、主持人操作、大屏布局及数据提交接口。

| 文件或目录 | 作用 |
| --- | --- |
| `Assets/Prefabs/LotteryEnergy.prefab`、`Assets/Scenes/Main.unity`、`Assets/Editor/PhaseFourEnergy.cs` | 保存被 Main 引用的特效 Prefab、粒子和核心渲染组件 |
| `Assets/Artwork/Energy/`、`EnergyChargeProfile.cs` | 保存 Inspector 可调曲线和可复用的能量核心、金色轨道及火花材质 |
| `LotteryEnergyEffectController.cs`、`EnergyOrb.shader`、`GalaOutput.shader` | 统一 EnergyLevel、切向发射、脉冲和收缩闪核。优先使用 ARGBHalf，按本机支持回落 ARGB32。局部 HDR Bloom 与边缘淡化仅作用于中央缓冲 |
| `NameSphere.cs`、`NameCard.cs`、`SphereMotionTrail.cs`、`GalaGold.shader`、`GalaRing.cs` | 多轴旋转、卡片文字与背板各自淡出、固定 48 个解析残影片、金色轨道及确认结果飞出 |
| `GalaScreens.cs`、`GalaAudio.cs` | 从既有起停与成功提交回调接入特效。蓄能曲线调整滚动音乐力度与音高 |
| `GalaScreenTests.cs` | 实跑分段采集与有上限的 25 秒持续极限测试 |

默认在 5 秒内经过 Idle、Accelerating、EnergyCharging 和 Overdrive。最终角速度上限为 1260°/秒，粒子发射上限 700 个/秒，粒子池上限 780 个，HDR 曲线峰值 4.5。达到极限后参数受限并保持，光效使用局部缓慢脉冲。停止后先由现有提交接口返回成功，然后进入 EnergyRelease，约 0.7 秒释放冲击波，约 1.2 秒从能量核心飞出最多 6 张预演卡，约 2.65 秒切入 WinnerReveal 和完整中奖名单。主页面保留既有点击去重和短防抖，首次加速阶段可提前停止。

## 1920×1080 实跑截图

[开始前](../Logs/Phase4.3-Screenshots/E01-Before.png) · [1 秒](../Logs/Phase4.3-Screenshots/E02-1sec.png) · [3 秒](../Logs/Phase4.3-Screenshots/E03-3sec.png) · [5 秒](../Logs/Phase4.3-Screenshots/E04-5sec.png) · [极限持续](../Logs/Phase4.3-Screenshots/E05-Overdrive.png) · [能量爆发](../Logs/Phase4.3-Screenshots/E06-Shockwave.png) · [姓名飞出](../Logs/Phase4.3-Screenshots/E07-Flying-Winners.png) · [最终中奖](../Logs/Phase4.3-Screenshots/E08-Winners.png)

## 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode 与 PlayMode | PASS，38 + 8 项，0 失败、0 跳过 |
| 连续彩排及提前停止 | PASS，1000 人、5 个奖项、39 个不同工号，逐轮复位，池外中奖者也能按确认结果飞出 |
| 极限保持与停止 | PASS，Overdrive 持续 25 秒，粒子存活数限制有效，停止按钮始终可用，释放后舞台复位 |
| 中奖提交边界 | PASS，既有会话提交与同轮失败重试回归通过。正式 JSON 写入及重启恢复当前尚未接入 |
| Windows x64 构建和独立启动 | PASS，本机启动并加载彩排数据 |
| 完整视频及现场 60 FPS | NOT RUN，本机未配置录制工具。现场机器、LED 和音响验收待测 |

前期一次 EditMode 批处理写出全通过结果后，Unity 编辑器退出时在 CoreBusinessMetrics 后台线程异常退出。最终 PlayMode、EditMode 和 Windows 构建均正常结束。

本机输出位于 `Builds/Phase4.3/`，日志位于 `Logs/Phase4.3-*`。提交信息为 `feat: complete phase 4.3 energy orb effects`。
