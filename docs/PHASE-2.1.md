# Phase 2.1 全屏三维姓名星海视觉精修

> 历史校样记录。已选定 B「沉浸星海」。当前版本、启动方式及模拟中文姓名验证见 [B 方案精修记录](PHASE-2.1B.md)。下文的方案切换参数仅适用于旧测试包。

## 范围与恢复点

开始前保留原型 Git 标签 `annual-party-phase-2-prototype`，提交 `a8b9473`，并在 `Backup/Phase21-Prototype-20261212-124924/Pre-Phase21.zip` 保存工程快照。核心冻结仍是 `annual-party-phase-1.0C-core`。已核对随机引擎、正式奖项、会话状态机、工号导入、持久化和 Excel 输出文件与冻结标签的 Git 内容哈希一致。

## 三套视觉

三套方案使用同一红绸背景、摄像机视场、1920×1080 输出和同批合成名单。每个工号对应一个姓名对象。五层分别设置目标字号、初始深度、速度和亮度，再在真实透视中连续改变位置。密集名单使用少量大字号近景和更多中远景，低人数用非姓名粒子填补画面的空处。待机、汇聚和低速球面使用同一批纯文字对象。已中奖身份由原业务状态机从后续快照中排除。

取消自动舞台左侧常驻奖品区，顶部显示年会、抽奖、当前奖项和人数。收敛动线约束在标题和底部操作区之外，弱化固定中心光。待机仅显示底部开始按钮。缺失奖品写入技术诊断日志，展示画面省略缺失内容。实际奖品信息与真实配置仍保留。

| 方案 | 实测画面特点 | 500 人截图 | 待机录像 | 连续汇聚录像 |
| --- | --- | --- | --- | --- |
| A 典雅鎏金 | 位移最小，字面稳定，适合优先考虑清晰度的投影环境。 | [截图](../Logs/Phase21/Verified/A/Video/idle.png) | [15.4 秒](../Logs/Phase21/Verified/Delivery/A-idle.mp4) | [汇聚](../Logs/Phase21/Verified/Delivery/A-gather.mp4) |
| B 沉浸星海 | **推荐**。近景亮度清晰，远景仍有可见层次，横向流动和纵深变化较均衡。 | [截图](../Logs/Phase21/Verified/B/Video/idle.png) | [15.4 秒](../Logs/Phase21/Verified/Delivery/B-idle.mp4) | [汇聚](../Logs/Phase21/Verified/Delivery/B-gather.mp4) |
| C 空间穿梭 | 纵深旅行幅度与视差最明显，近景掠过更活跃，最密时画面更满。 | [截图](../Logs/Phase21/Verified/C/Video/idle.png) | [15.4 秒](../Logs/Phase21/Verified/Delivery/C-idle.mp4) | [汇聚](../Logs/Phase21/Verified/Delivery/C-gather.mp4) |

[三套待机并排](../Logs/Phase21/Verified/Delivery/A-B-C.png) · [录像汇聚选帧](../Logs/Phase21/Verified/Delivery/A-B-C-video-gather.png) · [录像成球选帧](../Logs/Phase21/Verified/Delivery/A-B-C-video-sphere.png)

校样从实际 Windows 客户端运行期间的 Unity 相机渲染生成。每套保留一段连续原始录像，跨越 15.5 秒待机、一次开始触发、三秒汇聚及低速成球。交付用剪辑从同一段录像截出。视频采用 24 FPS 输出。编码跟不上实时采样的少量槽位保留上一渲染帧，原始渲染和保留帧数量见各方案 `Video/video-timing.txt`。

## 性能与业务验证

Windows x64 Unity 2020.3.35f1c2，D3D11，Core i5-12400F 和 Quadro K4200。每组在独立客户端进程中先预热，按 1920×1080 离屏真实渲染姓名和 UI 两级相机，GPU 读回 1 像素同步后统计至少 5 秒的墙钟帧时间。测量期间关闭视频编码，没有垂直同步和投影链路的刷新率限制。P95 是实际帧时间的第 95 百分位，Unity 分配内存不等同于显存。

| 方案 | 100 人平均 FPS | 500 人平均 FPS | 1000 人平均 FPS | 1000 人 P95 帧时间 |
| --- | ---: | ---: | ---: | ---: |
| A | 371.5 | 155.7 | 87.4 | 14.1 ms |
| B | 300.5 | 121.1 | 70.1 | 17.2 ms |
| C | 280.5 | 100.7 | 55.3 | 20.5 ms |

B 在本机 1000 人测试中平均超过 60 FPS，P95 帧时间仍略高于 16.7 ms。C 在 1000 人时平均低于 60 FPS。会场设备上的输出刷新、采集和帧率需现场确认。 [九组完整性能数据及分位数](../Logs/Phase21/Verified/Delivery/Performance.csv)

| 方案 | 100 人截图 | 500 人截图 | 1000 人截图 |
| --- | --- | --- | --- |
| A | [100](../Logs/Phase21/Verified/A/100/1920x1080.png) | [500](../Logs/Phase21/Verified/A/500/1920x1080.png) | [1000](../Logs/Phase21/Verified/A/1000/1920x1080.png) |
| B | [100](../Logs/Phase21/Verified/B/100/1920x1080.png) | [500](../Logs/Phase21/Verified/B/500/1920x1080.png) | [1000](../Logs/Phase21/Verified/B/1000/1920x1080.png) |
| C | [100](../Logs/Phase21/Verified/C/100/1920x1080.png) | [500](../Logs/Phase21/Verified/C/500/1920x1080.png) | [1000](../Logs/Phase21/Verified/C/1000/1920x1080.png) |

- Unity EditMode **67/67**，PlayMode **8/8**。核心业务模拟 10,000 场通过。 [EditMode](../Logs/Phase21/Verified/EditMode.xml) · [PlayMode](../Logs/Phase21/Verified/PlayMode.xml)
- Windows 独立流程实跑按 10、8、5、1 开出 24 个不同工号，每轮先提交记录，后续星海无已中奖工号。全部结果仍可导出 Excel。 [流程日志](../Logs/Phase21/Verified/CoreFlow/player.log) · [四等奖结果](../Logs/Phase21/Verified/CoreFlow/fourth-result.png)
- 人数矩阵实际读取 100、500、1000 条独立合成记录。每组核对星海工号数量、一人一对象和无姓名卡片背板，录像另取关键帧核对展现及汇聚节奏。
- 实际截图及抽取的录像选帧已用于校验标题、按钮、候选文字及汇聚轨迹。1000 人方案的中远景仍可出现自然遮叠，需要在最终投影距离确认整体密度。

## 修改文件

- `Assets/Scripts/Animation/NameStarfield.cs`、`NameCard.cs`、`NameSphere.cs`。五层坐标、参数切换、纯文字池、透视景深和微粒。
- `Assets/Scripts/UI/LotteryScreen.cs`、`GalaScreens.cs`、`WinnerScreen.cs`。舞台构图、奖项信息和未配置奖品的公开显示。
- `ART_DIRECTION.md`、`README.md`、本报告。其他奖项专属效果、场景和正式名单保持现有版本。

## Windows 预览与验收

[A 典雅鎏金](../Builds/Phase21-Windows/Preview-A.cmd) · [B 沉浸星海](../Builds/Phase21-Windows/Preview-B.cmd) · [C 空间穿梭](../Builds/Phase21-Windows/Preview-C.cmd)。预览目录预置同一 500 人彩排名单。也可对同一可执行文件传入 `--starfield=A`、`B` 或 `C`。未传参时预览暂用 B，最终风格仍由人工选择。

随附 `人员名单.xls` 仅做只读结构检查。它是旧 BIFF 格式，首表有 42 个非空行、单列，缺少当前正式导入器要求的工号和姓名表头。附件未用于校样或修改正式名单。

本阶段暂停于 A/B/C 选择节点。目标会场设备性能与远距离读字效果待确认。

