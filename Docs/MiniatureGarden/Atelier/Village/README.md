# 村庄大厅、训练场、瞭望塔与邮局

2026-12-14，悉尼。使用同一个 Unity 2022.3.62f3c1 编辑器，WebGL 目标。回放见[角色近景](Village-Cast-Close.mp4)、[竖屏操作](Village-Cast.mp4)和[实测记录](Village-Cast-checks.txt)。两个版本都是同一段 22.5 秒的 Unity Game 视图和 Unity 立体声混音，近景只裁取画面。图集只在首次画到角色时加载。村庄和室内共享同一套素材，室内动作配有声音。

| 进入时间 | 角色与可编辑母版 | 动作与触发条件 | 运行时帧号，从 0 开始 |
| --- | --- | --- | --- |
| 2.0 秒 | [大厅管事 Hazel](Hazel/Hazel.blend) | 进门招手一次，随后看地图。一级站门口，二三级站阳台。 | 读图 0–59，欢迎 60–95 |
| 5.1 秒 | [训练员 Pip](Pip/Pip.blend) | 正常生产打三拳，满仓或停产放下手套，恢复时反向抬手。 | 训练 0–83，接触 17、32、58，休息 84–107，收拳 108–119 |
| 9.4 秒 | [瞭望员 Fern](Fern/Fern.blend) | 当前任务或每日任务可领奖时先招手，然后抬镜、巡视和收镜。 | 巡视 0–89，示意 90–119 |
| 13.5 秒 | [邮差 Kit](Kit/Kit.blend) | 翻信，派遣成功后盖章，委托完成时提示，领取后递信。普通与搬运队委托都能触发提示。 | 整理 0–59，盖章 60–95，第 75 帧压印，递信 96–119 |

## 复测

1. 在现有编辑器的手动测试档村庄首页运行 `Tools/MiniGarden/Record village cast`。测试档的启动步骤见[总交接](../../../../HANDOFF.md)。录制入口只接受手动档，复制进度，结束时恢复原引用。生成的 JPG 与混音在 `Library/VillageCast`。检查空地和三个等级的截图 `tier0.jpg` 至 `tier3.jpg`。
2. 测试副本为录像设置可领奖任务、满仓并将普通委托的返回时间提前。派遣与领取通过实际 RoomButton 回调，重放过期回调验证不重复扣精力、不重复盖章和领奖。训练场在 7.9 秒变为满仓，邮局在 15.5 秒派遣、17.5 秒返回、19.9 秒领取。方糖 38 → 46，未写入玩家进度。实际普通委托时长保持 35 秒。
3. 项目根目录运行 `python Tools/garden_studio/video.py`。需要 NumPy、SciPy、FFmpeg 与 ffprobe。验证 675 帧、30 fps、1080×2340、48 kHz 双声道和七次声音的相关峰。最后一个 DSP 块少 704 个采样，片尾补约 14.7 毫秒静音。此次原混音里声音与触发点偏差均在 15 毫秒以内。
4. 首次切换 Play 时 Unity 原生日志曾报上一脚本域的 UploadHandler 释放错误，最终一轮 Console 错误查询为 0。Editor.log 另有 WebSocket TLS 握手失败。未在手机或抖音开发者工具复测，未测后台恢复、连续派两单、低帧率和真实跨日存档。

## 再制作

从项目根目录调用 Blender 5.1.2。每个角色有独立建模和动画脚本，动作绑定在骨架上。场景布光由 `Tools/atelier_villagers.py` 提供。母版含时间线和脚本。各目录的 RGBA.zip 存放 1024×1024 原始透明帧和 track.json。若直接从归档重打图集，解压至 `Library/VillageStudio`，保留角色子目录。默认在工作区内生成，设置环境变量 `GARDEN_STUDIO_CACHE` 可更换缓存位置。

~~~powershell
$blender = 'E:/software/Blender/blender.exe'
& $blender -b --factory-startup -t 8 --python-exit-code 1 -P Tools/garden_studio/render.py -- Pip proof 17 32 58 114
& $blender -b --factory-startup -t 8 --python-exit-code 1 -P Tools/garden_studio/render.py -- Pip render
python Tools/garden_studio/sheets.py --publish Pip
python Tools/garden_studio/audio.py --publish
~~~

将 Pip 换成 Fern、Kit 或 Hazel 即可单独重做。打包脚本解码检查每一帧的像素和裁剪偏移。必须同步更新 PNG、Layout.bytes、角色的帧段和接触时刻。原始图集及音效源文件合计约 29.07 MB，已移出 Resources 的旧图约 4.80 MB，保留在 PreviousSprites 及同名 .meta 中。编辑器 DXT5 格式下 12 张图集的像素数据约 25.74 MB，实际手机包体、驻留内存和首屏加载需在对应平台实测。母版、原帧和视频均在 Assets 之外。

运行时入口见 [GardenCast.cs](../../../../Assets/Scripts/DefensePrototype.GardenCast.cs)、[GardenMotion.cs](../../../../Assets/Scripts/DefensePrototype.GardenMotion.cs) 和 [GardenRoomMotion.cs](../../../../Assets/Scripts/DefensePrototype.GardenRoomMotion.cs)。派遣与领取事件写在 [BaseOperations.cs](../../../../Assets/Scripts/DefensePrototype.BaseOperations.cs)。录制检查见 [GardenCastPreview.cs](../../../../Assets/Scripts/DefensePrototype.GardenCastPreview.cs)。
