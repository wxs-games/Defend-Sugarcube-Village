# 微缩花园声音

在仓库根目录运行 `python Tools/garden_sound.py` 生成原创配乐和拟音。需要 numpy、scipy、soundfile 和 ffmpeg。使用固定随机种子，无外部采样。旧版音乐、界面音效和授权说明在 Previous 下，不参与游戏打包。

- [村庄](Village.mp3) 36 秒，六拍分组，拨弦、木琴和气声旋律。保留居民工作声和故事声。
- [守村](Watch.mp3) 32 秒，120 BPM，16 小节。试听在 12 秒加入低弦和鼓组，在 25 秒淡出。游戏里按防线判定，30% 及以下进入，恢复至 40% 退出。两轨长度均为 1024000 个 32 kHz 采样，同时起播，3 秒改变音量。
- [短音效](Cues.mp3) 依次为点击、返回、选择、确认、投掷与命中、小虫散开、脚步、虫鸣、来袭、撞栏、断裂、修补、胜利、失败。试听单独调整响度。
- 花园普通攻击只在实际命中时触发果壳声，轮换三种音色。旧试用模式保留原战斗声。原有花园技能及村民动作音效保持不变。

运行 `python Tools/garden_sound_preview.py samples` 重建三条试听。Unity 隔离手测档村庄首页执行 Tools/MiniGarden/Record garden sound，等待 D:/GardenStride-DOUYIN/GardenSound/checks.txt 末行 Done，运行 `python Tools/garden_sound_preview.py` 导出[实测视频](Garden-Sound.mp4)。0 至 5 秒为村庄，第 5 秒进入战斗，第 10 秒防线调至 26%，第 15.5 秒恢复到 80%。查看 [Checks.txt](Checks.txt) 确认是否采集到 Unity 原混音。
