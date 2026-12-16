# 微缩村庄交接｜搬运工与方糖仓库

更新于 2026-12-14，悉尼。工程位于 `E:\desktop\UnityXiangMu\守住方糖村`，以完整本地工作区为准。部分脚本和素材未纳入 Git，保留当前工作区和原有 GUID。其他角色及手动档说明见[项目总交接](HANDOFF.md)。

## 2026-12-15 · 抽屉式收货口

当前版本见[三级仓库近景](Docs/MiniatureGarden/Atelier/Bram/Bram-Drawer.mp4)和[签收检查](Docs/MiniatureGarden/Atelier/Bram/Bram-Drawer-checks.txt)。每段 7 秒，依次为二级工坊来货、一级训练场来货、三级工坊来货。一级不签收，另外两段在送达时调用领取并检查重复领取。只使用已有编辑器手测档的副本。复测菜单仍为 Tools/MiniGarden/Record porter wait，录制输出已改为 Library/PorterDrawer。630 帧、30 fps、无声，成片取左侧仓库近景。镜头切换在第 7、14 秒。

[托盘生成器](Tools/atelier_bram_drawer.py) 从项目根目录直接运行，生成 BramDrawer 图集。三个落点由 GardenBram.cs 中的 DrawerSill 定义，托盘沿 (1, 0.87) 滑入，箱壁斜率为 -0.263。BramOpening.shader 对货箱和资源标记使用同一投影遮挡，参数须与托盘生成器同步。旧版的分条绘制会产生像素缝。空闲时仅保留木制面板。历史版直立卷门、固定滚轮及其录像不再代表当前外观。

## 历史版本 · 入库后空手离开

[两条路线的 Unity 近景](Docs/MiniatureGarden/Atelier/Bram/Bram-Intake.mp4) · [领取核验](Docs/MiniatureGarden/Atelier/Bram/Bram-Intake-checks.txt)

仓库前不再循环等候。工坊和训练场的搬运分别重复 6 和 3 个步态周期，6.6 秒放下箱子，箱子与人物分开绘制。到 7.6 秒箱子穿过收货口，之后卷门关闭。大叔转身空手走向画面右侧，进入工坊遮挡层。签收前用运输时钟，签收时记下 elapsed 后用 GardenClock 续播。库存与原有单批签收规则保留，未领取前不会发下一批。旧 Wait 资源含 meta 归档在 Docs/MiniatureGarden/Atelier/Bram/PreviousWait。

在项目根目录给 Blender 脚本 Tools/atelier_bram.py 传入 `-- freight depart` 和 `-- trail depart`，再用 `python Tools/atelier_bram_sheets.py --depart --publish` 和 `python Tools/atelier_bram_sheets.py --depart --trail --publish`。每条路线含 24 帧转身、20 帧步态、1 帧独立货箱。已有编辑器手测档首页使用 Tools/MiniGarden/Record porter wait，沿用旧菜单名，输出 Library/PorterIntake。每段从送货第 4.6 秒开始，共 600 帧，30 fps、无声。第一段直接调用 ClaimSiteStock 在到货时领取 3 方糖并重试，第二段不签收 3 绿叶。两段都检查了提前签收被拒绝，已验证批次与余额。未测试手机或未建工坊的布局。以下旧实录仅供历史核对。

## 历史版本 · 搬运与签收实录

[26 秒有声近景](Docs/MiniatureGarden/Atelier/Bram/Bram-Delivery-Close.mp4) · [竖屏全景](Docs/MiniatureGarden/Atelier/Bram/Bram-Delivery.mp4) · [检查记录](Docs/MiniatureGarden/Atelier/Bram/Bram-Delivery-checks.txt)

| 时间 | 画面与实测结果 |
| --- | --- |
| 0–8.4 秒 | 工匠工坊出货，大叔提箱走向方糖仓库，落箱后等待。 |
| 8.4–13 秒 | 仓库显示待签收的 9 方糖。9.5 秒点击签收，库存 9 → 0，持有 38 → 47。大叔低头核单一次，随后回到村庄。 |
| 13–21.8 秒 | 瓶盖训练场发出 6 绿叶。大叔背朝镜头往左上走。18.2 秒提前进仓，看到倒计时，货物和大叔在送达后才出现。 |
| 21.8–26 秒 | 签收绿叶，库存 6 → 0，持有 0 → 6。24.5 秒回村后没有把原箱搬回去。 |

现有 Unity 2022.3.62f3c1 编辑器，WebGL 目标，Game 视图 1080×2340，固定 30 fps，共 780 帧。使用独立手测档副本，测试推进生产队列并缩短两单之间的等待，每单运输仍用原 7.6 秒。按钮探针调用实际 RoomButton 回调，画面与立体声均来自 Unity。成片的两次确认音约在 9.49 和 21.78 秒。Unity 最后一个音频块差 768 个采样，编码时在片尾补了 16 毫秒静音。留在原编辑器的手测档村庄首页，录制副本的余额不会写回。未测手机、低帧率、跨天及重启存档，未重新导出抖音或发布。Console 错误查询为 0，编辑器日志另有 WebSocket TLS 握手失败记录，录制及本地桥接可用。

## 接入与复测

- [地图](Assets/Scripts/DefensePrototype.Garden.cs) 和 [发货](Assets/Scripts/DefensePrototype.LoadingDock.cs) 维持原有单批、UTC 和自取规则。已建仓库才发货，运输气泡可点进仓库查看倒计时，到达后也可在地图直接收取。未装运的其他设施仍可自取。批次量锁定为 shipment，后续产出不随旧回调领取。
- [收货](Assets/Scripts/DefensePrototype.BaseConstruction.cs) 仅由 ClaimSiteStock 扣减并调用 CreditBaseReward。核单、飞入背包和收据只显示结算结果，离开即结束。核验通过的边界包括无仓库、自取、提前领、连续点、旧回调、运输期新增库存、核单中途退出、重新进仓和地图收货。铁匠和园艺师的室内音源可正常播放。
- [搬运与核单](Assets/Scripts/DefensePrototype.GardenBram.cs) 依路线选用工坊正侧面或训练场侧后方独立轨迹。两组各 180 帧，按 320×180 裁切，转回 640×360 坐标，核单单页 30 帧。提箱、落脚和放箱按接触点播放一次，仓内不再循环脚步。货架按容量比例显示，货箱标签和收货单显示准确数量。
- 复测时复用已打开的 Unity。确认独立手测档在村庄首页，点 **Tools → MiniGarden → Record delivery**。用 [录制脚本](Assets/Scripts/DefensePrototype.GardenRoomPreview.cs) 的检查记录 `Library/BramDelivery/checks.txt` 确认本轮结尾为 Done，再运行 `python Tools/atelier_bram_capture.py`。会覆盖本次同名预览，需要比较时先另存。
- 透明源帧和轨迹已归档为 [Freight](Docs/MiniatureGarden/Atelier/Bram/Bram-Freight-RGBA.zip)、[Trail](Docs/MiniatureGarden/Atelier/Bram/Bram-Trail-RGBA.zip)、[Ledger](Docs/MiniatureGarden/Atelier/Bram/Bram-Ledger-RGBA.zip)。还原时将三份解到 `Library/AtelierMotion/Bram/`，保留各自一级子目录。母版和旧版资源仍在 [Bram 目录](Docs/MiniatureGarden/Atelier/Bram/)。不要重跑 final 覆盖已认可样片。
- [图集工具](Tools/atelier_bram_sheets.py) 默认写暂存区，`--publish` 发布工坊与核单，`--trail --publish` 发布训练场。[拟音工具](Tools/atelier_bram_audio.py) 读取 OriginalAudio 中留存的原始 WAV，`--publish` 发布三段短音效。新版 19 份运行资源共 8,852,371 字节，旧版为 12,098,056 字节，均不含 meta。下载大小、运行内存另测。

## 历史交接原文

下面保留 16:24 的原始问题和原型资料。旧版停止点、操作建议和验证状态均以上文为准。

2026-12-14 16:24，悉尼时间。工程 `E:\desktop\UnityXiangMu\守住方糖村`，`master` / `cfed6b6`。**以本机完整工作区为准，不是以 Git HEAD 为准。** 其他角色、村庄全局规则和手测步骤见 [项目总交接](HANDOFF.md)。本次按用户要求停在交接，不继续改功能。

## 先听用户的原话

> 他这个搬来搬去，要有意义才行呀。还有，特别是进到那个详细页面的时候，还播放他从这个地方，让他搬到几步外的那个地方，有什么意义呢？

用户认可的是[果园大叔的独立角色样片](Docs/MiniatureGarden/Atelier/Bram/Bram.mp4)，不是后来的搬运逻辑。保留他的体型、针织帽、铅笔、胡子与表演质感。每个村民要独立设计，不用旧角色换装顶替。先做高模、动画、高清渲染，保留无损源，再为游戏轻量化。用户重视直接看有声运行视频。

**下次获准继续时，先解决动作的因果关系，不要再调走几步、循环多久。** 玩家应看得出货从哪里来、是什么、何时能收、收到多少。仓库详情不是第二条运输路线。已提议让大叔拿单核货，用户尚未确认这套具体实现，不要说已验收。

## 进度分界

| 阶段 | 实际状态 |
|---|---|
| 独立角色 | [Blender 母版](Docs/MiniatureGarden/Atelier/Bram/Bram.blend)、[无损视频](Docs/MiniatureGarden/Atelier/Bram/Bram-RGB.mkv)、[无损透明帧包](Docs/MiniatureGarden/Atelier/Bram/Bram-RGBA.zip) 已保留。6 秒、180 帧。别重跑 `final` 覆盖。 |
| 当前 Unity | 仍是橘子箱版本。[16 秒近景](Docs/MiniatureGarden/Atelier/Bram/Bram-Close.mp4) / [竖屏全景](Docs/MiniatureGarden/Atelier/Bram/Bram-Village.mp4)。前 10 秒是**测试脚本模拟收货后的返程**，后 6 秒是仓库循环。它们证明显示和混音可用，不证明真实货单闭环。不是手机实测。 |
| 最新尝试 | Blender 已完成封箱运输和手持夹板核单两组渲染。已逐个检查 210 张 PNG 文件结构、尺寸、RGBA 和编号，抽看过[核单姿势](Library/AtelierMotion/Bram/Ledger/take0016.png)。尚未验证新动作连续性、贴图打包、Unity 接入、业务或新视频。 |
| 停止点 | 新需求后只改了两个 Python 工具，**没有运行新版打包器，没有替换 Unity 图集或修改收货逻辑**。已退出 Play，临时手测标记已消费，渲染正常结束，无遗留后台任务。未提交、未导出、未上传。 |

## 现在最容易丢的东西

- 新帧在 `Library/AtelierMotion/Bram/Ledger/take0001.png` … `take0030.png`（1920×1080），以及 `Library/AtelierMotion/Bram/Freight/take0001.png` … `take0180.png`（960×540，地图用）和各自的 `track.json`。**Library 会随缓存清理而丢失；迁机先复制这两个文件夹。旧无损包没有这两组新帧。** Ledger 的轨迹文件也有 180 条，实际只渲染了前 30 帧。若需高清封箱母版，另开输出目录提高 `freight` 渲染比例，不要把 960×540 当成 1080p。
- [建模脚本](Tools/atelier_bram.py) 新加 `ledger` 和 `freight` 两个模式。仅缺帧时在工程根目录用 PowerShell 重建对应组：`& E:/software/Blender/blender.exe -b --factory-startup -t 8 --python-exit-code 1 -P Tools/atelier_bram.py -- ledger`，封箱改最后一个参数为 `freight`。两组共用已认可的同一个大叔，不是其他村民。
- **别直接运行** `python Tools/atelier_bram_sheets.py`。[新打包器](Tools/atelier_bram_sheets.py) 会直接改写 `Assets/Resources/MiniGarden/Bram*.png`、布局和轨迹，新增 `BramLedger`。先把现存同名资源及 `.meta` 备份到 Assets 外，建议改成先输出到 Library 暂存、检查后统一替换，保留原 GUID。现有工作区大量文件未跟踪，不能靠 Git 恢复。不要 clean/reset 或全量暂存。
- **尺寸陷阱：** 现有 [LoadBram / DrawBram](Assets/Scripts/DefensePrototype.GardenBram.cs) 按 640×360 读图和绘制；新版 Freight 裁切坐标为 320×180，但锚点、步幅仍以 640×360 为单位。可让 `LoadLayout` 校验 320×180，只将裁切矩形 `pixels` 的位置和大小乘 2，UV 不变，保持原轨迹。Ledger 独立 1 页 30 帧、640×360，不能套 `frame/36` 或箱子阴影。检查 [LoadLayout](Assets/Scripts/DefensePrototype.GardenMotion.cs) 和 [LoadCraftPages](Assets/Scripts/DefensePrototype.GardenCraft.cs) 的实际签名。无损是母版及图集裁切还原，不是缩小或 GPU 压缩无损。

## 接手时按这条线查代码

1. [地图](Assets/Scripts/DefensePrototype.Garden.cs) `DrawGarden`、`GardenStock` → [物流](Assets/Scripts/DefensePrototype.LoadingDock.cs) `StartDockBatch`、`FreightTime`、`DockSecondsLeft`、`DrawStockAction`、`ReceiveParcel`。先确认哪一批由哪个设施发货、哪些可直接领。`Salvage` 是工坊的方糖，`Training` 是训练场的绿叶，不是温室。`shipment` 是本批量，不等于此刻全部库存。
2. [地图绘制](Assets/Scripts/DefensePrototype.GardenMotion.cs) `DrawGardenPeople` → [DrawFreightBram](Assets/Scripts/DefensePrototype.GardenBram.cs)。现在 `dockActive` 为真就向仓库搬，否则用 `pickupStarted` 把同一箱搬回去。建议只在真有在途货单时画对应来源到仓库的单程，封箱标签用本批资源图标。到货后等签收，不把箱子反向搬回。无货就待命。注意现有路线可能和红帽主角交叠、箱子被领取气泡挡住。不要动发货冷却来修视觉。
3. [仓库内景](Assets/Scripts/DefensePrototype.GardenRoomMotion.cs) `BaseSite.Storage` → `DrawWarehouseBram`。目前只要建成就重复 6 秒搬箱。建议改为：在途展示来源、数量、剩余时间；到货后展示待收货物；点击原收货按钮且结算成功时只核单一次，显示实收与持有量变化；空仓安静待命。货架按真实库存变化，重复进入不重播，不阻塞退出。同步移除 [CraftRoomTime](Assets/Scripts/DefensePrototype.GardenCraft.cs) 的 Bram 循环脚步及落箱声，别影响铁匠、园艺师或其他房间。现有确认音可先沿用。
4. [库存面板及结算](Assets/Scripts/DefensePrototype.BaseConstruction.cs) `DrawWarehouse`、`DrawBaseSiteDetails`、`ClaimSiteStock` → [CreditBaseReward](Assets/Scripts/DefensePrototype.BaseOperations.cs)。保留原有唯一扣库存和加资源路径，反馈用最终 `earned`，不要按点击、动画结束或预估 `payoutCount` 再发一次。库存与玩家持有量分开。优先复用现有按钮和货架，不另造经济系统。

## 验证与交付

- 复用已打开的 Unity 2022.3.62f3c1、WebGL、[场景](Assets/Scenes/DefensePrototype.unity)。查 MCP 状态，勿开第二个编辑器。脚本修改后刷新并查 Console。按总交接的 `Temp/ManualOutpostPreview.once` 进入独立档，确认 `manualOutpostPreview=true`、`state=Ready`、`wasOnBaseMap=true` 才录。[SaveProgress](Assets/Scripts/DefensePrototype.Progression.cs) 在该档跳过存档。勿改真实进度。
- [旧录屏器](Assets/Scripts/DefensePrototype.GardenRoomPreview.cs) `CaptureGardenCrafts(true)` 强制 `dockActive=false`、逐帧改 `pickupStarted`，还断言 `craftIsBram` 循环成立。**不能原样用于新方案。** 保留默认铁匠园艺师分支；在临时进度副本里创建货单，按捕获帧推进测试到货时间，调用真实按钮回调，最后恢复进度、计时、音频、页面和后台设置。不要改线上 UTC 逻辑。旧录制工具 [atelier_bram_capture.py](Tools/atelier_bram_capture.py) 固定 480 帧、第 300 帧切场、48 kHz 双声道及旧文件名；新录制请换目录和文件名，按实际时长调整，防止覆盖旧样片或混入旧帧。
- 验收至少覆盖：在途不可提前领取；到达后只领一次；领后再点或重进不重复；库存扣减等于持有量增加；无货不搬，无循环落箱声；两种资源、无仓库、切回地图、其他职业音效正常。交付有声 Unity 竖屏实录及近景，视频能直接看清“发货 → 到货 → 玩家领取 → 账目变化”。没有跑过的不要说已通过。

