# 五福临门 · 金羊点福

金羊与一等奖「三羊开泰」共用 `Studio/loom.py` 的 `sculpt()` 三维网格。`stride.py` 根据五个门心位置和蹄尖坐标计算腾跃轨迹，`gold.frag` 绘制金丝和卷角。Unity 的 `FirstPrizeFilm` 播放无声的 `FiveGates.mp4`，`GalaAudio` 单独播放原有配乐。

| 图案 | 影片时间（秒） | 含题字配乐时间（秒） |
|---|---:|---:|
| 祥云 | 8.12 | 11.92 |
| 如意 | 8.83 | 12.63 |
| 寿桃 | 9.54 | 13.34 |
| 喜鹊登梅 | 10.25 | 14.05 |
| 元宝 | 10.96 | 14.76 |

## 离线制作

在 Unity 工程根目录执行。需要 Windows、OpenGL、Python（NumPy、ModernGL、opencv-python）以及带 libx264 的 FFmpeg。预留约 6 GB 临时空间，运行游戏无需这些制作工具。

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

`plates.py` 与 `glstage.py` 绘制第 210–359 帧五门背景。`compose.py` 合成金羊和点福高光，`finish.py` 以 `Original/FiveGates.mp4` 为底片生成 17 秒、510 帧的无声影片。检查落蹄、门饰、入画和离场后，仅将工作目录里的 `FiveGates.mp4` 更新到 `Assets/StreamingAssets`，保留原 `.meta`。旧版卡通造型文件留作历史素材，金羊无需 Blender，也无需重混 `WuFu-JinQue.wav`。

