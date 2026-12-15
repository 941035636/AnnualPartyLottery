# Phase 4.4 统一旋转与 15 秒渐进蓄能

## 修改范围

恢复标签 `phase-4.4-before-sync` 指向 `7493b28`。旧效果中姓名卡、内部纹理和外轨道各有独立旋转来源。当前基线的右侧人数面板实际仍在 Main 中显示，现按本次要求从画面隐藏，保留其他控件坐标、抽奖业务和中奖页。

- `SphereMotion.cs` 持有归一化轴、双精度累计角度、角速度、角加速度、能量等级与开抽累计时间。每步以新旧角速度做梯形积分，开始、停止和转入极限时延续原角度。
- `NameSphere.cs`、`GalaRing.cs` 和 `SphereMotionTrail.cs` 读取共享快照。三层残影按共享运动反推最近的快门采样姿态。极限保持时残影和光带继续呈现。
- `LotteryEnergyEffectController.cs` 把共享姿态的逆矩阵传给 `EnergyOrb.shader`。纹理和外层姓名卡使用同一坐标系。Shader 的时间只调制小幅纹理扰动和释放冲击波。
- 发射器使用 `ω × r` 计算切线速度，并叠加受限径向速度和扰动。粒子及拖尾在世界空间模拟，飞出后不受球转动影响。仍沿用粒子池上限和局部 HDR。
- `EnergyChargeProfile.cs` 与 `Assets/Artwork/Energy/Energy Profile.asset` 将默认蓄能设为 15 秒，可在 Inspector 调整。0–3 秒保留清晰卡片，3–6 秒出现微弱能量和短尾迹，6–10 秒强化残影，10–15 秒逐步融合，之后在设定上限持续。原起停去重仍生效，蓄能周期不锁住停止操作。
- `PhaseFourSync.cs` 保存 15 秒曲线和粒子 Prefab 设置，构建输出到 `Builds/Phase4.4/`。录制只来自 Editor PlayMode 验收流程。 [Unity 2020.3 MediaTime API](https://docs.unity3d.com/2020.3/Documentation/ScriptReference/Media.MediaTime-ctor.html)

## 球体运动状态

`NameSphere.Motion` 提供共享快照。停止里程碑在现有提交返回成功后发出，冲击波和揭晓使用同一释放时间轴。

## 实跑证据

[完整录屏](../Logs/Phase4.4-Orb-Charge.mp4) 由实际运行场景逐帧编码，不含音轨，并保留实际帧时间戳。

录屏包含慢启动、持续加速、高速、极限蓄能、25 秒持续极限、停止和最终中奖。另在 `Logs/Phase4.4-Screenshots/` 保存 1920×1080 代表画面。

## 业务边界

现有彩排提交、故障重试、完整候选池及重复中奖规则纳入回归。正式 JSON 落盘和重启恢复仍不在本次专项范围。

## 2026-12-09 验收

| 检查 | 结果 |
| --- | --- |
| 旋转一致性 | PASS，验证累计角度积分、减速连续性、Shader 逆矩阵及轨道姿态 |
| 时序与交互 | PASS，验证 2、4.5、8、12 秒阶段、15 秒进入极限、25 秒极限保持、提前停止及连续多轮 |
| 粒子 | PASS，验证世界空间模拟和 780 存活上限 |
| Unity 与 Windows | PASS，39 个 EditMode、8 个 PlayMode，Windows x64 构建及独立启动通过 |
| 实录 | PASS，46.00 秒、1280×720、1352 帧，平均 29.39 帧/秒，P95 视频帧间隔 33ms，最长 167ms |
| 现场 1920×1080 帧率 | NOT RUN，视频采样包含编码开销，现场效能待测 |

一轮 EditMode 测试写出全通过结果后编辑器退出异常，改用图形批处理重跑成功。日志位于 `Logs/Phase4.4-*`。
