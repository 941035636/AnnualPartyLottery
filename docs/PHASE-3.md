# Phase 3 主持人大屏

## 实现

- `Assets/Scenes/Main.unity` 保存欢迎页、抽奖页、中奖页、退出确认和大屏画布。布局基准为 1920×1080，画布内舞台保持 16:9。
- `Assets/Scripts/UI/` 包含面板、排版、输入与切屏组件。欢迎页载入活动标题和公司信息。抽奖页读取真实的奖项进度、单轮人数和候选池统计。中奖页采用可视卡片池，同名附工号或部门，超过 10 人可翻页。
- 主持人可用按钮或快捷键操作。Space 开始或停止，Enter 继续，左右键切换奖项或名单页，F11 切换全屏，Esc 返回或确认退出。界面合并同帧输入，增加 0.45 秒启停间隔，抽奖中禁止切换奖项或退出。结果展示保留至主持人确认。
- `Assets/Scripts/Core/AppManager.cs` 提供配置与启动错误。`GalaScreens.cs` 接入已验收的抽奖控制器。彩排的整轮结果保存在当次程序进程中。正式抽奖开放依赖 Phase 5 的持久化和恢复能力。
- `Assets/Editor/PhaseThree.cs` 构建并保存场景界面。Windows 构建入口复用已有配置打包逻辑，输出到 `Builds/Phase3/`。
- 支持本机 `Resources/Background.png`、`Resources/Logo.png` 及奖项配置中的图片，素材缺失时使用内置红金背景、礼字标识和礼盒占位图。

## 素材来源

使用内置 ImageGen，两个工作区资产均无品牌和文字。

- `Assets/Artwork/GalaBackdrop.png`

  > Create a 16:9 full-bleed 1920x1080-style cinematic stage background plate for a premium Chinese corporate annual gala lottery LED wall. Art direction: rich wine-red velvet silk, restrained brushed-gold ribbons and subtle gilded dust at far edges. Broad dark burgundy plain negative space across the entire central 65% and top-center for overlaid readable text and panels. Along the bottom corners two sweeping arcs of real red fabric edged with very fine gold metallic seams, soft gold rim light, almost black cherry upper corners, deepest maroon behind center. Dramatic refined event branding, photographic fabric detail, restrained and elegant. No text, characters, logos, marks, people, props, scenic furniture, confetti clusters, visual UI elements or dominant objects. Center is dark and calm, without a spotlight disk.

- `Assets/Artwork/PrizePlaceholder.png`

  > A small generic prize placeholder image for a premium red-and-gold Chinese corporate gala lottery LED interface. Wide 3:2 straight studio product photograph, a single deep crimson rigid square gift box with a matte satin finish, tied with a restrained narrow champagne gold silk ribbon and neat bow. Center the gift box in the image, occupying 60% width and 65% height with dark wine-red seamless background (#27090f), refined warm highlights and a faint realistic contact shadow. Clear silhouette, elegant and minimal. No text, no logo, no branding, no people, no extra objects. This must read as an unspecified gift, not a specific product.

## 下一阶段

Phase 4 接入真实 3D 姓名球、滚动与减速、中奖飞出动画、粒子和音频。大屏继续使用 Phase 2 的锁定轮次和已确认结果。

## 2026-12-08 验收

| 检查 | 结果 |
| --- | --- |
| Unity EditMode | PASS，38 项通过 |
| Unity PlayMode | PASS，6 项通过，覆盖主持人指令、同帧去重、退出确认、结果保留和分页 |
| 彩排主持人流程 | PASS，5 个奖项抽出 39 个不同候选人，全部完成后禁止继续抽取 |
| 1920×1080 画面及等比布局 | PASS，人工检查 4 张 Unity 渲染截图，自动测试 16:9、4:3 和宽屏舞台适配 |
| 中奖排布和触控目标尺寸 | PASS，覆盖单人、横排、多行和 24 人翻页，操作区主要按钮基准高度至少 60 像素 |
| Windows x64 构建及独立启动 | PASS，加载 1000 名虚构人员和 5 个彩排奖项 |
| 现场 LED、物理触控、3D 动画、音频和持久化 | NOT RUN，交由现场及后续阶段验收 |

测试和启动日志位于 `Logs/Phase3-*`，1920×1080 截图位于 `Logs/Phase3-Screenshots/`。提交信息为 `feat: complete phase 3 screen UI`。
