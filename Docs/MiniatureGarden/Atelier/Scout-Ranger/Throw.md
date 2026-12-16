# 米洛的战斗站姿和投掷

## 当前版本（2026-12-15）

[待机](Stance/Idle/Milo.blend)、[右投](Stance/Throw/Milo.blend)、[左投及双向跨步](Stance/Turns/Milo.blend)各目录保留同名透明 MOV 和 track.json。双向待机各 24 帧，12 fps 循环。脚底固定，屈膝分重，投出时后脚绕前掌抬跟。投掷按战斗攻速播放，第 14 帧离手。ScoutPushTrack 记录右投两脚接触位置和承重，ScoutTurnTrack 记录另外三个动作。Unity 使用完整角色图集。

在仓库根目录依次执行，使用现有 Blender 和 Library/WatchEncoder 中的 imagequant。三套动作必须一起打包。

~~~powershell
$blender='E:/software/Blender/blender.exe'
foreach ($take in 'throw','turns','idle') {
    & $blender -b --factory-startup --disable-autoexec Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend -t 6 --python-exit-code 1 -P Tools/atelier_throw.py -- $take
    if ($LASTEXITCODE) { throw $take }
}
python Tools/milo_field_pack.py
~~~

在隔离手测档村庄首页运行 Tools/MiniGarden/Record stance。开头留空 2.5 秒，按左、右、左放入单个目标，然后恢复刷怪。运行时索敌和投掷照常。等 D:/GardenStride-DOUYIN/Stance/checks.txt 出现 Done，再执行 python Tools/milo_stance_video.py。 [全景](../../Milo-Stance.mp4)和[近景](../../Milo-Stance-Close.mp4)使用同一条 Unity 录像。[检查记录](../../Milo-Stance-checks.txt)。

## 历史版本（以下旧打包命令已停用）

角色沿用 [Scout.blend](Scout.blend)。用户要求从原三维模型程序化绑骨、动画、渲染后接入。禁止再把战斗立绘切成衣袖、前臂等图层去旋转。旧 PathCast 只用于小虫。首章为村庄道路，其他章节保留各自场景。武器试用与旧回放有独立路径。

## 制作和接入

- [三维动作母版](Scout-Throw.blend) 带骨架、动画曲线、腿部形态键和手指张开形态键。动作长度半秒，母版 60 fps。第 1 帧准备、第 8 帧蓄力、第 14 帧松手、第 18 帧随挥、第 27 帧重新取果，帧号按 Blender 时间线。
- [透明视频](Scout-Throw.mov) 为 768×768 无损 RGBA，共 30 帧。[投影数据](Scout-Throw.json) 记录橡果、两只鞋、地面锚点。Unity 用视频完整帧组成的 ScoutThrow.png，6 列 5 行，单帧 320×320。播放进度按攻击时间计算，支持暂停和攻速变化。左右使用独立三维动作，换向时播放对应过渡。飞行中使用独立橡果图标，根据索敌结果改变路径。
- [BloomArt.cs](../../../../Assets/Scripts/DefensePrototype.BloomArt.cs) 绘制技能、冷却、选卡与角色，使用 ScoutThrowTrack.bytes 的 9 个 float。出手在本次攻击周期的 42%，对应零基帧 13，橡果的初始坐标由模型投影得出。[GardenSkills.cs](../../../../Assets/Scripts/DefensePrototype.GardenSkills.cs) 管理普通投掷与五种技能的伤害、时间和升级。露珠与荆棘同时持有时会触发第二排花刺。
- 原投掷、投影、技能图案与七段音效约 1.74 MB。转身与左投的 Unity 源素材另增约 2.97 MB。透明母片和 .blend 均留在 Docs。还需在抖音实测纹理内存与压缩后包体。

## 从项目根目录复现

~~~powershell
$blender = 'E:/software/Blender/blender.exe'
& $blender -b --factory-startup --disable-autoexec Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend -t 6 --python-exit-code 1 -P Tools/atelier_throw.py -- render
python Tools/atelier_throw_pack.py
python Tools/garden_bloom.py
~~~

[动画脚本](../../../../Tools/atelier_throw.py) 共用巡逻脚本的绑定坐标与布光，依赖原始模型对象顺序。将 render 换为 proof 可快速抽查六个姿势。打包脚本用 FFmpeg 先编码 MOV，再解码核对原始像素，写出 Unity 完整帧图集和出手数据。修改图集时保留 .meta。

## 编辑器复测

使用已有 Unity 的手动测试档和村庄首页，菜单 Tools/MiniGarden/Record blooms。录像使用进度副本，在第一波定时安排选卡、自动选择第一项，并在敌人清空后缩短等待，便于集中查看技能。实际战斗走游戏的索敌、投掷和技能代码。它不能验证正常抽卡节奏、手动操作、通关率或真机帧率。检查 Library/GardenBlooms/checks.txt，结束行应为 Done。再运行 `python Tools/garden_bloom_video.py`，验证游戏混音中的音效并生成[竖屏实录](../../Garden-Blooms.mp4)和[慢放近景](../../Garden-Throw.mp4)。


2026-12-14 在既有编辑器完成实录。600 帧、1080×2340、30 fps，五次选择、五种技能均出现，露珠与荆棘组合开启。48 kHz 混音与七段音效逐个互相关检查通过，末尾补齐 512 个采样。最终 Unity Console 错误查询为 0，编辑器日志仍有 WebSocket TLS 握手失败。录后回到原手测档首页。另有[离线动画四分之一速预览](Scout-Throw-Detail.mp4)，只展示角色动作，不含 Unity 接管的飞行段。


## 双向转身与向左投掷（2026-12-14）

[三维母版](Scout-Turns.blend)与[透明母片](Scout-Turns.mov)前 30 帧为向左投，随后各 15 帧为右转左和左转右。两边均用角色原来的投掷手。头、胸、骨盆依次转，双脚交替承重，围巾滞后。ScoutLeft 与 ScoutTurn 为整帧图集，ScoutTurnTrack.bytes 对应投影。每次攻击起始锁定朝向，中心线两侧 0.18 单位内保留原朝向，转身和蓄力同时进行。不要镜像 UV。

~~~powershell
& $blender -b --factory-startup --disable-autoexec Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend -t 6 --python-exit-code 1 -P Tools/atelier_throw.py -- turns
python Tools/atelier_turn_pack.py
~~~

在已有编辑器手测档的村庄首页运行 Tools/MiniGarden/Record turns。等 Library/GardenTurns/checks.txt 出现 Done，再运行 python Tools/garden_turn_video.py。[竖屏实战](../../Garden-Turns.mp4)和[无声半速近景](../../Garden-Turns-Close.mp4)来自同一段第一波录像，延后选卡，索敌正常运行。固定采集 60 fps 不能代表真机性能。[记录](../../Garden-Turns-checks.txt)共 8 次换向、16 次投出。第 680 帧最后一次向右转时目标清空，做完随挥但没有生成橡果。Unity 混音文件为空，全景仅按 Release 事件补入游戏内 BloomCast 音效，不能据此判断运行时音画同步。编辑器 Console 查到 0 条错误，Editor.log 仍有 WebSocket TLS 握手失败。
