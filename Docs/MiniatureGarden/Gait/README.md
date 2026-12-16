# 六章怪物的步态与比例

[瓢虫新旧半速对照](Lady.mp4) · [六章带声实录](Leaders.mp4) · [Unity 检查](Checks.txt) · [图集检查](Tiles.csv)

- `Tools/garden_stride.py` 先采样完整步态，按每条腿的最大跨度确定两段长度，再用脚尖目标与屈膝方向解算膝关节。渲染时逐段断言误差小于 0.0001 模型单位。
- `Tools/trail_render.py` 复用上述算法。巨人的肩肘、肘腕各按周期平均长度固定，保留每个动作的方向。
- `DefensePrototype.GardenStride.cs` 在旋转节点之前抵消旧父物体的宽高差。受击保留位移和闪色，移除横拉与纵压。按位移取帧，阻塞时停步，抑制左右避让引起的急摆。地形透视和窄路依然等比缩放。
- 运行 `python Tools/garden_gait_check.py` 检查 38 张图集。边距以不透明度至少 128 的像素为准。不同帧的哈希不能证明动作自然，仍需看实录。
- 现有 Unity 在隔离预览档的村庄执行 `Tools/MiniGarden/Record finales`。沿用[原录像条件](../Finales/README.md)，各章提前刷首领和护卫，连续录制各 6 秒。每帧检查在场怪物世界矩阵的两轴长度差、归一化点积绝对值均不超过 0.001，同时检查道路边界。
- `Library/GaitFilm/checks.txt` 末尾出现 Done 后依次运行 `python Tools/garden_finale_film.py` 和 `pwsh -File Tools/garden_gait_compare.ps1`。后者使用原录像和本次录像前六秒，左右等比例裁切并以半速播放，无插值、无音轨。
