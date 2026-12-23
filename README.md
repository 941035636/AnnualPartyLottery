# AnnualPartyLottery · GoldenGala 2027

**当前进度**　一等奖「三羊开泰」、二等奖「五福临门」已通过视觉验收。四等奖仍为「鎏金聚福」金色能量球，三等奖仍为「星河揽福」螺旋星系。沿用 B 方案「沉浸星海」，一键自动开奖，结果保存成功后揭晓。

**[下一步 · 三等奖与四等奖开发计划、分镜、代码入口和验收基准](docs/GOLDENGALA-NEXT.md)**

## 在另一台 Windows 电脑上继续开发

1. 登录有私有仓库权限的 GitHub 账号，在新目录执行以下命令。

   ```powershell
   git clone --branch codex/goldengala-wufu --single-branch https://github.com/941035636/AnnualPartyLottery.git
   cd AnnualPartyLottery
   ```

2. 用 Unity Hub 添加刚拉取的 `AnnualPartyLottery` 根目录，使用 **Unity 2020.3.35f1c2**。首次导入等待 Packages 还原。打开 `Assets/Scenes/Main.unity`，以 1920×1080 运行。默认 50 人彩排，无需正式资料。
3. `Assets/StreamingAssets/` 已包含首页、一二等奖开场及结果循环共五段 MP4，常规开发无需重新渲染。仅重新制作影片时才需要 `Studio/` 中的 Python 脚本、NumPy、ModernGL、fontTools、mapbox-earcut、OpenGL 3.3 和 FFmpeg。
4. 要生成含外置配置的 Windows x64 彩排包，安装 Windows 构建支持，关闭该工程的编辑器后，在仓库根目录运行下列命令。先将 `UNITY_EXE` 环境变量设为本机对应版本的 Unity.exe 路径。

   ```powershell
   & $env:UNITY_EXE -batchmode -quit -projectPath "$PWD" -executeMethod AnnualPartyLottery.Editor.PhaseOne.BuildWindows -logFile "$PWD/Builds-Windows.log"
   ```

   输出在 `Builds/Phase1/`，构建方法会一并复制配置和彩排名单。请勿把正式名单、活动结果、个人存档或导出表提交到 Git。

## 早期阶段与历史记录

以下记录保留了旧版方案和当时的测试情况。当前视觉进度与后续分镜见页首链接。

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
