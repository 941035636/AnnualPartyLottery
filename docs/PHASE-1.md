# Phase 1 配置与数据层

## 实现

- `Assets/Scripts/Models/Configuration.cs` 提供人员、奖项、设置和中奖记录模型。
- `Assets/Scripts/Services/` 提供 XLSX 读取、JSON 配置校验、资源路径和 JSONL 日志。XLSX 使用 .NET ZIP/XML，运行时无 Office 或第三方 Excel 插件依赖。
- `Main.unity` 的 `AppManager` 在启动时从程序目录读取配置，校验后加载标题、模式和分辨率。配置错误以可理解的文字显示，日志只记录结果和故障原因。
- `Config/Settings.json` 默认彩排且禁止跨轮重复中奖。`Config/Awards.json` 为开发测试奖项。
- `Config/Rehearsal/Participants.xlsx` 含 1000 名虚构人员。显式启用 `production` 后读取本机 `Config/Participants.xlsx`。两个模式分别读取对应名单，彩排日志位于 `Logs/Rehearsal/`。
- XLSX 读取第一个工作表。第一行要求有“工号”“姓名”。部门列可缺省，数据可留空。文本工号保留前导零，数字工号支持 Excel 的纯零填充格式。公式、错误单元格、缺少必填值或重复工号会报告行号。

## 真实名单转换

老式 XLS 源文件包含 42 条单列姓名，无表头和工号。经用户确认，按源行顺序一次性分配 `001` 至 `042`，用文本保存。姓名逐条保留原值，部门留空。编号随人员保留，后续调整行序无需重新编号。转换的真实名单由 Git 忽略，Windows 彩排构建只复制虚构名单。源 XLS 仅作本机一次性读取。

## 验收入口

在对应 Unity 版本中运行：

```text
Unity.exe -batchmode -nographics -projectPath "<project>" -runTests -testPlatform EditMode -testResults "<project>/Logs/Phase1-edit.xml" -logFile "<project>/Logs/Phase1-edit.log"
Unity.exe -batchmode -projectPath "<project>" -runTests -testPlatform PlayMode -testResults "<project>/Logs/Phase1-play.xml" -logFile "<project>/Logs/Phase1-play.log"
Unity.exe -batchmode -nographics -quit -projectPath "<project>" -executeMethod AnnualPartyLottery.Editor.PhaseOne.BuildWindows -logFile "<project>/Logs/Phase1-build.log"
```

使用 `AnnualPartyLottery.Editor.PhaseOne.VerifyRoster` 和本机环境变量 `ANNUAL_PARTY_ROSTER` 验证任意名单，日志结果仅含人数。

## 2026-12-07 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode 配置和数据测试 | PASS，24 通过、0 失败、0 跳过 |
| Unity PlayMode 主场景及中文字体 | PASS，2 通过、0 失败、0 跳过 |
| 本机真实名单 XLSX | PASS，42 个编号与源行顺序一一对应，Unity 读取 42 条 |
| Windows x64 彩排构建和独立启动 | PASS，程序日志记录成功加载 1000 名虚构人员及 5 个测试奖项 |
| 抽奖、现场屏幕、触控和长时间运行 | NOT RUN，列入后续阶段 |

日志位于 `Logs/Phase1-*`，构建位于 `Builds/Phase1/`。彩排包内的奖项为示例，正式奖项尚未确定。提交信息为 `feat: complete phase 1 configuration and data models`。

本阶段结束后，Phase 2 实现加密随机抽样、候选池、奖项名额、锁定轮次和抽奖状态机。
