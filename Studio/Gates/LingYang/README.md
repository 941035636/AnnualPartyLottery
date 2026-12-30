# 五福临门 · 金羊点福

金羊与一等奖「三羊开泰」共用 `Studio/loom.py` 的 `sculpt()` 三维网格。`stride.py` 按各门落蹄位置计算腾跃轨迹。前蹄触印时先压肩，再沉胯屈膝。后腿分段蹬伸，左右蹄错开收回，颈部和短尾随重心摆动，`gold.frag` 绘制金丝和卷角。Unity 的 `FirstPrizeFilm` 播放无声的 `FiveGates.mp4`，`GalaAudio` 单独播放原有配乐。

| 图案 | 影片时间（秒） | 含题字配乐时间（秒） |
|---|---:|---:|
| 祥云 | 8.12 | 11.92 |
| 如意 | 8.83 | 12.63 |
| 寿桃 | 9.54 | 13.34 |
| 喜鹊登梅 | 10.25 | 14.05 |
| 元宝 | 10.96 | 14.76 |

## 离线制作

在 Unity 工程根目录执行。需要 Windows、OpenGL、Python（NumPy、ModernGL、opencv-python）以及带 libx264 的 FFmpeg。预留约 12 GB 临时空间，运行游戏无需这些制作工具。

```powershell
$work = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $work
Copy-Item Studio/Gates/LingYang/*.py -Destination $work
$ff = (Get-Command ffmpeg.exe).Source
python "$work/plates.py"
python "$work/compose.py" full
python "$work/finish.py" $ff
& $ff -v error -xerror -i "$work/FiveGates.mp4" -f null -
```

`plates.py` 与 `glstage.py` 绘制第 420–719 帧（60 fps）五门背景。`compose.py` 合成金羊和点福高光，`finish.py` 以 `Original/FiveGates.mp4` 为底片生成 17 秒、1,020 帧的无声影片。金羊点福段以每秒 60 帧逐帧渲染，其余段落保留原片每秒 30 帧的动作采样，五次触印与配乐时间不变。检查落蹄、门饰、入画和离场后，仅将工作目录里的 `FiveGates.mp4` 更新到 `Assets/StreamingAssets`，保留原 `.meta`。旧版卡通造型文件留作历史素材，金羊无需 Blender，也无需重混 `WuFu-JinQue.wav`。

