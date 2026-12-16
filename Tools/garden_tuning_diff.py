"""Compare matching full campaign saves. Never count repeated losses as extra stages."""
from pathlib import Path
import csv
from statistics import mean
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.font_manager import FontProperties

out=Path("Docs/MiniatureGarden/Balance")
def read(folder):
    with (folder/"Ledger.csv").open(encoding="utf-8-sig") as f:
        rows=[x for x in csv.DictReader(f) if x["seed"] in ("0","1")]
    first=[r for r in rows if r["attempt"]=="1"]
    assert len({(r["route"],r["seed"],r["stage"]) for r in first})==len(first)==120
    assert sum(int(r["won"]) for r in rows)==120
    return rows,first

sets=[read(out/"Pass1"),read(out)]
font=FontProperties(fname="C:/Windows/Fonts/msyh.ttc")
bold=FontProperties(fname="C:/Windows/Fonts/msyhbd.ttc")
colors=["#9b7755","#03756d"]
bg="#fffaf0"
ink="#17423b"
fig,axes=plt.subplots(2,1,figsize=(11,6.3))
fig.subplots_adjust(top=.793,left=.075,right=.96,bottom=.135,hspace=.48)
fig.patch.set_facecolor(bg)
fig.text(.05,.91,"守村节奏   /   两轮实测对比",fontsize=20,color=ink,fontproperties=bold)
fig.text(.05,.85,"每关都回村培养米洛，取两份新档首次挑战的平均值。浅黄色标出每章最后一关。",fontsize=11,color=ink,fontproperties=font)
for v,(rows,first) in enumerate(sets):
    fig.text(.72+.122*v,.916,["━  第一轮","━  第二轮"][v],fontproperties=bold,color=colors[v],fontsize=12)
    for route in ("0","1"):
        r=[x for x in first if x["route"]==route]
        final=[x for x in rows if x["route"]==route and x["stage"]=="30" and x["won"]=="1"]
        late=[float(x["seconds"]) for x in r if int(x["stage"])>20]
        print(v,route,"losses",[(x["seed"],x["stage"]) for x in rows if x["route"]==route and x["won"]=="0"],
            "late",round(mean(late),1),"max",max(late),"full",sum(int(x["hp"])==100+15*bool(int(x["crew"])&8) for x in r),
            "leaves",[x["leavesAfter"] for x in final],"mins",round(sum(float(x["seconds"]) for x in rows if x["route"]==route)/120,1))
    for ax,(field,title) in zip(axes,[("seconds","战斗时长（秒）"),("hp","结束时防线耐久")]):
        stages=range(1,31)
        data=[mean(float(x[field]) for x in r if int(x["stage"])==s) for s in stages]
        ax.plot(stages,data,color=colors[v],lw=2,marker="so"[v],ms=4)
        if v:continue
        ax.set_facecolor(bg)
        ax.set_xlim(.5,30.5)
        ax.set_ylim(bottom=0,top=300 if field=="seconds" else 125)
        ax.set_xticks([1,5,10,15,20,25,30])
        ax.set_title(title,fontproperties=bold,fontsize=12,color=ink,loc="left")
        ax.grid(axis="y",color="#e4dfd2")
        for x in range(5,31,5):ax.axvspan(x-.42,x+.42,color="#f8ebce",zorder=-2)
        for spine in ax.spines.values(): spine.set_visible(False)
        ax.tick_params(colors=ink,length=0,pad=5)
fig.text(.075,.04,"横轴为关卡。耐久包含伙伴治疗，失败计零。自动选卡，未计剧情、菜单和思考时间。",fontproperties=font,fontsize=10,color=ink)
fig.savefig(out/"Pacing.png",dpi=150)

root=Path("Library/GardenBalance")
with (out/"Ledger.csv").open(encoding="utf-8-sig") as data:
    all_rows=list(csv.DictReader(data))
for route in ("0","1"):
    rows=[r for r in all_rows if r["route"]==route]
    first=[r for r in rows if r["attempt"]=="1"]
    assert len(first)==120 and sum(int(x["won"]) for x in rows)==120
    print("route",route,"losses",[x["stage"] for x in rows if x["won"]=="0"],
          "retries",max(int(x["attempt"]) for x in rows),
          "full",sum(int(x["hp"])==100+15*bool(int(x["crew"])&8) for x in first),
          "late seconds",round(mean(float(x["seconds"]) for x in first if int(x["stage"])>20),1),
          "total minutes",round(sum(float(x["seconds"]) for x in rows)/240,1))
    for stage in ("23","25","30"):
        print(stage,[(x["hp"],len(x["build"]),x["seconds"]) for x in first if x["stage"]==stage])

jobs=[line.split(",") for line in (root/"jobs.txt").read_text().splitlines() if line.startswith("0,")]
results=(root/"results.csv").read_text().splitlines()
assert results[-1]=="Done"
tests=list(csv.DictReader(results[:-1]))
assert len(tests)==len(jobs)==24
for job,row in zip(jobs,tests):
    assert job[:4]==[row[k] for k in ("legacy","stage","seed","growth")]
    row["hz"]=job[4]
assert all((a["hz"],b["hz"])==("30","60") and a["stage"]==b["stage"] and a["seed"]==b["seed"] for a,b in zip(tests[::2],tests[1::2]))
print("same outcome",sum(a["won"]==b["won"] for a,b in zip(tests[::2],tests[1::2])),"/12")
with (out/"StepCheck.csv").open("w",encoding="utf-8-sig",newline="") as f:
    writer=csv.DictWriter(f,fieldnames=list(tests[0]))
    writer.writeheader()
    writer.writerows(tests)
