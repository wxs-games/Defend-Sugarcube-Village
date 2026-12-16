# 守住方糖村 · Unity 项目交接

## 2026-12-16 工程与仓库改名

工程位于 E:/desktop/UnityXiangMu/守住方糖村。旧路径 DOUYIN 是兼容目录链接，两处对应同一份工作，不要重复打开、同步或清理。GitHub 现为 https://github.com/wxs-games/Defend-Sugarcube-Village 。本地 origin 已更新，本轮没有推送工作区内容。抖音工具请打开新根目录下 Build/Douyin-20261216-130639/tt-minigame。历史记录也已改显示名，请通过路径区分。线上游戏名需在平台单独处理。

## 2026-12-16 本地游戏名称

Unity 产品名和抖音本地项目名统一为《守住方糖村》。项目目录、存档键、抖音 AppID 以及 Unity 当前应用标识维持原值。旧版《边界防线》APK 的包名 com.wxsgames.boundarydefense.preview 与当前开发配置不同。历史安装包和线上平台名称未改。


## 2026-12-16 多比例竖屏适配

- 最新抖音本地导出 Build/Douyin-20261216-130639/tt-minigame，数据标记 91a889ead40a8bb7。抖音开发者工具复查 iPhone 15 Pro 和 Xiaomi 15 村庄首页，600×1335 与 590×1278 截图上下均无整条纯色边，控制台各 0 error。未发布，未测物理设备。
- DefensePrototype.Portrait.cs 统一安全区、胶囊、战斗相机和触摸映射。540×1170 保持逻辑范围，宽屏战场左右为不可点击木饰边，地图用等比单位，点击与绘制共享 GardenRect。弹窗在安全区内居中，长文案仍需单独检查。
- Unity 用 Temp/ManualOutpostPreview.once 隔离存档进入 Play，村庄就绪后运行 Tools/MiniGarden/Check portrait。编辑器在 Game View 内绘制七种模拟尺寸和合成安全区，Library/PortraitCheck/log.txt 应以 Done 结束。python Tools/portrait_gallery.py 检查 77 张 PNG 边缘并生成 Docs/MiniatureGarden/Portrait/index.html。检查含 21 次战场屏幕坐标往返，结算与选卡是测试脚本触发页面，不能替代真人通关。

## 2026-12-16 米洛巡逻修复

最新本地抖音目录 Build/Douyin-20261216-023416/tt-minigame，已在 IDE 复测，未上传。旧版 015224 在模拟器原地反复起步。GardenCraft.cs 的 GardenLoopTime 在 WebGL 播放器中仅用 GardenClock 推进，避免音频进度回拉动画。Unity 编辑器仍保留原音频同步。Tools/check_village_patrol.py 可对空村 590×1278 的连续编号截图测帽子位移，旧包 13 张 11.81 秒横纵跨度 4.4 / 5.1 px，新包 13 张 11.67 秒 49.4 / 71.4 px，确认往返。未验证真机帧率与长时间音画同步。

## 2026-12-16 守卫队、培养与抖音本地复测

- 入口见 Assets/Scripts/DefensePrototype.VillageWorkshop.cs。原 Unity 编辑器隔离测试 Tools/MiniGarden/Check bench 通过。见 Docs/MiniatureGarden/Bench/checks.txt 和 Overview.jpg。米洛有永久养成，另七人现有上阵、技能和替换，独立成长尚缺。保养沿用原存档三槽。分拣页和部分图标仍待重做。
- 本地最新项目 Build/Douyin-20261216-021029/tt-minigame，未上传，未配正式广告位。WebGL 五组旧动作贴图限制到 512，OrganicCombat 构建报告 131.85 → 67.64 MiB。导出目录含符号 150.4 → 134.7 MiB，不能当作首包或内存。详见 Docs/MiniatureGarden/Bench/FinalCheck.txt。125 段音频适配器测试通过，未真机听测。
- 抖音工具 iPhone 15 Pro 预览，村庄 → 伙伴 → 返回 → 冒险 → 返回，控制台查询 0 error。人数避开菜单，见 Capsule.png、FinalTeam.png、FinalStage.png、VillageEnd.png。触摸计数接口无返回，以截图和控制台为准。下一步在小米 15 和真机验证，特别留意旧动作贴图降采样、首领关卡与启动内存。

## 2026-12-16 村庄事件第二版

[玩法与复测](Docs/MiniatureGarden/Notices/Rounds/README.md) · [挑战近景](Docs/MiniatureGarden/Notices/Rounds/Close.mp4) · [完整录像](Docs/MiniatureGarden/Notices/Rounds/Village.mp4)

已用三路防守、拖补片修屋顶、限重装箱替换原点按挑战。交互在 DefensePrototype.NoticeBoard.cs。进入挑战时写 rules=1，旧挑战保留原分数等待结算。录像菜单仍为 Record notices，改录 2160 帧，输出在 Notices/Rounds。第一版文档只作历史参考。

## 2026-12-16 村庄动态事件

[事件规则与复测](Docs/MiniatureGarden/Notices/README.md) · [三项预览](Docs/MiniatureGarden/Notices/Village.mp4)

首关通关并建好工坊后，回村启动 45 秒等待。蚁群、暴雨、蛋糕按顺序轮换，领奖后等待 15 分钟。逻辑在 DefensePrototype.VillageNotice.cs，存档为 BaseProgress.notice，录像在 DefensePrototype.NoticePreview.cs。当前三项共用点按玩法，蚁群没有进入常规战场。Unity 隔离录像用加速时钟，不写玩家进度。新增汉字已经由 Tools/game_fonts.py --repair 补入。

## 2026-12-16 怪物步态修正

[制作与复测](Docs/MiniatureGarden/Gait/README.md) · [瓢虫慢放](Docs/MiniatureGarden/Gait/Lady.mp4) · [六章实录](Docs/MiniatureGarden/Gait/Leaders.mp4)

重新渲染 38 套共 720 帧，腿段定长、巨人臂长固定，Unity 抵消父节点非等比缩放后再转向，移除受击挤压。六章提前出首领的隔离测试通过 2738 次比例、正交与道路位置检查。录制菜单 Record finales 现写入 Library/GaitFilm，旧版 Finales 录像保留作对照。尚未逐怪实战验收或上手机。

## 2026-12-16 六章视角和章末战斗

[制作、复测及首领时间表](Docs/MiniatureGarden/Finales/README.md) · [首领实录](Docs/MiniatureGarden/Finales/Leaders.mp4) · [八份新档](Docs/MiniatureGarden/Finales/Results.md)

目前六章都用 Depth。GardenFinale 控制章末技能，GardenStride 映射四套新增 24 帧造型。保留旧版 Watch、Scout 图集给编辑器对照及非战斗用途。旧 30 套步态检查通过 catalogueTrails 开关隔离，不调用新机制，开关已编译，未另跑旧录像。第 5、10、15、20、25、30 关更新 GardenBalance。4 组种子两条路线共 250 场，所有普通关首通，章末 10 次首败全部一次重试通过。每关投资的种子 3 在 30 关也败过一次，检查后续真人体验。此次仍观察到旧域 GC 句柄释放错误和插件 TLS 日志，未验证真机。

## 2026-12-15 第一章视角样板

[视角对照和重建说明](Docs/MiniatureGarden/Depth/README.md) · [并排对比](Docs/MiniatureGarden/Depth/Compare.mp4)

第一章米洛和伙伴使用独立的 Depth 图集，36°，伙伴高度 101。GardenTerrain 和 LivingPlate 共享远端收窄量，碰撞、步幅与显示同步。SelectChapterGround 在选好地面后显式启用它，避免编辑器预览退出后只显示相机底色。第 5 关控制刷怪测试通过，其他章节保留原视角。未发布，暂时多保留 5.51 MB 源数据。Unity 有一条旧域 GC handle 释放报错，未定位来源。

## 2026-12-15 七名伙伴双动作

[制作与复测](Docs/MiniatureGarden/Crew/README.md) · [动作对比](Docs/MiniatureGarden/Crew/Duet.mp4) · [第 15 关双动作实录](Docs/MiniatureGarden/Crew/CrewMotion.mp4)

每人 Basic 和 Special 两个 Blender Action，母版在 Docs/MiniatureGarden/Crew/Rigs。生成脚本为 Tools/garden_duet.py。游戏在 GardenWatch 中读取每人两视角共 130 帧，普攻与专属分别占 18 和 26 帧。动作播放和攻效共用 BasicRelease 与 SpecialRelease，伤害与冷却未改。录制路径更新至 Library/CrewMotion，使用 python Tools/garden_crew_film.py --motion 导出。此前 82 帧的 Watch 资源不再兼容。

## 2026-12-15 七名伙伴独立进攻

[技能、出手时间和录制流程](Docs/MiniatureGarden/Crew/README.md) · [第 15 关实录](Docs/MiniatureGarden/Crew/CrewBattle.mp4) · [连续测试](Docs/MiniatureGarden/Crew/Campaign.md)

在 DefensePrototype.GardenCrew.cs 独立推进伙伴行动，普通攻击与专属技能各用不同时间和音效，出手复用已有 Watch 动画。防线受击经 StrikeGate 结算，角色重部署时清空标记、护盾与在途攻击。第 15 关录像对应两套阵容的第一波，自动优选卡。四组种子各两份连续新档合计 246 场。正式参数与最终测试一致，单独调整了 5、10、20、23、25、27、30 关。后续需对比手动搭配阵容与默认阵容的后期强度，复核目标提前死亡时的追击转向，以及低端设备同屏性能。

## 2026-12-15 第四次选卡与专精

[固定开局对比](Docs/MiniatureGarden/Balance/Focus.md) · [随机选卡连续闯关](Docs/MiniatureGarden/Balance/FocusRoutes.md) · [三选一截图](Docs/MiniatureGarden/Balance/FocusFull.png)

从第三关起，第四次选卡可选择落果连击、蜂群追猎、荆棘防线。专精只存本局，切波时快照，波次重试恢复快照。GardenSkills 控制升级、触发与推荐，BloomArt 绘制选择页面，Progression 管理重置。GardenBalance.json 中 beeEcho 和 fruitEcho 仅影响专精选定后的追加攻击，rootBoss 仅放大荆棘专精的花刺对首领的伤害。初版三个系数均为 1，推荐算法也有改动，前后数据不能用来单独估计系数效果。

复测先读 Focus.md，模式 4 为优选，5～7 强制第四次的专精。旧 Draft 系列数据对应专精之前的版本。关注荆棘清场速度、蜂群高耐久与随机选卡的连败。请使用编辑器隔离手测档。

## 2026-12-15 三选一和技能联动（历史版本）

[配对测试](Docs/MiniatureGarden/Balance/Draft.md) · [连续存档](Docs/MiniatureGarden/Balance/DraftRoutes.md) · [Unity 编辑器截图](Docs/MiniatureGarden/Balance/DraftFull.png)

三组联动与推荐在 GardenSkills，界面在 BloomArt，GardenAudit 的 3、4 模式配对运行，请单独使用 DraftJobs.txt。后续优先检查第 27 关连败及培养后所有组合都成型的趋同问题。以下两轮守村曲线数据为本次技能更新之前的记录。

## 2026-12-15 守村第二轮数值调优

先读[第二轮调优与复测](Docs/MiniatureGarden/Balance/Pacing.md)。251 场连续测试及 24 场步长检查。升级按等级消耗 1～5 片绿叶，旧档按实际支付退款。正式配置与 trial 测试文件哈希一致，jobs.txt 已恢复正式读取。

## 2026-12-15 守村第一轮数值复测（历史记录）

先看[独立关卡与工坊实测](Docs/MiniatureGarden/Balance/README.md)和[四份连续新档](Docs/MiniatureGarden/Balance/Pass1/Routes.md)。当前曲线在 Assets/Resources/MiniGarden/GardenBalance.json。使用隔离手测档，不要在正常存档运行测试。复测前备份 Library/GardenBalance 中的结果，两个模式共用 results.csv。

连续测试 125 场，每关培养首次通过 60/60，卡关再培养 55/60，5 次回村重试全部过关。每关培养中 40 场满耐久结束，含治疗。四档剩 51～54 绿叶，测试只培养米洛且不收生产，先复测伙伴分流和其他装备，再决定绿叶消耗。两组种子不足以确定真人胜率。重试会重新选卡。

上次更新于 2026-12-14（悉尼时间）。**先读[红帽男孩三维投掷与五种技能](Docs/MiniatureGarden/Atelier/Scout-Ranger/Throw.md)**。当前战斗已转为自动守村，红帽男孩用原始三维母版程序化绑骨并渲染透明视频，Unity 播放整帧。左右独立渲染，已接入双向转身。不要镜像或切分角色图。[第一波转身实录](Docs/MiniatureGarden/Garden-Turns.mp4)延后选卡，按出手日志补投掷声，详见上方交接。第一波的[有声技能实录](Docs/MiniatureGarden/Garden-Blooms.mp4)为演示安排选卡并缩短空场等待，未检验自然进度和真机性能。

**村庄见[村庄四位居民交接](Docs/MiniatureGarden/Atelier/Village/README.md)**。大厅管事、训练员、瞭望员与邮差已同时接入村庄和室内。可直接查看[动作近景](Docs/MiniatureGarden/Atelier/Village/Village-Cast-Close.mp4)与[竖屏操作和原声](Docs/MiniatureGarden/Atelier/Village/Village-Cast.mp4)。上轮两条单程货运、仓库到货和一次性核单见[搬运工与仓库交接](HANDOFF-BRAM.md)。

## 接手先看这三件事

1. **以这台电脑的完整工作区为准。** 根目录为 `E:\desktop\UnityXiangMu\守住方糖村`，当前分支 `master`，交接时 HEAD 为 `cfed6b6`。工作区有大量未提交的修改、删除及未跟踪文件。已核实 [村庄动画脚本](Assets/Scripts/DefensePrototype.GardenMotion.cs)、[主角母版](Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend) 和最近实录都未跟踪。仅克隆远端或只传 Git 补丁会漏掉新内容。先看 `git status -sb`，保留现有改动、原图与同名 .meta，避免执行 clean、reset、批量还原或全量暂存。迁移到另一台电脑时，把未跟踪的 Assets、Packages、ProjectSettings、Tools、Docs 内容一并核对。
2. **沿用现有 Unity。** 当前场景 [DefensePrototype.unity](Assets/Scenes/DefensePrototype.unity)，编辑器版本 `2022.3.62f3c1`，活动目标 WebGL。录完四位村民后保留手动测试档 Play 模式，回到村庄首页。先查窗口与项目路径。用户明确不希望再开第二个 Unity。若只需看效果，直接看视频，无须停掉用户正在操作的编辑器。
3. **主角与园艺师实录。** [7 秒互动近景](Docs/MiniatureGarden/Atelier/Scout-Ranger/Garden-Reply-Detail.mp4) 展示收水、对视、回礼、重新浇水。[19.2 秒完整竖屏实录](Docs/MiniatureGarden/Atelier/Scout-Ranger/Garden-Reply.mp4) 有连续两趟，约 4–6 秒看回礼，约 14–16 秒看安静经过。两个视频都来自 Unity Game 视图与游戏混音。旧文件 Garden-Greeting、Unity-Walk、Unity-Sound 仅供比较。

## 用户定下来的方向

- 产品是抖音竖屏小游戏，已有 Windows、APK 和抖音 WebGL 的历史工作。现阶段优先把游戏做扎实。用户要编辑器预览时，不要顺手导出抖音、推送 GitHub 或发 Release。用户要求手测时保留手动控制，不要启动自动战斗。用户要求安卓模拟器测试时优先雷电和 ADB，抖音开发者工具里的小米 15 预览是另一套测试环境。
- 当前题材是**微缩人类生活在日常物品组成的村庄**。明亮卡通造型、细线、赛璐璐明暗，保留材质和环境光，注意落地阴影、前后遮挡、物体尺度。避免一味压暗、过度发光、塑料感或粗重描边。主角是戴红帽和护目镜、背橡果包的男孩。主界面可对照 [村庄原图](Docs/MiniatureGarden/Village-original.png)、[主角参考](Docs/MiniatureGarden/Hero-v2.png) 与上方最新实录。Docs 里旧科幻基地、炮塔、旧术语和早期战斗图属于不同阶段。
- 建筑本身承担入口，七块地可独立交互，未建为空地，建造和升级有外观变化。避免靠永久文字牌解释建筑功能，避免大幅“开始战斗”按钮。当前任务在主界面常显、整卡点击引导、长按拖动。用户明确不要“前往”字样，不把“收取设施产出”当任务。收获提示以图标和数量为主，贴近所属建筑。
- 长期玩法方向为闯关、回村经营、领取资源、成长、继续闯关。局内随机构筑只在本局有效，角色和装备长期成长，逐步开放出战位和技能。普通关推进快，关键关有成长需求。商业化走自愿激励广告，无内购，广告只加速。以上是设计约束，不能据此宣称所有关卡、经济或广告已经验收。
- 用户重视动作的重量、意图、清晰度和连续性。优先交付带实际声音的 Unity 视频，最好同时给局部和竖屏。看脚底、手指、手腕、嘴型、物品受力和交接，单凭帧数连续不足以证明自然。能用代码和现有工具做好就直接做，需外部生成或提交素材时先和用户明确范围。

## 代码与资源地图

核心是 `Douyin.Prototype.DefensePrototype` 的多个 partial 文件。先沿调用链定位，避免只改到旧界面。运行资源集中在 [Assets/Resources/MiniGarden](Assets/Resources/MiniGarden/)。

| 要改什么 | 从这里开始 |
| --- | --- |
| 村庄布局、安全区、资源栏、主角点击 | [Garden.cs](Assets/Scripts/DefensePrototype.Garden.cs) 的 GardenRect、DrawGarden。底图坐标 910×1728，交互和绘制共用变换 |
| 七个地块、等级、占用判定 | [GardenPlots.cs](Assets/Scripts/DefensePrototype.GardenPlots.cs) 的 Lots、Occupied 和 [BaseConstruction.cs](Assets/Scripts/DefensePrototype.BaseConstruction.cs) 的 BaseSite |
| 居民、巡路、脚步、脚下阴影、招呼选择 | [GardenMotion.cs](Assets/Scripts/DefensePrototype.GardenMotion.cs) 的 ScoutTime、ScoutPose、DrawGardenPeople、DrawScout |
| 铁匠与园艺师、室内音效、共用时钟 | [GardenCraft.cs](Assets/Scripts/DefensePrototype.GardenCraft.cs) 的 GardenLoopTime、CraftRoomTime、DrawCraft |
| 室内页面与场景 | [GardenRooms.cs](Assets/Scripts/DefensePrototype.GardenRooms.cs) 和 [GardenRoomMotion.cs](Assets/Scripts/DefensePrototype.GardenRoomMotion.cs) |
| 存档与测试档 | [Progression.cs](Assets/Scripts/DefensePrototype.Progression.cs) 的 LoadProgress、manualOutpostPreview 和保存保护 |
| 编辑器录制 | [GardenPlayCheck.cs](Assets/Editor/GardenPlayCheck.cs)、[GardenRoomPreview.cs](Assets/Scripts/DefensePrototype.GardenRoomPreview.cs)、[GardenPreview.cs](Assets/Scripts/DefensePrototype.GardenPreview.cs) |

七个地块按存档索引依次为 Command 村庄大厅、Salvage 工匠工坊、Training 瓶盖训练场、Storage 方糖仓库、Lookout 瞭望塔、Crops 草莓温室、Post 委托邮局。保留枚举顺序。RoomCopy 将烬钢、战术芯片、辉晶映射成方糖、绿叶、蜜滴。数据仍使用 salvage、training、crystals，检查文案时也要看旧字符串和映射，别盲目替换存档键。

## 最近一次互动怎么工作

**12 月 14 日主角图集更新**：下文 9×8、8×5 是裁剪前的源网格。当前 Unity 的五页由 `Tools/atelier_scout_pack.py` 按 4 像素对齐紧排，`ScoutLayout.bytes` 记录各页宽高和每帧 x/y/w/h/left/top（小端 ushort，左上原点），必须同步更新。`Tools/atelier_scout_sheets.py` 已自动接入；原始五页备份在 `Docs/MiniatureGarden/Atelier/Scout-Ranger/OriginalSheets`，仅恢复本版时用 `python Tools/atelier_scout_pack.py --publish`。本次源 RGBA、Unity DXT5 回读可见像素及相邻一圈均通过 328 帧还原对比。Play 下五张纹理 Profiler 合计 37,621,064 → 18,892,072 字节；不代表真机或包体。新版本尚未重录。

1. Blender 用 Python 驱动三维模型，Cycles 离线渲染透明帧。Unity 运行时用图集 UV 绘制，位置、阴影、点击和互动由逻辑控制。MP4 只用于审阅。修改运行时观感要更新对应图集和代码。
2. 主角每趟 288 帧、30 fps、9.6 秒。Scout 至 Scout3 每张 9×8 格，每格 224×256。ScoutTrack.bytes 每帧 8 个小端 float，依次是根位置 x/y、两只脚各自的 x/y 和阴影强度。ScoutSteps.wav 是 24 kHz 单声道程序化音效，20 次轻重不同的触地。步态、脚印和音效共享 [atelier_stride.py](Tools/atelier_stride.py)。改变时长或触地时间后，同步重生成轨迹、图集、音效及录制检查。
3. DrawGardenPeople 在每趟跨过第 128 帧时决定是否交流，双方共用这次决定。温室已建时第一趟问候，下一趟安静经过。未建时隐藏园艺师，主角走安静分支。主角安静动作覆盖帧 128–167，来自 ScoutQuiet。对话中的自然闭嘴、微笑、短暂张嘴和嘴角恢复由 [atelier_scout_motion.py](Tools/atelier_scout_motion.py) 的 expression 驱动。原始母版仍可能显示固定嘴型，单独出静帧也要应用动画姿势。更换母版要复核对象顺序、Grin 网格、脸颊射线贴合和手指顶点布局。
4. [atelier_motion.py](Tools/atelier_motion.py) 里的 reply 是 72 帧、2.4 秒的专用回礼。主角帧 128–199 时接管村庄园艺师。她扶正壶、松开侧把、抬头挥手点头、再握住把手继续浇。此前飞出的水滴保持原有轨迹。GardenerReply.png 为 1872×1920，9×8 格，每格 208×240。常规浇水共 150 帧，回礼接在原动作第 102 帧，退出接回第 36 帧。温室内仍使用原 5 秒循环和独立水声，主界面没有另加语音。
5. 处理过的坑包括匀速碎步、支撑脚滑动、头肩同时转、挥手遮脸、手穿橡果包、手腕脱离前臂，以及直接使用音频分块时间带来的重复帧。保留连续游戏时钟和音频偏差校正，检查两趟的循环接缝。主角、铁匠、园艺师、搬运工与本次四位居民均已使用预渲染动画。

## 复测与交付

在项目根目录用 PowerShell 7 操作。已有编辑器和手动档能用时直接复用。需要重新加载测试档时，先确认用户没有在操作，再停止 Play，在下一次 Play 前创建一次性标记。

~~~powershell
Set-Location 'E:\desktop\UnityXiangMu\守住方糖村'
Get-Process Unity | Select-Object Id,MainWindowTitle
if (-not (Test-Path Temp/ManualOutpostPreview.once)) {
    New-Item -ItemType File -Path Temp/ManualOutpostPreview.once
}
~~~

进入 Play，确认标记已被消费，Editor.log 出现 `Manual outpost preview ready`。测试档大厅 3 级、其他地块 2 级，方糖 38、蜜滴 10，工坊和训练场有库存。该档跳过正常存档读写。不要清 PlayerPrefs。若要求手测，停在这里即可。

要录这次互动，在 1080×2340 Game 视图回到村庄首页，退出弹层，选择 **Tools → MiniGarden → Record scout**。录制只在手动测试档、Ready 状态、村庄首页且未录制时启动。录制会暂时切入温室并恢复首页。原始输出会复用 `Library/ScoutSound/`，要比较版本时先保留旧文件。看 check.txt 的本次时间、Audio capture True、两次 quiet 值和 Complete。当前应有 726 张 JPG、timing.csv、mix.f32。两趟巡路共 576 帧，再录 150 帧温室。等待结束后执行以下命令。

~~~powershell
Get-Content Library/ScoutSound/check.txt
python Tools/atelier_scout_video.py --reply
Get-ChildItem Docs/MiniatureGarden/Atelier/Scout-Ranger/Garden-Reply*.mp4 |
    ForEach-Object { ffprobe -v error -show_entries stream=codec_name,width,height,duration,nb_frames -of compact $_.FullName }
~~~

脚本会覆盖同名 MP4。近景截取第 2–9 秒，竖屏保留两趟。其他菜单有 Record crafts、Record rooms、Record growth。编辑器重载期间桥接可能暂时断开，先检查进程、日志与编译状态。优先使用可用的 Unity MCP。本机还留有临时脚本 `Library/garden_mcp.py`，可在存在时执行下列只读检查。Library 属于缓存，不能假设换机器后还在。

~~~powershell
python Library/garden_mcp.py '{"type":"get_editor_state","params":{}}'
python Library/garden_mcp.py '{"type":"read_console","params":{"action":"get","types":["error"],"count":3,"format":"plain"}}'
Get-Content "$env:LOCALAPPDATA/Unity/Editor/Editor.log" -Tail 30
~~~

## 需要重新制作素材时

本机 Blender 5.1.2，Python 3.13，依赖 Pillow、NumPy、SciPy、FFmpeg、ffprobe。脚本从项目根目录解析路径。下列命令会写入素材和覆盖对应输出，按需分组执行。只看成片、复测或调整一般 UI 时不需要重渲染。

~~~powershell
$blender = 'E:/software/Blender/blender.exe'
$master = 'Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend'

# 主角。先抽查姿势，满意再跑完整 288 帧和 40 帧安静动作
& $blender -b --factory-startup --disable-autoexec $master -P Tools/atelier_scout_motion.py -- check
& $blender -b --factory-startup --disable-autoexec $master -P Tools/atelier_scout_motion.py
python Tools/atelier_scout_sheets.py
# 改过步点或脚步声音设计时再运行
python Tools/atelier_steps.py

# 只重做主界面园艺师回礼
& $blender -b --factory-startup --disable-autoexec -t 8 -P Tools/atelier_motion.py -- atlas garden reply
python Tools/atelier_sheets.py reply
~~~

主角建模脚本是 [atelier_scout.py](Tools/atelier_scout.py)。铁匠和园艺师造型在 [atelier_villagers.py](Tools/atelier_villagers.py)。基础浇水用 `-- atlas garden`，铁匠用 `-- atlas`，分别配套 `python Tools/atelier_sheets.py Gardener` 或 `python Tools/atelier_sheets.py Smith`。这两条基础打包命令还会读取 `Library/AtelierMotion/<角色>/foley.wav`，先确认缓存存在并保留现有 Room.wav。单独打包 reply 不依赖该音频。检查 PNG 透明边缘和图集尺寸，保留 GUID，等 Unity 导入结束后再进 Play。

## 验证边界与后续建议

- **已验证**。本机同一个 Unity 编辑器、温室 2 级测试档、1080×2340、30 fps、48 kHz 立体声捕获。两趟分别触发回礼和安静分支，主角时钟每趟连续 288 帧，40 次脚步与画面相差约 21 毫秒。上一轮 Unity Console 错误查询为 0。此为固定帧率录制检查，不能据此断言手机实时帧率或包体合格。
- **尚未实测**。新存档空地、建造中途、温室 1/3 级、快速切页面、低帧率、静音和前后台切换。下一次做互动回归时优先检查这些，并关注未建时是否向空地挥手、回礼结束后是否跳帧或空浇。本轮已经单独检查大厅、训练场、瞭望塔、邮局的空地与三个建筑等级，尚未从真实新档完整走一遍建造流程。
- **包体有待实测**。仅 GardenerReply.png 原文件约 4.2 MB。对比 WebGL 构建报告、首包和纹理内存后再决定分包、压缩或裁掉透明区，保住手、脸、水滴和文字清晰度。不要把 PNG 大小当下载量。最近这版没有重新导入抖音、发布或用手机验证。
- **上线前另查**。[激励广告说明](Docs/激励视频版.md) 和 [DouyinAds.cs](Assets/Scripts/DefensePrototype.DouyinAds.cs) 可供排查。当前场景序列化的 useDouyinRewardedAds 为 0，Unity Play 使用本地演示。旧版抖音接入不代表新版真实广告、包体或真机已通过。历史 [数值与商业化参考](Docs/疯狂水世界参考与本项目数值商业化.md) 和 [前五关旧测试](Docs/前五关雷电模拟器实测.md) 仅作背景，不能当作当前版本的测试结论。

