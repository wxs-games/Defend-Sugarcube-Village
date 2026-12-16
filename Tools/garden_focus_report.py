"""Read the isolated editor focus audit and check matched starts and player builds."""
import csv
from pathlib import Path
from statistics import mean
from collections import Counter
from shutil import copyfile
import sys

base=Path(sys.argv[1]) if len(sys.argv)>1 else Path("Library/GardenBalance")
out=Path("Docs/MiniatureGarden/Balance")
stages=(7,10,15,20,23,25,27,30)
modes={4:"本波优选",5:"落果连击",6:"蜂群追猎",7:"荆棘防线"}
lines=(base/"results.csv").read_text().splitlines()
assert lines[-1]=="Done"
rows=list(csv.DictReader(lines[:-1]))
jobs=(base/"jobs.txt").read_text().splitlines()
if jobs[0]=="trial":jobs=jobs[1:]
assert len(rows)==len(jobs)==128
keys=set()
for job,r in zip(jobs,rows):
    assert job.split(",")[:4]==[r[k] for k in ("legacy","stage","seed","growth")]
    mode=int(r["legacy"])
    key=(int(r["stage"]),int(r["seed"]),mode)
    assert key not in keys and key[0] in stages and key[1] in range(4) and mode in modes
    keys.add(key)
    assert int(r["growth"])==1 and len(r["build"])==int(r["cards"])
    build=r["build"]
    assert max(Counter(build).values())<=5
    assert len(build)>=4 and int(build[3]) in (0,1,2)
    if mode>4:assert int(build[3])==mode-5
    r["focus"]=modes[int(build[3])+5]
    r["policy"]=modes[mode]
def sample(stage=0,mode=0):
    return [r for r in rows if (not stage or int(r["stage"])==stage) and (not mode or int(r["legacy"])==mode)]
for stage in stages:
    for seed in range(4):
        group=[r for r in sample(stage) if int(r["seed"])==seed]
        assert len({(r["build"][:3],r["rank"],r["gear"],r["crew"]) for r in group})==1
def summary(group):
    return f"{sum(int(r['won']) for r in group)}/{len(group)} · {mean(float(r['hp']) for r in group):.1f}"
report=["# 第四次选卡 · 专精实测","","第三关起的第四次选卡提供三个固定的专精，选择后对应技能提升一级，四级强化。下局清空，重试波次恢复到波次开始时的专精和技能等级。","","- 落果连击额外瞄准附近敌人最多的目标，四级换为巨果。","- 蜂群追猎从两侧派出两只追击蜂攻击当前生命值最高的可见敌人，四级增加到四只。","- 荆棘防线延迟补上一排花刺，四级延伸到前线两侧。","","## 固定开局对照","","每格为通关数 / 场次和结算防线平均耐久，失败计零。每关四个种子，每组固定前三次选择、初始培养、队友和抽牌随机源。第四次分别跟随优选或指定三种专精，之后各自按优选继续。满级技能会退出候选池。优选是三种专精之一，并非独立的第四种打法。","","|关卡|本波优选|落果连击|蜂群追猎|荆棘防线|","|---|---:|---:|---:|---:|"]
for stage in (*stages,0):
    report.append("|"+str(stage or "合计")+"|"+"|".join(summary(sample(stage,m)) for m in modes)+"|")
report.extend(["","## 成型情况","","|路线|专精达到四级|凑齐三组基础联动|平均战斗秒数（含失败）|","|---|---:|---:|---:|"])
for mode,title in modes.items():
    data=sample(mode=mode)
    builds=[r["build"] for r in data]
    tier=sum(x.count(x[3])>=4 for x in builds)
    links=sum(all(x.count(str(i))>=n for i,n in enumerate([2,2,1,2,1])) for x in builds)
    report.append(f"|{title}|{tier}/32|{links}/32|{mean(float(x['seconds']) for x in data):.1f}|")
report.extend(["","[逐局记录](Focus.csv) · [编辑器任务](FocusJobs.txt)","","技能串 0～4 为橡果、蜂群、荆棘、露珠、旋风。使用 Jobs 文件覆写 Library/GardenBalance/jobs.txt，进入隔离手测档并执行 Tools/MiniGarden/Audit balance，等待 results.csv 末行 Done，再运行 python Tools/garden_focus_report.py。模式 4 为优选，5～7 仅指定专精。每步 1/30 秒，不计选卡等待。结果不代表手机帧率或真人胜率。"])
(out/"FocusJobs.txt").write_text(chr(10).join(jobs)+chr(10),encoding="utf8")
baseline=list(csv.DictReader((out/"FocusInitial.csv").read_text(encoding="utf-8-sig").splitlines()))
assert len(baseline)==len(rows)
for a,b in zip(baseline,rows):
    assert all(a[k]==b[k] for k in ["stage","seed","rank","gear","crew","legacy"])
    assert a["build"][:4]==b["build"][:4]
report.extend(["","## 调整前后","","每个单元格依次为首次通过场次和结算平均耐久。同组前四次选择保持一致。","","|路线|初版|本版|初版平均秒数|本版平均秒数|","|---|---|---|---:|---:|"])
for mode,title in modes.items():
    prev=[x for x in baseline if int(x["legacy"])==mode]
    now=sample(mode=mode)
    def secs(data):return mean(float(x["seconds"]) for x in data)
    report.append(f"|{title}|{summary(prev)}|{summary(now)}|{secs(prev):.1f}|{secs(now):.1f}|")
report.extend(["","[初版记录](FocusInitial.csv) · [专精选择](FocusFull.png) · [后续选卡](FocusFollow.png)"])
with (out/"Focus.csv").open("w",encoding="utf-8-sig",newline="") as f:
    w=csv.DictWriter(f,fieldnames=list(rows[0]))
    w.writeheader()
    w.writerows(rows)
(out/"Focus.md").write_text(chr(10).join(report),encoding="utf8")
print(chr(10).join(report[13:-3]))

import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.font_manager import FontProperties
font=FontProperties(fname="C:/Windows/Fonts/msyh.ttc")
bold=FontProperties(fname="C:/Windows/Fonts/msyhbd.ttc")
fig,axes=plt.subplots(1,2,figsize=(11,5.3))
bg='#fffbf1'
ink='#163d37'
colors=['#b85327','#137a78','#704184']
fig.patch.set_facecolor(bg)
fig.subplots_adjust(top=.74,left=.08,bottom=.16,right=.97,wspace=.2)
fig.text(.048,.895,"三条专精路线  /  守住防线与清场速度",color=ink,fontproperties=bold,fontsize=19)
fig.text(.05,.822,"培养后，每关使用四个相同的随机种子。各路线前三次选卡相同，第四次选定专精。",color=ink,fontproperties=font,fontsize=11)
for m in (5,6,7):
    fig.text(.665+.104*(m-5),.9,'━ '+modes[m],color=colors[m-5],fontproperties=bold,fontsize=11)
for ax,field,title in zip(axes,['hp','seconds'],['结束时防线耐久  ·  高为好','战斗时长（秒）  ·  短为快']):
    ax.set_facecolor(bg)
    ax.set_title(title,loc='left',fontproperties=bold,color=ink,fontsize=12,pad=12)
    ax.grid(axis='x',color='#e9e0ce',lw=.7)
    ax.set_yticks(range(len(stages)),[f'{x:02d}' for x in stages])
    ax.invert_yaxis()
    for spine in ax.spines.values():spine.set_visible(False)
    ax.tick_params(length=0,pad=5,colors=ink)
    for m in (5,6,7):
        vals=[mean(float(r[field]) for r in sample(stage,m)) for stage in stages]
        ax.barh([j+(m-6)*.23 for j in range(len(stages))],vals,height=.19,color=colors[m-5],zorder=3)
    ax.set_xlim(0,120 if field=='hp' else 250)
fig.text(.05,.046,'左侧数字为关卡号。柱长为四场均值，结算耐久包含治疗。自动选卡，不计思考时间。',fontproperties=font,fontsize=10,color=ink)
fig.savefig(out/'FocusComparison.png',dpi=145)
