# 五福临门 · 灵羊点福

Unity 仍由 FirstPrizeFilm 播放无声的 FiveGates.mp4，由 GalaAudio 加载 WuFu-JinQue.wav。羊的三维动作已合成到影片里，播放时无需 Blender 或额外插件。Original 目录保存此次调整前的两份资源。还原时将原件分别复制到 Assets/StreamingAssets 和 Assets/Resources，保留原 .meta 文件。

| 图案 | 影片时间（秒） | 含题字配乐时间（秒） |
|---|---:|---:|
| 祥云 | 8.12 | 11.92 |
| 如意 | 8.83 | 12.63 |
| 寿桃 | 9.54 | 13.34 |
| 喜鹊登梅 | 10.25 | 14.05 |
| 元宝 | 10.96 | 14.76 |

## 离线制作

在 Unity 工程根目录下执行，使用 Windows、OpenGL 4.6、Blender 5.2、带 NumPy 的 Python 和支持 h264_mf 的 FFmpeg。以下 PowerShell 示例使用临时目录，以免覆盖源文件。需要约 4 GB 临时磁盘空间。

```powershell
$work = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $work
Copy-Item Studio/Gates/LingYang/*.py,Studio/Gates/LingYang/Jade.wav,Studio/Gates/LingYang/lamb.npz -Destination $work
$ff = (Get-Command ffmpeg.exe).Source
# 如果修改了模型或需要更新 Blender 工程，先运行下一行
blender --background --factory-startup --python-exit-code 1 --python "$work/lamb.py"
python "$work/plates.py"
python "$work/compose.py" $ff full
python "$work/finish.py" $ff
python "$work/mix.py"
```

pose.py 设定骨骼动作与落点。lamb.py 生成 LingYang.blend 和供离线渲染的 lamb.npz。glstage.py 使用上级目录中的原始五门着色器，去掉穿门光束并将点亮方向改为从蹄下向下展开。compose.py 处理接触高光、阴影和离场金粉。finish.py 替换影片中段的局部画面并重新编码整条 17 秒影片。mix.py 使用 AI 生成的单次玉磬音效 Jade.wav，在 11.755 至 15.58 秒之间保留原配乐低频，替换高频敲击。预览将配乐跳过 3.8 秒后与影片对齐，未包含 Unity 的姓名星海、题字和结果叠层。

