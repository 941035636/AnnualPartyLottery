# Phase 1.0A 工程审查

审查基线为 2026-12-12 的本地工作区，项目最近一次提交是 `483b0b2`，吉祥物清理已进历史，现有恢复点包含 `phase-4.5-frozen` 和更早的 Phase 4.1–4.5 标签。旧角色制作标签仍在 Git 历史中。Git 根为 `F:\WorkSpace\Project\Unity`，审查限定在本抽奖工程目录。工作区已有首页调整、TMP 字体资产修改和未跟踪的 `WelcomeBackdrop.png` 及元文件。测试副本包含这些当前素材。本轮只新增七份 Markdown，未提交。

## 工程入口与依赖

| 范围 | 当前证据 |
| --- | --- |
| 项目与构建 | `ProjectSettings/ProjectVersion.txt` 为 Unity 2020.3.35f1c2，`GraphicsSettings.asset` 使用 Built-in Render Pipeline。UGUI 1.0.0、TMP 3.0.6、Test Framework 1.1.31。`EditorBuildSettings.asset` 只启用 `Assets/Scenes/Main.unity`。`PhaseOne.BuildWindowsTo` 构建 StandaloneWindows64，复制配置、彩排名单与字体许可，创建外部素材目录。 |
| 启动与配置 | `AppManager.Awake` 通过 `EventPaths` 从 `Application.dataPath` 上一级加载 `Settings.json`，由 `ConfigService` 读取奖项、调用 `ExcelService`，错误反馈给首页。正式名单路径存在，内容未读取。默认 `rehearsal`，当前样例为五个奖项共 39 个名额。 |
| 场景与界面 | `GalaScreens.Start` 装配入口，`WelcomeScreen`、`LotteryScreen`、`WinnerScreen` 管理首页、抽奖和结果页。右侧统计面板的场景对象仍存在且已禁用。静态依赖含首页 `WelcomeBackdrop.png`、场内 `GalaBackdrop.png` 与奖品占位图。运行时可读取 `Resources/Background.png`、Logo 和按配置相对路径加载的奖品图。 |
| 球体与特效 | `Main` 引用 `LotteryEnergy.prefab`。递归依赖包含 `Energy Profile.asset`、`Energy Core.mat`、`Gold Energy Ribbon.mat`、`Centrifugal Spark.mat` 以及 `EnergyOrb.shader`、`GalaGold.shader`。`GalaOutput.shader` 也在场景依赖。`NameSphere` 消费 `CandidatesForDisplay`，可见卡片上限 106。`SphereMotion` 提供统一姿态，场景配置为 15 秒蓄能、2.65 秒释放。 |
| 名单与开奖依赖 | `LotteryController.Start` 按当前未中奖员工编号冻结候选池；`Stop` 调用 `LotteryEngine`。`LotteryRoundResult` 在当前轮存储成功后才用于揭晓。上述业务类型是 C# 调用依赖，Unity 资源依赖清单无法单独覆盖。 |
| 动态素材与历史资源 | `GalaAudio` 使用场景内置 WAV 及外部音频；背景通过 `Texture2D` 加载静态图片。场景没有 `VideoPlayer`。`OrbVideoCapture` 位于 PlayMode 测试路径，现有 MP4 为球体验证录屏。详见 [清理计划](CLEANUP_PLAN.md)。 |

## 功能评级

| 功能 | 状态 | 事实与差距 |
| --- | --- | --- |
| Windows 单场景及主持交互 | 已完成且可复用 | 彩排可使用鼠标和键盘进入、启动、停止、查看并继续。`GalaScreens` 使用帧内去重和 0.45 秒停止按钮保护。Windows 新构建未在本阶段复跑。 |
| 员工模型和 Excel 名单 | 已完成但需要修改 | `Participant.Id/Name/Department`。实际读取 `.xlsx` 首表，要求 `工号` 和 `姓名`，部门可选，读表拒绝重复工号，允许不同编号同名。正式需要求部门有效，并明确固定的 24 人门槛。 |
| 名单错误阻断 | 已完成但需要修改 | 缺失和无效 XLSX、配置无效或人数低于当前配置总名额会报错；可启用重复中奖使人数检查降为最大单轮。正式须强制配置与校验。 |
| 固定四奖及顺序 | 尚未实现 | `Config/Awards.json` 仍为幸运奖 20、三等奖 10、二等奖 5、一等奖 3、特等奖 1，首两项分批。`MoveAward` 允许切到相邻奖项。正式须锁定应开奖项和单轮配额。 |
| 随机抽样 | 已完成且可复用 | `LotteryEngine.Sample` 用系统密码学随机源、拒绝采样和部分 Fisher–Yates。检查输入不重复，按指定人数无放回采样。入口和配置未发现指定中奖、权重或强制中奖路径。 |
| 轮次、跨奖项去重及配额 | 已完成但需要修改 | `LotteryController` 用锁、轮次 ID、`wonIds`、`drawnByAward` 限制操作。当前存在可开启的 `allowRepeatWinning`，进程重启不会恢复中奖索引。正式模式须禁用开关并恢复索引。 |
| 正式运行 | 尚未实现 | `GalaScreens.Start` 只为彩排创建 `LotteryController`，正式配置可读但首页显示“正式抽奖暂未开放”。 |
| 彩排模式 | 已完成但需要修改 | `EventPaths` 隔离正式、彩排名单和日志路径，彩排现有全流程可用。两模式共用奖项配置路径，未来适配正式固定规则及结果目录。 |
| 中奖保存、导出及恢复 | 尚未实现 | `ILotteryRoundStore` 仅定义 `Commit`；生产场景唯一实现是私有 `RehearsalRounds` 的内存字典。`WinningRecord` 是结果模型；`LogService` JSONL 是诊断日志。当前没有权威文件存盘、Excel 结果导出或重启恢复。 |
| 写入失败与动画中断 | 存在缺陷 | 失败后内存中保留同一 `pendingResult`，测试替身覆盖写入不确定时的同轮重试。运行时没有持久存储；成功提交后的 `FinishReveal` 等待 UI 协程，缺少超时或取消后显示同一结果的路径。 |
| 首页、奖项界面、真实结果展示 | 已完成且可复用 | 保留宿主输入、比例适配和结果卡分页能力。中奖飞卡匹配员工编号，超过可见池的中奖人也能飞卡。正式玩法接通后须跑新配额与布局验收。 |
| 姓名球与极限蓄能 | 已完成且可复用 | PlayMode 测试覆盖蓄能、统一运动、粒子上限、揭晓及早停路径。候选抽样独立于可见卡片和帧率。 |
| 全屏姓名星海 | 尚未实现 | 未发现对应场景对象、脚本、Prefab 或人员数据绑定。`GalaAtmosphere` 的舞台装饰粒子无名单数据绑定。 |
| 右侧统计对象 | 存在引用风险，暂不可删除 | 场景对象处于非激活状态，`LotteryScreen` 及编辑器装配仍引用相关字段。当前不显示面板。 |
| 吉祥物、Blender、隔空魔法、AI 视频背景 | 已废弃 | 按文件及引用实查，当前工作区未发现专用生产源或 Main 依赖。历史提交中存在旧制作文件。保留测试录屏及核心共享能量特效。 |

## 本次实测与限制

隔离 Unity 副本以当前资源、场景、设置、程序集和追踪的彩排名单执行，正式名单不参与。Unity 2020.3.35f1c2 命令行实际启动，EditMode **39/39**、PlayMode **8/8**，两个进程均退出码 0。EditMode 覆盖 XLSX、同名不同编号、边界与配额、命令去重、同轮重试及运动连续性。PlayMode 覆盖彩排主持输入、场景、蓄能、真实飞卡、结果布局和窗口比例。现有测试使用旧五奖彩排配置，其通过不构成正式四奖、文件存盘或恢复验证。

Unity 另实际打开 `Main` 并读取 `AssetDatabase.GetDependencies`。扫描了 184 个场景对象，缺失 MonoBehaviour、可识别的失效对象引用和 `VideoPlayer` 均为 0。场景递归依赖 44 项，能量 Prefab 递归依赖 9 项，各自含根资产。右侧 `Statistics Panel` 为非激活。未执行新 Windows 构建、正式名单内容验证、现场画质及帧率或断电验证。原始 NUnit XML、日志、退出码和依赖表位于 `%TEMP%/AnnualPartyLottery-Phase10A-20261212-082727/`。

## 约束与文档对齐建议

| 文件 | 本轮发现及后续建议 |
| --- | --- |
| `AGENTS.md` | 抽奖专属约束中的离线、业务独立、提交后揭晓、JSON 权威和 Excel 可重建应保留。后三项是目标约束，代码仍待落地。后续更新验收阶段标号和正式规则入口。会话型指引中另有 TG 展厅约束，其路线、TTS、.NET 服务和触控端验证适用于展厅工程。 |
| `README.md`、`docs/PHASE-5.0.md` | README 仍将历史 Phase 5.0 路线列为当前路线。验收后将 README 当前入口改为新七份文档，历史阶段记录保留当时结论并提示其后续路线已替代。 |
| `ART_DIRECTION.md` | 当前要求保留红绸背景、姓名球、右侧留白。后续表述更新为静态高清羊年背景，区分首页与抽奖场内，保留右侧无需统计或角色、保持字号与按钮可读性。 |
| `VISUAL_QA.md` | 当前实渲染和可复核原则可继续使用。后续补星海密度、真实名单与结果一致性以及动画失败后的静态显示验证。视觉任务跟随业务通过之后实施。 |
| `ANIMATION_STANDARD.md` | 工作区无此文件，历史版本已在 Phase 5.0 清理，不恢复角色规范。球体运动与中奖揭晓沿用当前视觉质量要求。 |

本轮保留文件和引用现状。计划见 [业务架构](LOTTERY_ARCHITECTURE.md)、[开发路线](DEVELOPMENT_ROADMAP.md) 和 [验收标准](ACCEPTANCE_CRITERIA.md)。
