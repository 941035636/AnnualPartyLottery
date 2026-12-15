# Phase 2 抽奖引擎与轮次状态

## 实现

| 文件 | 职责 |
| --- | --- |
| `Assets/Scripts/Lottery/LotteryEngine.cs` | 使用 Windows Unity 运行时兼容的 `RandomNumberGenerator`，通过拒绝采样消除取模偏差，再用部分 Fisher–Yates 洗牌对完整候选池做无放回抽样 |
| `Assets/Scripts/Lottery/LotteryController.cs` | 在开始时锁定奖项、实际抽取数量和候选池，以轮次 ID 约束停止、重试、揭晓完成和继续，提交确认后才更新奖项进度及已中奖集合 |
| `Assets/Scripts/Lottery/LotteryState.cs` | 状态快照、轮次与结果模型、中奖记录和提交存储约定 |
| `Assets/Tests/EditMode/LotteryTests.cs` | 随机抽样约束、业务状态、并发触发、异常提交重试和 1000 人彩排配置测试 |

默认按工号排除整场已中奖人员。允许跨轮重复中奖时，每轮仍只抽同一工号一次。奖项末轮按剩余名额抽取，候选人不足时禁止开轮。只有揭晓完成且主持人确认继续后，状态才回到可抽取、当前奖项完成或全场完成。

`ILotteryRoundStore.Commit` 接收整轮结果。存储端确认提交后，界面才能从控制器取得中奖结果。存储调用发生在锁外，同一轮次的并发操作由 `Committing` 状态拦截。提交失败时保留同一结果、记录 ID 和时间，重试由存储端按轮次 ID 幂等处理。当前阶段使用测试存储验证该约定。JSON 可靠写入、Excel 导出和重启恢复安排在 Phase 5。

Phase 3 将接入主持人按钮及键盘指令，并合并同一帧的鼠标和键盘重复指令。界面须持有触发时的轮次 ID，后续动画通过该 ID 通知揭晓完成。

## 2026-12-07 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode | PASS，38 项通过，含 14 项新增抽奖测试 |
| Unity PlayMode | PASS，2 项通过，主场景与字体回归正常 |
| 1000 人彩排配置的全流程业务测试 | PASS，5 个奖项共提交 39 条中奖记录，39 个不同工号 |
| 并发起停、延迟确认和提交重试 | PASS，只允许同时提交一次，重试沿用同轮结果 |
| Windows x64 构建及独立程序启动 | PASS，程序成功加载 1000 名虚构人员和 5 个测试奖项 |
| 主持人交互、3D 动画、真实文件持久化与恢复 | NOT RUN，安排在后续阶段 |

测试、构建及启动日志保存在 `Logs/Phase2-*`。提交信息为 `feat: complete phase 2 lottery engine`。
