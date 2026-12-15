# 全屏三维姓名星海与四等奖视觉原型

## 参考与实现

参考视频长约 14.74 秒。0–3 秒展示大小、亮度各异的近远姓名，约 10 秒可见姓名向中心收拢。片中姓名最终形成文字图案；本原型按需求将同一批姓名连续汇聚成三维球体。使用当前红金舞台和项目字体，主持操作遵循本次一键开奖流程。

每名候选人有独立的三维投影坐标、漂移速度和景深。开始时固定当帧位置，沿带弧度的轨迹汇聚。姓名对象及工号贯穿星海、汇聚和旋转。下一奖项重新读取业务候选快照，已中奖人全部移出。单人对象数随真实候选池变化，正式模式不会加入补位姓名。

| 四等奖时间 | 视觉及业务动作 |
| --- | --- |
| 0–3 秒 | 原有姓名实例汇聚，沿途带有金色拖尾。 |
| 3–8 秒 | 球体及能量轨共享旋转状态并逐渐加速。 |
| 8–10.5 秒 | 高速蓄能，使用金色流光、局部 HDR Bloom、轨迹和脉冲。 |
| 约 10.5 秒 | 自动发出本轮保存命令。成功后播放约 1 秒的冲击波和粒子扩散。 |
| 约 11.5–14 秒 | 两行五列、逐名显现。结束后开放下一奖项按钮。 |

表现状态为待机、汇聚、加速、极限、保存、引爆、结果和保护。正式模式启用自动流程，彩排可通过外部 `automaticCeremony` 启用。保存失败会停在保护态，技术人员按 F9 才可重试同一轮。一等奖确认后显示四列总榜，F8 可由技术人员重新导出，正式画面没有维护按钮。

`IAwardCeremony` 定义奖项时长、汇聚、蓄能、音效、引爆和结果列数与节奏。四等奖为「鎏金聚福」原型。三、二、一等奖暂用通用自动演绎，保留各自真实名额。后续替换其策略即可接入螺旋星河、多轴圆环和能量坍缩。

## 实测与校样

Windows x64 独立测试版使用 100 名合成员工完整跑完 10／8／5／1。实查 100 个姓名实例的工号、纵深、汇聚位置和实例连续性。重复输入未触发新轮次。四等奖保存后才引爆，结果为 10 人。下一奖项 90 个星海姓名中无四等奖赢家。最终总榜 24 人，重新启动保持完成状态。另以独立写入故障验证不开启未保存揭晓，F9 重试保持原轮次。单独以 1,000 名合成彩排名单检查姓名实例数量和画面密度。 [测试日志](../Logs/CeremonyPrototype/Acceptance/WindowsResults.txt)

最终原型重新执行 Unity 全部回归，EditMode **67/67**，PlayMode **8/8**。 [EditMode](../Logs/CeremonyPrototype/Acceptance/EditMode.xml) · [PlayMode](../Logs/CeremonyPrototype/Acceptance/PlayMode.xml)

以下为测试版以实际场景渲染的 1920×1080 校样。

- [待机星海](../Logs/CeremonyPrototype/Acceptance/01-starfield-idle.png) · [在途汇聚](../Logs/CeremonyPrototype/Acceptance/02-gather.png) · [成球](../Logs/CeremonyPrototype/Acceptance/03-formed-sphere.png)
- [蓄能](../Logs/CeremonyPrototype/Acceptance/04-overdrive.png) · [冲击波](../Logs/CeremonyPrototype/Acceptance/05-burst.png) · [四等奖两行五列](../Logs/CeremonyPrototype/Acceptance/06-ten-winners.png)
- [下一奖项星海](../Logs/CeremonyPrototype/Acceptance/07-next-starfield.png) · [中奖总榜](../Logs/CeremonyPrototype/Acceptance/08-leaderboard.png) · [1,000 人彩排星海](../Logs/CeremonyPrototype/Acceptance/dense-starfield.png)

[打开 Windows 测试版](../Builds/CeremonyPrototype-Windows/年会抽奖.exe)。构建目录已配置独立测试活动和测试名单。进入后在星海页单击「开始抽奖」。同一活动完成后启动会恢复总榜，若需从头复验，在该测试目录的 `Config/Settings.json` 使用新的测试活动标识。目标大屏的帧率、远距离可读性与正式名单仍需现场确认。
