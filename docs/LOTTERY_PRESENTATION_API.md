# 抽奖业务与表现层接口

## 只读数据

| 需求 | 接口 |
| --- | --- |
| 冻结后的完整人员名单 | `LotteryController.Participants` |
| 当前候选人员 | `LotteryController.CandidatesForDisplay()`，每次读取返回按工号筛选的独立快照 |
| 奖项配置 | `LotteryController.Awards`，按有效顺序排列的只读奖项 |
| 当前奖项、进度、人数、轮次、状态及错误 | `LotteryController.Status` |
| 能否开始、停止、继续，是否已全部完成 | `Status.CanStart`、`CanStop`、`CanContinue`、`IsComplete`。表现层还需考虑自身转场和输入防抖 |
| 当前已保存结果 | `LotteryController.CurrentResult`，保存成功或恢复已保存轮次后可读 |
| 历史中奖与最终 24 名获奖人 | `LotteryController.WinningHistory()`，按奖项逆序返回记录副本。总榜在 `IsComplete` 后读取 |
| 彩排及正式恢复 | `LotteryController.IsRehearsal`、`WasRecovered`。启动预检失败通过 `AppManager.StartupError` 显示 |

## 命令及状态边界

主持人确认正式入口后，表现层可以调用 `Start()`。本次 `Status.Round.Id` 仅用于当前轮次的 `Stop(id)`、`Retry(id)`、`FinishReveal(id)` 和 `Continue(id)`。自动演绎的计时只决定何时发出 `Stop`。只有在 `Stop` 或 `Retry` 成功后才播放揭晓并读取本轮名单。恢复到 `ShowingResult` 时直接展示其已保存结果。

名单、卡片空间坐标、星海动效、球体旋转及音效均不能给业务提交中奖名单。结果页确认通过 `Continue` 保存进度，成功后才显示下一场候选人。故障时只可保留当前轮次重试。恢复进入保护态时，主持流程不得初始化或清除会话。

## 后续页面

- 首页和预检页负责明确正式或彩排状态，使用既有启动错误提示，不展示名单导入或存储操作。
- 星海、奖项说明和仪式共同使用当前候选快照。奖项专属演绎应替换现有演绎策略，复用命令调用顺序和失败处理。
- 中奖单页只读本轮已存结果。总榜从历史结果构建，检查长中文姓名、同名区分和 24 人展示。
- 页面验收覆盖切屏、重复按键、提前关闭、已保存但未完成演绎，以及纯静态结果降级。正式放行前，在现场屏幕复查文字尺寸、光效和性能。
