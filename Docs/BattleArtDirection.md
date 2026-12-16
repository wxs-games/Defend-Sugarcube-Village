# 边界防线 · 战斗画面美术规则

以竖屏 360 × 780 的实际显示尺寸审稿。先看敌群轮廓、前排接触点和防线状态，再放大检查材质。

## 日光公路

[首章定调图](DaylightBattleReference.png)用于核对画面比例与角色设计。运行时不加载整张定调图。第一章引用 Assets/Resources/DefenseArena/Daylight/Road.png，角色、护栏、界面和受击反馈分开渲染，保留动态落叶与独立的地面阴影。

- 使用明亮的蓝紫灰公路、象牙白护栏、橙色节点和靛蓝描边。角色轮廓清楚，暗色只刻画关节、背光和接触面。不能用压暗整屏来换取对比度。
- 甲虫、野猪、紫猫沿用暖黄眼睛、短牙和深色脚爪。Trio.png 采用 2172 × 724 源画布。修改布局后同步更新 DaySpriteRect 中以左下角为原点的取样区域。材质直接保留手绘颜色，无需再次套用旧色阶。
- 三种基础单位按前进距离驱动脚步。甲虫和紫猫共用规则网格。野猪使用独立的分层网格，躯干、头部、鬃毛，以及四肢各三段分别做刚性变换，脸部和獠牙保持形状。检查停步、低速、受击和贴墙状态。
- Barrier.png 单独使用原墙体的世界边界和动画锚点。波次轨道按关卡波数绘制，暂停区域与拖动区域分开。
- 旧角色和其余章节继续使用下列兼容着色规则，直到各自原画完成替换。

## 野猪动作

- DefensePrototype.BoarRig.cs 使用原画像素坐标建立部件，HordeMotion.shader 的 BOAR_RIG 分支负责局部旋转和平移。替换图集时同时核对源画布、轮廓采样行、颜色采样点与材质取样范围。
- 支撑相按移动距离反向移动蹄子，摆动相屈肘收腿。撞击点对应 MotionAction 等于 2，回弹沿用同一次战斗事件。检查慢放中的眼距、鼻尖与墙沿接触、前后腿遮挡，以及对象池复用后的网格。
- 仅普通野猪使用此网格，变体走各自的原有动作。

## 画面层次

- 地表采用冷灰中间调。保留各章原有地形色，让可行区域比边沿亮，装饰灯和天气细节不要抢过敌人。
- 单位以左上方暖光、章节环境色和接地阴影建立共同光感。2D 素材采用显示空间着色，图集按整张图分布的角色使用固定入射强度，避免换帧闪光。
- 怪物使用共同的墨色轮廓、石墨关节和暖骨质亮面。保留背甲与四肢的种类色，降低碎纹理对比。壳、关节和骨质由原画亮度和色度估算，检查浅色皮肤与白色眼睛是否被误分。
- 普通受击以短暂暖色冲击和灰褐碎屑为主。冰霜与电击保留独立元素色，不给普通命中添加蓝色电光。
- 战斗底栏用深蓝灰分区。暖金表示波次与时间，青绿表示防线，珊瑚红表示危急。数值和文字与颜色一起传递状态。

## 修改入口

| 对象 | 文件与方法 |
| --- | --- |
| 章节色与底栏色 | Assets/Scripts/DefensePrototype.ChapterArt.cs 中的 FieldSkies 和 Field 开头的色值 |
| 环境光与金属 | Assets/Resources/DefenseArena/FrontierField.cginc |
| 地面与防线 | Assets/Resources/DefenseArena/FrontierGround.shader |
| 怪物配色与材质 | Assets/Resources/OrganicCombat/CreaturePalette.json 和 DefenseArena/BattlePalette.cginc |
| 命中色 | DefensePrototype.Contacts.cs、DefensePrototype.CombatEffects.cs |
| 战斗底栏 | DefensePrototype.Presentation.cs 的 DrawHud |

## 验收

运行 python Tools/creature_palette_sheet.py 检查色表映射。使用同一队形和出怪种子录制常态、受击、抵墙与密集敌群。换背景时保留相同单位，检查六章最浅和最暗位置。独立验证暂停、低血、长提示、首领和元素叠加。编辑器录像只能验证对应场景的观感，移动设备帧率和安全区需另测。
