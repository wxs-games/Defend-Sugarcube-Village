# 第一章视角样板

[对比录像](Compare.mp4) · [新视角原声竖屏](Chapter1.mp4) · [验证记录](Checks.txt)

第 5 关的两轮编辑器对照，各 15 秒。左右使用相同出怪表和随机种子，固定杜克、布朗出战，普通刷怪和选卡计时延后。运行实际索敌、移动、技能和伤害。道路边界变化会让敌人改道，两边的攻击结果可以不同。对照版只保留右侧新视角的原声。

## 表现

- 第一章使用 36° 俯角的米洛和七名伙伴，和原本的四套基础昆虫匹配。伙伴绘制高度从 84 调至 101。防线位置、镜头可见范围及主角大小保持不变。
- Unity 保留正交相机。LivingPlate 在不改变画面外缘的条件下将道路远端向中心收窄，先还原画布坐标再读取风场和磨损。GardenTerrain 用相同映射投影障碍轮廓。普通虫的远近系数为 0.94 到 1.09，过窄的路段另外限幅。行进步长和轮廓避让采用同一比例，伤害判定及敌群间距仍使用游戏原有尺寸。
- 其他章节、出征名单和村庄保留原图集。保留对比资源会增加当前包体，视觉定稿后再合并通用图集。

## 重建

使用项目既有的 Blender 5.1 和 Python 环境，七名伙伴的动作母版在 Crew/Rigs。新增资源统一以 Depth 开头。角色脚底和手掌轨迹需与同批图集一起导入。

~~~powershell
$blender='E:/software/Blender/blender.exe'
foreach ($take in 'throw','turns','idle') {
    & $blender -b --factory-startup --disable-autoexec Docs/MiniatureGarden/Atelier/Scout-Ranger/Scout.blend -t 6 --python-exit-code 1 -P Tools/atelier_throw.py -- $take depth
    if ($LASTEXITCODE) { throw $take }
}
python Tools/milo_field_pack.py depth
foreach ($role in 'Duke','Lily','Bram','Pip','Kit','Fern','Hazel') {
    & $blender -b -t 5 --python-exit-code 1 -P Tools/garden_depth.py -- $role
    if ($LASTEXITCODE) { throw $role }
    python Tools/garden_depth.py -- pack $role
}
~~~

伙伴渲染复用 Library/Depth 下已有帧。重新调整相机后使用空的缓存目录。录制使用 1080 × 2340、48 kHz 立体声，在隔离手测档村庄执行 Tools/MiniGarden/Record depth，等待 Library/DepthBattle/checks.txt 最后一行出现 Done，再执行 python Tools/garden_depth_film.py。
