# 废弃资源清理计划

本阶段只读审查。扫描运行目录与配置，核对 `.meta`、Unity 实际递归依赖、动态装载路径、现有测试和 Git 历史。当前没有确认可安全删除的吉祥物、Blender 或 AI 视频背景源文件。

## 已废弃资源清单

| 类型或路径 | 当前状态 | 后续处理 |
| --- | --- | --- |
| `MascotProduction/LazySheep/` 下源模型、`Exports/`、`Reference/`、`Renders/`、`QA/`、`Scripts/`、`Textures/`、`V2/`、`V3/`、`V4/`、`Rig/`、`RigC5/`、`RigC6/` | 当前目录不存在。历史标签或前序提交含 BLEND、FBX、GLB、材质、渲染与绑骨相关文件。 | 已清理，无当前待删除文件。 |
| 羊墩墩、懒羊羊、原创小羊、吉祥物 Animator、Prefab、专用灯光与测试工程 | `Assets`、配置及制作输入目录扫描未发现专用文件。`Main` 递归依赖及场景未见角色入口。 | 已废弃。从历史发行物重新引入素材前须复查。 |
| `MascotStageBridge`、`PhaseFiveMascotPrep`、舞台定位、隔空魔法和手掌挂点 | 旧阶段记录记载已移除。当前脚本及场景无该入口。 | 已清理，保留姓名球现用运动及脉冲事件。 |
| `Backup/` 内吉祥物 ZIP、专项日志及 `ANIMATION_STANDARD.md` | 当前 `Backup/` 未枚举到文件。专项文档当前不存在。`docs/PHASE-5.0.md` 为历史验收说明。 | 无待删除文件。历史文档继续留作工程记录。 |
| `AIAnimation` 及 AI 视频背景资源 | 当前输入、资源、配置及运行脚本未找到相关文件或运行时加载路径，`Main` 的 `VideoPlayer` 数为 0。 | 取消该开发方向。Unity 内置 `com.unity.modules.video` 保持现状，无需为取消功能主动移除内置模块。 |

## 引用风险及保留项

| 文件或对象 | 证据 | 判定 |
| --- | --- | --- |
| `Assets/Artwork/WelcomeBackdrop.png`、`GalaBackdrop.png`、`PrizePlaceholder.png` 与对应 `.meta` | `Main` 有实测递归依赖，`GalaScreens` 选择首页图片和场内背景。 | 需保留。静态羊年图是首页背景素材。 |
| `LotteryEnergy.prefab`、`Assets/Artwork/Energy/`、`Assets/Scripts/Animation/` | 场景、材质与 Shader 的运行依赖，C# 代码也相互调用，当前 PlayMode 有球体和揭晓覆盖。 | 需保留。 |
| `Assets/Tests/PlayMode/OrbVideoCapture.cs`、`OrbFrameProbe.cs`、`Logs/Phase4.4-Orb-Charge.mp4`、`Logs/Phase4.5-Orb-Storm.mp4` | 现有 PlayMode 测试工具及实际录屏，录制通过测试参数触发。两个 MP4 位于 `Logs`，未进入 `Main` 依赖。 | 需保留，以便回归与视觉复核。 |
| `Assets/Scenes/SampleScene.unity` 与 `.meta` | 模板场景，未进构建设置和 `Main` 递归依赖。README 有文档引用。 | 后续可审议的低风险模板，超出本轮废弃项范围。 |
| `Main` 的 `Statistics Panel`、`LotteryScreen` 的统计字段及 `PhaseThree` 装配 | 面板当前禁用，场景对象及代码装配引用仍存在。 | 如将来清理，先解除脚本、编辑器装配及 `.unity` 序列化引用，再跑 UI 测试。 |
| `Config/`、外部 `Resources/`、音频、字体、UI 与 `Builds/` | 名单、音频、奖品图存在动态路径，部分不出现在 GUID 依赖中；`Builds/` 是旧发行物。 | 保留业务资源和现场资产。清点旧发行物不属于本次清理。 |

后续发现实际残留时，先定位文件和元数据、核对已启用场景与所有 Prefab、Editor 装配、测试、外部动态路径及构建依赖。专属且无引用的文件才列为可删。混合用途先解除废弃引用，再验证构建、圆球与四奖彩排。这份清单不授权删除文件或重写 Git 历史。
