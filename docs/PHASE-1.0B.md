# Phase 1.0B 正式抽奖与数据安全交付报告

2026-12-12。Phase 1.0A 的提交基线标记为 `annual-party-phase-1.0A-base`。含未提交规划文档、关键源码及用户素材的本地恢复副本位于 `Backup/Phase10A-20261212-092700/`。本阶段成果留在工作区供人工验收。

## 交付与架构

- 正式按四等奖、三等奖、二等奖、一等奖依次各开奖一轮，人数为 10、8、5、1。模式由客户端外部配置决定。新会话使用本地 XLSX，核验 24 人门槛、唯一工号与必填姓名；部门可选。主持人确认后冻结名单、源文件摘要和奖项。彩排使用独立名单、配置、目录及会话。
- 保留 `LotteryEngine` 的密码学随机源、拒绝采样及部分 Fisher–Yates。状态机锁定本轮及命令，保存成功后才排除已中奖工号并揭晓。姓名球在进入下一轮舞台时从同一候选源刷新，可见部分不影响抽样。结果过渡超时会直接尝试展示已保存结果。
- `ProductionSession` 独占会话文件，在本地同卷写入、冲刷、原子发布待提交记录和权威快照。记录包含会话版本、活动标识、进度、获奖名单与摘要。恢复允许重放完整待提交记录，并按照确认进度重新展示结果或进入下一轮。无法确认权威记录时阻断；上一代备份供人工核对。
- 全部奖项完成后自动生成 `中奖汇总.xlsx`，F8 可重新导出。内部查询和导出从已提交记录读取。导出失败时可重试，中奖 JSON 保持有效。

| 成品 | 文件 |
| --- | --- |
| 空白名单模板 | [Participants.Template.xlsx](../Config/Templates/Participants.Template.xlsx) |
| 独立测试名单 | [Participants.Test.xlsx](../Config/Testing/Participants.Test.xlsx)，100 名合成测试员工，含同名、前导零、长中文姓名及空部门。 |
| 正式四奖配置 | [Awards.Production.json](../Config/Awards.Production.json)，`prize` 暂为“待配置”，`image` 留空。 |
| 实际测试会话数据 | [Example.Session.json](../Logs/Phase10B/Example.Session.json) 和 [Example.Winners.xlsx](../Logs/Phase10B/Example.Winners.xlsx)，均由隔离 Windows 客户端生成。 |
| Windows 独立测试版 | [年会抽奖.exe](../Builds/Phase10B-Windows/年会抽奖.exe)，同目录保留运行依赖，当前配置为合成测试会话。 |

## 完整抽奖与 Unity 回归

| 检查 | 实际结果 |
| --- | --- |
| EditMode | **56/56 通过**。含原有覆盖和正式专项。缺文件、23 人、重复工号、空工号、空姓名、错序或批次错误会阻断。24、25、100、1,000 人各实跑四奖，均为 24 个唯一工号。还覆盖防双击、旧命令、已完成保护、同轮幂等、候选池一致性、名单冻结、损坏阻断、无法写入和导出。 |
| PlayMode | **8/8 通过**。覆盖原彩排流程、场景装配、主持人输入、球体蓄能与飞卡、结果显示及比例适配。 |
| 电子表单 | 实际渲染检查了模板、测试名单。用 Unity 读回导出，再用独立 XLSX 读取器核验三份表。结果表包含 24 个不同的字符串工号，顺序为一等奖至四等奖。 |

原始结果 [EditMode](../Logs/Phase10B/EditFinal.xml) · [PlayMode](../Logs/Phase10B/PlayRelease.xml)。

## 10,000 次抽奖模拟

使用 100 人合成名单，通过正式控制器和实际密码学随机引擎跑完 10,000 场、40,000 轮。模拟存储使用内存替身，文件事务另行实测。共 240,000 条中奖记录，每场均验证四轮顺序、名额、唯一工号和结束保护。重复、超额及遗漏均为 0。

| 奖项 | 每名员工预期次数 | 观测最少至最多 | 无放回修正 χ² | 自由度 |
| --- | ---: | ---: | ---: | ---: |
| 四等奖 | 1,000 | 907–1,081 | 129.186 | 99 |
| 三等奖 | 800 | 727–868 | 103.078 | 99 |
| 二等奖 | 500 | 453–558 | 91.634 | 99 |
| 一等奖 | 100 | 75–127 | 104.520 | 99 |

每个奖项按员工比较曝光频数，并按每轮固定名额作有限总体修正。四个统计量均低于测试中预设的明显偏差筛查线 170。该抽样筛查未发现明显偏差，公平性还依赖对抽样代码、完整候选集和正式禁止干预路径的审查。逐工号频数保存在 [EditMode XML](../Logs/Phase10B/EditFinal.xml)。

## 异常恢复与 Windows 验证

Unity 2020.3.35f1c2 成功构建 Windows x64 测试版。实际启动独立客户端，使用 100 人合成名单和独立活动标识，通过测试驱动调用现有主持键处理入口。驱动仅注入隔离测试构建，以环境变量启用，未加入运行源码。Windows 实跑在本机 D3D11 环境完成，未用正式员工或正式会话。

| 实测故障或步骤 | 结果 |
| --- | --- |
| 正在摇奖时终止 Windows 客户端 | 重启进入待开奖，中奖记录为 0。 |
| 待提交文件已落盘，主记录写入受阻时终止 | 未显示中奖结果；重启重放原轮次，逐字段比对四等奖原准备记录与已提交记录一致。 |
| 开奖结果已保存、结果页尚未展示时终止 | 重启直接展示同一三等奖结果。EditMode 另验证提交后尚未调用揭晓即重建会话。 |
| 当前奖项确认、完成后重启 | EditMode 恢复到下一奖项。Windows 客户端完成四轮、正常退出，再启动保持全完成并阻挡重抽。 |
| Windows 写入权限拒绝 | 对独立测试目录注入实际 Windows ACL 写入拒绝。启动显示存储错误并阻断正式确认，结束后撤销测试 ACL。 |
| 主记录损坏或缺失、双实例、待提交及确认写入失败 | EditMode 分别验证安全阻断、独占门禁、同轮重试和确认重试。 |
| 导出写失败 | EditMode 注入临时写入路径故障，24 条已存记录仍可查询。Windows 最终自动导出并可按 F8 重建。 |

详细证据 [Windows 构建日志](../Logs/Phase10B/WindowsReleaseBuild.log) · [窗口进程结果](../Logs/Phase10B/PlayerResults.txt) · [权限测试](../Logs/Phase10B/ACL.log)。

## 实际修改文件

| 范围 | 文件 |
| --- | --- |
| 启动及构建 | `Assets/Scripts/Core/AppManager.cs`、`Assets/Editor/PhaseOne.cs` |
| 正式规则、状态及配置模型 | `Assets/Scripts/Lottery/ProductionRules.cs`、`LotteryController.cs`、`LotteryState.cs`、`Assets/Scripts/Models/Configuration.cs` |
| 读取及持久化 | `Assets/Scripts/Services/ConfigService.cs`、`EventPaths.cs`、`ExcelService.cs`、`ProductionSession.cs`、`ResultWorkbook.cs` |
| 主持操作和业务联动 | `Assets/Scripts/UI/GalaScreens.cs`、`LotteryScreen.cs`、`WelcomeScreen.cs`、`WinnerScreen.cs` |
| 专项测试 | `Assets/Tests/EditMode/ConfigurationTests.cs`、`ProductionLotteryTests.cs` |
| 配置与名单 | `Config/Awards.Production.json`、`Config/Templates/Participants.Template.xlsx`、`Config/Testing/Participants.Test.xlsx` |
| 规范与验收 | `README.md`、`PRODUCT_REQUIREMENTS.md`、`LOTTERY_ARCHITECTURE.md`、`DATA_SPECIFICATION.md`、`DEVELOPMENT_ROADMAP.md`、`ACCEPTANCE_CRITERIA.md`、本报告 |

新 Unity 源码随对应 `.meta`。主场景、球体表现、首页美术资产和字体沿用已有工作区版本。

## 未验证事项与 Phase 1.0C 建议

- 本轮验证的是进程中断、真实写权限拒绝及文件路径写入故障。真实断电、目标主机的实际磁盘写满与写缓存耐久性尚未验证。
- 主记录与待提交信息无法建立可信关系时，需要保留现场文件并人工核对。部署前应演练该流程。初始化标记已写但首次主文件尚未成功写入时，也会安全阻断。
- 正式名单、正式奖品和目标 Windows 账户目录未作现场验收。Phase 1.0C 建议优先在目标主机复验这些输入及存储路径，并演练实物断电、空间耗尽和异常后的主持恢复流程。

本阶段等待人工验收。
