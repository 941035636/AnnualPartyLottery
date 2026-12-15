# Phase 2.1 · B 沉浸星海精修

2026-12-14。以 B 为唯一基线，修改前本地恢复点为 `annual-party-phase-2.1-before-b`（`9f8cab5`）。保留原场景、背景、标题、奖项人数、底部操作区与自动开奖时间轴。本轮等待人工验收。

## 查看效果

[运行 Windows x64 彩排版](../Builds/Phase21B-Windows/年会抽奖.exe) · [500 人待机](../Logs/Phase21B/Rehearsal/record-500/idle.png) · [30.5 秒连续实录](../Logs/Phase21B/Rehearsal/record-500/continuous.mp4) · [四等奖揭晓](../Logs/Phase21B/Rehearsal/record-500/result.png)

测试版使用独立的 500 人彩排文件，开启自动开奖。首页按空格进入，待机再按空格开始。无需选择方案。源工程的彩排设置及原名单均未覆盖，原配置未开启自动演绎时仍走旧彩排流程。

## 运行代码与范围

- `Assets/Scripts/Animation/NameStarfield.cs` 保留 B 的五层透视、漂浮和螺旋汇聚。取消旧校样切换，按实测字框进行邻近避让，在标题及按钮周围留空。以 60 Hz 步进计算间距并逐帧插值。近景错时从两翼接近，透视放大后在边缘减弱。抽奖开始时，沿用每个姓名当前的位置和对象。
- `Assets/Scripts/Animation/NameCard.cs` 在设置候选名单时测量文字，根据长姓名扩展排版宽度。旧版 1000 人中有 1 条截断，新版三档探针均为 0。
- `Assets/Scripts/Animation/NameSphere.cs` 仅在全屏星海模式把相机远裁面由 30 扩到 60，覆盖原先 30.5～43.5 的深层及运动范围。将待机星尘发射量由每秒 9～17 个调整至 15～24 个，存活上限 208，汇聚时停止新增。
- 文档同步更新 `README.md`、`ART_DIRECTION.md` 和 `docs/PHASE-2.1.md`。测量脚本、独立名单和日志在 [验证目录](../Logs/Phase21B/)，不会进入交付版运行程序集。

## 同名单实测

使用独立合成的 [100 人](../Logs/Phase21B/Rosters/100.xlsx)、[500 人](../Logs/Phase21B/Rosters/500.xlsx)、[1000 人](../Logs/Phase21B/Rosters/1000.xlsx) 名单。每百人有 27 个二字名、68 个三字名、4 个四字名、1 个较长姓名。三档使用相同前缀。姓名与测试编号分列，未访问或替换正式员工数据。

| 人数 | 原 B 中远景重叠率 | 本轮重叠率 | 平均可见人数变化 | 本轮待机平均 FPS | P95 帧时间 |
|---:|---:|---:|---:|---:|---:|
| [100](../Logs/Phase21B/Verified/measure-100/sample-13.png) | 37.64% | 0.68% | 67.5 → 99.5 | 400.6 | 2.92 ms |
| [500](../Logs/Phase21B/Verified/measure-500/sample-13.png) | 77.00% | 2.63% | 322.7 → 499.4 | 197.4 | 5.79 ms |
| [1000](../Logs/Phase21B/Verified/measure-1000/sample-13.png) | 89.83% | 4.93% | 631.2 → 999.4 | 115.5 | 9.79 ms |

每档待机 10 秒，每 0.5 秒采一次，共 21 次。计入中心在屏内、未被裁剪面剔除且不透明度至少为 0.35 的姓名。用 TMP 排版框宽度和 74% 行高估计字面范围。深度至少为 14 的姓名与任一其他姓名相交超过较小框面积的 20%，本次记为受影响一次。重叠率按中远景受影响人次除以可见中远景人次计算。该值是包围框估算，不能代表实际字形遮挡像素比例。三档待机均未检出文字框超过自身面积 20% 侵入标题、奖项文字或按钮范围。

[原 B 采样](../Logs/Phase21B/Baseline/summary.csv) · [本轮采样](../Logs/Phase21B/Verified/summary.csv) · [计算方法](../Logs/Phase21B/Measure.py)

Windows 独立客户端，Unity 2020.3.35f1c2，Quadro K4200，D3D11。预热后，单独测量两级相机 1920×1080 离屏渲染并读回像素同步，至少 5 秒，不同时录制视频。数据仅代表本机待机表现。原始帧时间统计见 [100 人](../Logs/Phase21B/Verified/perf-100/perf.csv)、[500 人](../Logs/Phase21B/Verified/perf-500/perf.csv)、[1000 人](../Logs/Phase21B/Verified/perf-1000/perf.csv)。

## 画面复核与限制

- 核对 [两翼近景选帧](../Logs/Phase21B/Rehearsal/record-500/pass.png)，可见近景向左下边缘移动、放大和回落，后方姓名有不同方向及速度。500 人样本中同一近景姓名可见高度变化最大约 2.02 倍，原 B 为 1.48 倍。
- 录屏约 15.5 秒触发开始。[连续汇聚选帧](../Logs/Phase21B/Rehearsal/record-500/transition.png) 和 [全程选帧](../Logs/Phase21B/Rehearsal/record-500/overview.png) 覆盖汇聚、旋转、能量球、收缩及结果。探针确认原姓名对象到达球面，彩排四等奖为 10 人。视频为实际相机画面，无音轨，30 FPS 共 915 帧，855 帧为独立采集，60 帧沿用前帧以保持实时时长。[录制计数](../Logs/Phase21B/Rehearsal/record-500/video-timing.txt)
- 1000 人时局部小字仍会交叠，汇聚后球面相对密集。近景在边缘会短暂出画。远距离读字及会场设备的实际流畅度待现场确认。

## 回归

- [EditMode 67/67](../Logs/Phase21B/EditMode/Results.xml)，含一万场模拟。[PlayMode 8/8](../Logs/Phase21B/PlayMode/Results.xml)。[无探针测试版构建](../Logs/Phase21B/Preview/Unity.log) 和 [启动记录](../Logs/Phase21B/Preview/rehearsal.jsonl) 均已检查。
- 使用独立测试事件和 100 名合成员工执行正式模式四轮流程，依次开出 10、8、5、1 人，24 个不同编号。每轮校验持久化数量，已中奖编号未进入后续星海。[流程日志](../Logs/Phase21B/Verified/flow-100/player.log) · [测试汇总](../Logs/Phase21B/Verified/flow-100/中奖汇总.xlsx)
- 与本轮开始前恢复点相比，[运行脚本及主场景比对](../Logs/Phase21B/Verified/ChangedRuntime.txt) 只有上述三个动画文件变化。[对照核心冻结标签](../Logs/Phase21B/Verified/CoreHashes.csv) 时，配置模型和读取器存在早期原型已加入的 `automaticCeremony` 字段差异。本轮未改这些文件，随机引擎、候选池、去重、奖项、记录提交、恢复、导出均保持原样。
