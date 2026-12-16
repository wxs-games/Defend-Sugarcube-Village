# 六章视角与首领

[Unity 实录](Leaders.mp4) · [录像检查](Checks.txt) · [连续闯关](Results.md) · [逐场数据](Routes.csv)

第 5、10、15、20、25、30 关各 6 秒。录像用隔离档，米洛 4 级、装备 +1，单人出战。编辑器提前生成首领和两只护卫，延后常规刷怪与选卡。技能、索敌、受击和音效均在 Unity 内运行。录像没有演示第 30 关的第二次出招。

|时间|章节|战斗机制|应对|
|---|---|---|---|
|00:00|村口花园|瓢虫先减速，再向防线冲锋|减速与控制能争取输出时间|
|00:06|雨后窗台|露珠蟹从左右各召来一只快速护卫|优先清理两侧|
|00:12|蓝莓冰盘|冰角兽对防线连落三次碎冰，每次 2 点|布朗的壁垒可吸收伤害|
|00:18|饼干烤盘|糖霜巨人获得相当于最大生命 7.3% 的护盾|2.45 秒内击破可触发 1.6 秒易伤，伤害提高 32%|
|00:24|荷塘竹桥|苔树巨兽吸收附近普通随从的生命，每次最多回复自身上限的 4.5%|清掉护卫可断掉回复|
|00:30|糖果盒|糖冠巨人先投两块方糖，每块 3.25 点，再与冲锋轮换|防护和控制交替应对|

六章沿用 36° 角色视角、纵深步幅及投影碰撞。复用原有瓢虫和苔树巨兽。四个新造型基于现有三维骨架，独立渲染 24 帧步态。技能特效与声音复用现有图集和音库。首领的机制由 GardenFinale 驱动。GardenBalance.json 的 boss 是章节变体倍率之前的数值。

## 复测

在项目根目录执行以下命令可重建新图集。

~~~powershell
& E:/software/Blender/blender.exe -b --factory-startup -t 6 --python-exit-code 1 -P Tools/trail_render.py -- finales
python Tools/garden_finales.py
~~~

在隔离手测档的村庄，使用 1080 × 2340 Game 视图和 48 kHz 立体声，执行 Tools/MiniGarden/Record finales。Library/FinaleFilm/checks.txt 出现 Done 后执行 python Tools/garden_finale_film.py。

另在隔离手测档执行 Tools/MiniGarden/Audit balance，任务表使用本目录的 Jobs.txt，放在 Library/GardenBalance/jobs.txt。等待 results.csv 完成后执行 python Tools/garden_finale_report.py。基准数据保留在 Crew/Campaign.csv。
