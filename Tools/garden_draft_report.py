"""Summarise an editor run using matched seeds, equipment and pick streams."""
from pathlib import Path
from statistics import mean
import csv
from collections import Counter
from shutil import copyfile

import sys
base=Path(sys.argv[1]) if len(sys.argv)>1 else Path("Library/GardenBalance")
out=Path("Docs/MiniatureGarden/Balance")
lines=(base/"results.csv").read_text().splitlines()
assert lines[-1]=="Done"
rows=list(csv.DictReader(lines[:-1]))
jobs=(base/"jobs.txt").read_text().splitlines()
assert len(rows)==len(jobs)==108
for job,r in zip(jobs,rows):
    assert job.split(",")[:4]==[r[k] for k in ("legacy","stage","seed","growth")]
    assert all(n<=5 for n in Counter(r["build"]).values())
pairs=list(zip(rows[::2],rows[1::2]))
for a,b in pairs:
    assert a["legacy"]=="3" and b["legacy"]=="4"
    assert all(a[k]==b[k] for k in ("stage","seed","growth","rank","gear","crew"))
(out/"DraftRaw.csv").write_text(chr(10).join(lines[:-1])+chr(10),encoding="utf8")
copyfile(base/"jobs.txt",out/"DraftJobs.txt")
report=["# 三选一实测","", "固定关卡、培养、伙伴和初始随机种子，比较随机选卡与本波优选。候选抽取在测试时单独使用同一随机数序列。技能到满级后退出候选池，后续牌面可能分叉。实战仍然由玩家自行选择。","","|关卡|每组场次|随机通过|优选通过|随机平均耐久|优选平均耐久|","|---|---:|---:|---:|---:|---:|"]
for stage in sorted({int(x["stage"]) for x in rows})+[0]:
    games=[pair for pair in pairs if stage==0 or int(pair[0]["stage"])==stage]
    a,b=zip(*games)
    def wins(g):return sum(int(x["won"]) for x in g)
    def hp(g):return mean(float(x["hp"]) for x in g)
    report.append(f"|{stage or '合计'}|{len(a)}|{wins(a)}|{wins(b)}|{hp(a):.1f}|{hp(b):.1f}|")
win=sum(a["won"]<b["won"] for a,b in pairs)
loss=sum(a["won"]>b["won"] for a,b in pairs)
report.extend(["",f"相同条件下随机失败而优选通过 {win} 组，随机通过而优选失败 {loss} 组。耐久计入回血，失败计零。测试样本不能用来估计真人胜率。","","[原始记录](DraftRaw.csv) 中 legacy 列的 3、4 分别表示随机与优选。使用 [任务清单](DraftJobs.txt) 覆盖本地 Library/GardenBalance/jobs.txt，在隔离手测档执行 Tools/MiniGarden/Audit balance，结束后运行 python Tools/garden_draft_report.py。"])
report.extend(["","## 联动成型情况","","|选卡方式|场次|风眼落果|露雨追击|双排荆棘|全部成型|","|---|---:|---:|---:|---:|---:|"])
for mode in ("3","4"):
    for growth in ("0","1"):
        builds=[Counter(r["build"]) for r in rows if r["legacy"]==mode and r["growth"]==growth]
        formed=[(b["0"]>=2 and b["4"]>=1,b["1"]>=2 and b["3"]>=2,b["2"]>=1 and b["3"]>=1) for b in builds]
        label=("随机" if mode=="3" else "优选")+(" · 有培养" if growth=="1" else " · 无培养")
        report.append("|"+label+"|"+str(len(builds))+"|"+"|".join(str(sum(col)) for col in zip(*formed))+"|"+str(sum(all(row) for row in formed))+"|")
report.extend(["","风眼落果需要橡果 2 级、旋风 1 级。露雨追击需要露珠和蜂群各 2 级。双排荆棘需要露珠和荆棘各 1 级。按本局结束时是否达到等级统计，不等于实际触发次数。","",
"有培养的独立测试从此前首通收益准备进度，不含广告或挂机。无培养的高关卡刻意跳过建筑与成长，仅作压力测试。不同关卡各三组种子，不能据此断言任何一张牌必选。"])
(out/"Draft.md").write_text(chr(10).join(report),encoding="utf8")
print(chr(10).join(report[6:-1]))
for mode in ["3","4"]:
    data=[x for x in rows if x["legacy"]==mode]
    print(mode,[(g,sum(int(x["won"]) for x in data if x["growth"]==g)) for g in ("0","1")])
