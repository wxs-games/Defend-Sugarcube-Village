# 守村伙伴的进攻与支援

[第 15 关原声实录](CrewMotion.mp4) · [人物动作近景](CrewMotionClose.mp4) · [出手与声音检查](MotionChecks.txt) · [数值报告](Campaign.md)

## 看录像

从现有 Unity 编辑器的隔离档录制。两队各展示 2 秒阵容与 18 秒第一波战斗，米洛 8 级，装备 +1。默认出怪、技能时钟与伤害结算。选卡由编辑器在选择界面出现后按本波优选操作。录像没有人为加怪、强制技能、扣血或提前召唤首领。近景与竖版共用同一次 Unity 混音，近景裁切会看不到顶部敌人。

|角色|普通攻击|专属技能与作用|冷却|片中首次技能结算|
|---|---|---|---:|---:|
|布朗|方糖抛物线落地，击中小范围|方糖壁垒最多吸收 9 点伤害，持续 5.5 秒|11 秒|00:08|
|莉芙|花种优先瞄准快速虫群|藤蔓修补拦住附近小虫并修补 3 点耐久|8 秒|00:11|
|皮普|左右拳风相隔 0.14 秒|重拳击退近敌及附近小虫，首领免疫位移|6 秒|00:28|
|杜克|挥锤打出短爆震|火花连锁最多再跳 3 次，每跳搜寻附近目标|8 秒|00:15|
|菲恩|尖叶优先攻击大型目标|尖叶穿透沿线敌人，标记目标 3.2 秒，受到的伤害提高 18%|9 秒|00:26|
|榛婆婆|萤火虫沿曲线追击残血小虫|萤火集结持续 3.5 秒，全队伤害加成由 8% 提到 21%|12 秒|00:28|
|奇奇|纸飞机向前排滑翔|纸翼回旋分三路出发，折返时再次命中|9.5 秒|00:30|

时间取自两队技能首次结算的帧号，四舍五入至秒。战斗起手时间与循环冷却分开。普攻和专属动作在 Blender 中分别烘焙，Unity 按出手帧驱动飞行轨迹。额外技能伤害与被动加成分别结算。防线满血时不会超额治疗。录像只覆盖第一波，无法据此判断面对首领和防线被攻破时的全部表现。

## 骨骼与动画

[七组慢放对照，静音](Duet.mp4) · [可编辑母版](Rigs/)

每个文件在动作编辑器中分别选角色名加 .Basic 或 .Special。杜克和莉芙的新增骨架控制脊柱、颈部、双肩、双肘和双腕，脚保持落地。其余角色用各自原有骨架。菲恩专属动作沿用双手持镜的骨骼逻辑，重新安排举镜、跟踪和放下的时间。游戏加载双视角预渲染图集，母版在 Assets 之外。

每视角共 65 帧。第 0–7 帧待机，8–20 警戒，21–38 普攻，39–64 专属。两段动作从零计数的第 8 和 12 帧出手。皮普第二拳延迟 0.14 秒，奇奇第二、三次出手延迟 0.13 和 0.26 秒。技能采样率 30，皮普 39，发力时刻沿用原战斗设置。动作慢放使用原始渲染帧每秒 15 张，两个视角连续播放，和游戏变速播放有区别。

在项目根目录执行以下命令。首次在空 Library 中重建需先用 garden_watch.py 生成待机和警戒原帧。Python 的图集打包依赖 Pillow 与 imagequant。默认生成七人，在双横线后附角色英文名可单独渲染。

```powershell
$blender = 'E:/software/Blender/blender.exe'
& $blender -b --python-exit-code 1 -P Tools/garden_duet.py --
python Tools/garden_duet_pack.py
& $blender -b --python-exit-code 1 -P Tools/garden_duet_validate.py
python Tools/garden_duet_review.py
```

## 复现

在隔离手测档的村庄首页，使用 1080 × 2340 Game 视图及立体声 48 kHz。执行 Tools/MiniGarden/Record watch。等待 Library/CrewMotion/checks.txt 最后一行出现 Done 后执行 python Tools/garden_crew_film.py --motion。录制过程中不要切换场景或窗口。检查日志的位掩码依据 BaseSite 从 0 起算，普通技和专属技分别对应音效位 0～6、7～13。伤害统计只累计本人的直接伤害，不含增伤贡献。

普通攻击、技能与数值入口见 DefensePrototype.GardenCrew.cs，绘制入口见 DefensePrototype.GardenCrewArt.cs。Watch0 至 Watch6 已替换为双动作图集。运行 Tools/garden_crew_art.py 生成新增的四格图集，Tools/garden_crew_sound.py 生成 14 条单声道短音效。源文件位于 Assets/Resources/MiniGarden。
