# AnnualPartyLottery

2027 年会盛典大屏抽奖系统。以 1920×1080 红色鎏金界面运行，由主持人在 Windows 客户端直接操作。

当前版本为 GoldenGala。默认使用 50 人独立彩排名单与 B 方案「沉浸星海」。单击开始后依次自动完成汇聚、蓄能和开奖，保存成功后揭晓。由主持人确认进入下一奖项或查看总榜。

四等奖「鎏金聚福」采用金色旋转球，三等奖「星河揽福」采用立体螺旋星系，二等奖「五福临门」采用五球光流联动，一等奖「万众归一」采用漩涡坍缩与全屏庆典。候选人数减少时由星尘与光轨补充画面，姓名仍来自本轮候选名单。

- Unity 2020.3.35f1c2，Windows x64，UGUI 与 TextMeshPro。
- 唯一构建场景为 `Assets/Scenes/Main.unity`。原模板场景保留在 `Assets/Scenes/SampleScene.unity`。
- 项目约束见 [AGENTS.md](AGENTS.md)，开发计划、批处理入口和实测结果见 [Phase 0 验收记录](docs/PHASE-0.md)。
- 配置、名单隔离及测试入口见 [Phase 1 验收记录](docs/PHASE-1.md)。
- 抽样规则、轮次状态、提交约定及验收见 [Phase 2 验收记录](docs/PHASE-2.md)。
- 大屏界面、输入约束、素材来源及验收见 [Phase 3 验收记录](docs/PHASE-3.md)。
- 姓名球、揭晓特效、外部音频及验收见 [Phase 4 验收记录](docs/PHASE-4.md)。
- 姓名球、舞台画面及视觉回归见 [Phase 4.1 验收记录](docs/PHASE-4.1.md)。
- 揭晓时间轴、六张实跑截图及业务回归见 [Phase 4.2 验收记录](docs/PHASE-4.2.md)。
- 极限蓄能、能量释放及八张实跑截图见 [Phase 4.3 验收记录](docs/PHASE-4.3.md)。
- 统一旋转、15 秒蓄能及实录见 [Phase 4.4 验收记录](docs/PHASE-4.4.md)。
- 金色风暴、周期涌动、实录与 1080p 测量见 [Phase 4.5 验收记录](docs/PHASE-4.5.md)。
- [Phase 5.0](docs/PHASE-5.0.md) 记录吉祥物系统移除与工程清理。
- 正式抽奖实现见 [Phase 1.0B](docs/PHASE-1.0B.md)，可靠性和冻结记录见 [Phase 1.0C](docs/PHASE-1.0C.md)。
- [姓名星海与四等奖原型](docs/PHASE-2-STARFIELD-PROTOTYPE.md) 和 [四大奖项演绎](docs/FOUR-AWARDS.md) 记录了此前版本的演进。
- 当前姓名星海采用 B「沉浸星海」，见 [中文姓名实录与实测](docs/PHASE-2.1B.md)。[初版对比记录](docs/PHASE-2.1.md)仅供追溯。
