# Phase 4 3D 姓名球与揭晓效果

## 实现

- `Assets/Scripts/Animation/` 使用 Unity 透视相机、Transform 和 Fibonacci Sphere 坐标生成姓名球。卡片面朝相机，按空间深度调整大小和透明度。等待时慢转，开轮后加速并滚动映射名字，进入揭晓时按配置减速。
- 姓名球显示池遵守 `maxVisibleCards`，并以 240 张为渲染上限。抽样仍使用完整锁定候选池。相机仅在抽奖与中奖页输出，视觉路径通过 960×640 纹理合成到原大屏。
- 已确认结果按工号定位飞出起点。不可见的中奖者使用同一个飞出卡片池呈现。多人批次最多同时飞出 6 张，全部展示后切到可分页的中奖页。两套 Unity Particle System 分别负责球体金色粒子和获奖礼花。
- `Assets/Scripts/Services/GalaAudio.cs` 通过 AudioSource 播放并交叉淡化背景音乐与滚动音乐。中奖音效随揭晓只触发一次。内置三段音频由本项目用合成音符程序化制作，音量和开关读取 Settings.json。
- 可以在程序相邻的 `Resources/Music/` 放置 `Welcome.wav`、`Rolling.wav` 和 `Winner.wav`。同名 WAV 缺省时查找 OGG，存在但解码失败时使用内置音频并记录日志。外部文件通过本机文件 URI 加载。
- `Assets/Editor/PhaseFour.cs` 保存 Main 中的独立渲染场景和音频组件。Windows x64 彩排构建入口为 `AnnualPartyLottery.Editor.PhaseFour.BuildWindows`，输出到 `Builds/Phase4/`。

彩排启用会话内存存储。Phase 5 接入 JSON 提交、备份、Excel 导出与重启恢复，再开放正式抽奖。

## 2026-12-08 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode 与 PlayMode | PASS，38 + 7 项通过，0 失败、0 跳过 |
| 全流程彩排 | PASS，1000 人候选池、5 个奖项、39 个不同工号，飞出卡片数与中奖名单一致 |
| 未显示候选者中奖 | PASS，可见池中没有中奖者时，飞出卡片仍取自已确认的工号和姓名 |
| 1920×1080 视觉与粒子 | PASS，检查姓名球、飞出及中奖页截图，自动测试确认获奖粒子发射 |
| Windows x64 构建和启动 | PASS，独立程序载入彩排配置 |
| 外部音频 | PASS，Windows 独立程序从本机目录成功加载替换 WAV |
| 现场音响、LED、实体触控、目标机器帧率与 4 小时连续运行 | NOT RUN，待现场与发布阶段测试 |

本机证据位于 `Logs/Phase4-*`。提交信息为 `feat: complete phase 4 lottery animation`。
