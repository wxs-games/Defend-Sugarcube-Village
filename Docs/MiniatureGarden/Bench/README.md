# 村庄入口与 WebGL 检查

[五页对照](Overview.jpg) · [回归记录](checks.txt) · [Unity 资源清单](Resources.csv)

- 原编辑器隔离档回村后运行 Tools/MiniGarden/Check bench，产物在 Library/BenchPreview。测试通过按钮回调进入培养、切换装备、升级、保养，确认从任务引导进入订单后返回任务页。保留原角色和装备存档索引。此项检查不覆盖真人触摸或全流程通关。
- 村庄角色升级和改造沿用米洛的实际战斗索引。其余七名队员可以查看能力、上阵和替换，尚未实现各自的永久养成。保养第二、第三格沿用原来三个槽位的解锁、磨损和计时数据，不代表背包和瞭望镜已有独立战斗增益。分拣页及零件图标尚待美术替换。
- 资源统计来源是 Unity Editor.log 最后一个构建的 Used Assets 表，各行有舍入。仅汇总 Assets/Resources。运行 python Tools/village_resource_audit.py 可刷新清单。第一版压缩前 OrganicCombat、DefenseArena、Outpost 约 131.85、88.54、40.94 MiB。部分资源仍在使用，不能直接把三目录当作可删除体积或手机内存占用。
- DefensePrototype.Awake 调用 PrepareOrganicCombat，启动时直接 LoadAll 的 ColossusSlamVideo、MossMotionVideo、StonekinMotionVideo、GateWardenMotion、EmberFoxMotion 五组在第一版约 85.1 MiB（Unity 报告口径）。后续优先将这些旧分支的加载推迟到真正用到的场景，再测普通关、首领、破门、试验、编辑器预览与 WebGL，确认无缺图后考虑拆分资源。单纯延迟加载不会减小 Resources 构建体积。
- 运行 python Tools/village_build_check.py Build/Douyin-IAA/Export Build/Douyin-20261216-015224 可对照两个导出目录。检查竖屏、WebGL2、分包文件、Brotli 解压、WASM 标记、Unity 数据目录和音频适配器。音频测试以实际音频容器和模拟回调运行，不能替代设备听测。目录大小包括符号文件，不能作为平台首包下载量。
- 用 python Tools/village_snapshot.py D:/UnitySnapshots/DOUYIN 保存项目工作文件，包括未跟踪素材和 Docs。还原时先解压到新目录，并按 Snapshot.sha256 校验。它不包括 Git 历史、Library、Build、录屏缓存和外部工具依赖。

## 2026-12-16 守卫队、培养与抖音本地复测

- 入口见 Assets/Scripts/DefensePrototype.VillageWorkshop.cs。原 Unity 编辑器隔离测试 Tools/MiniGarden/Check bench 通过。见 Docs/MiniatureGarden/Bench/checks.txt 和 Overview.jpg。米洛有永久养成，另七人现有上阵、技能和替换，独立成长尚缺。保养沿用原存档三槽。分拣页和部分图标仍待重做。
- 本地最新项目 Build/Douyin-20261216-021029/tt-minigame，未上传，未配正式广告位。WebGL 五组旧动作贴图限制到 512，OrganicCombat 构建报告 131.85 → 67.64 MiB。导出目录含符号 150.4 → 134.7 MiB，不能当作首包或内存。详见 Docs/MiniatureGarden/Bench/FinalCheck.txt。125 段音频适配器测试通过，未真机听测。
- 抖音工具 iPhone 15 Pro 预览，村庄 → 伙伴 → 返回 → 冒险 → 返回，控制台查询 0 error。人数避开菜单，见 Capsule.png、FinalTeam.png、FinalStage.png、VillageEnd.png。触摸计数接口无返回，以截图和控制台为准。下一步在小米 15 和真机验证，特别留意旧动作贴图降采样、首领关卡与启动内存。
