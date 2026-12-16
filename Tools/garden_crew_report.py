"""Validate staged editor test ledgers and compare matched campaign starts."""
from pathlib import Path
import csv, sys
from statistics import mean
out=Path('Docs/MiniatureGarden/Crew')
out.mkdir(exist_ok=True,parents=True)
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path('Library/GardenBalance')
assert (src/'results.csv').read_text().splitlines()[-1]=='Done'
prev=list(csv.DictReader((out.parent/'Balance'/'FocusRoutes.csv').read_text(encoding='utf-8-sig').splitlines()))
now=[]
seeds=sorted({int(x.split(",")[2]) for x in (src/"jobs.txt").read_text().splitlines() if x.startswith("2,30,")})
assert seeds[:2]==[0,1]
for seed in seeds:
    for policy in (0,1):
        raw=(src/f'route-{seed}-{policy}.csv').read_text().splitlines()
        assert raw[-1]=='Done'
        rows=list(csv.DictReader(raw[:-1]))
        assert [int(r['stage']) for r in rows if r['won']=='1']==list(range(1,31))
        for j,r in enumerate(rows):
            assert int(r['sugarBefore'])+int(r['reward'])+int(r['claimed'])-int(r['spent'])==int(r['sugarAfter'])
            if j:
                for old,new in [('rankAfter','rank'),('leavesAfter','leavesBefore'),('gearAfter','gear'),('sugarAfter','sugarBefore')]:
                    assert rows[j-1][old]==r[new]
            now.append(dict(seed=str(seed),route=str(policy),**r))
with (out/'Campaign.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(now[0]))
    writer.writeheader()
    writer.writerows(now)
lines=['# 伙伴进攻 · 连续闯关检查','','两组种子，各两份零资源新档，随机选卡、默认阵容。每秒 30 步，未使用广告、复活或生产收益。用时包含重试。第 1 关固定米洛独自守村，伙伴随村庄建设加入。','','|版本|培养路线|首次通过|失利关号（含重试）|满耐久结算|平均总分钟|','|---|---|---|---|---:|---:|']
for name,allrows in [('原专精版',prev),('独立攻击版',[r for r in now if int(r['seed'])<2])]:
    for k,label in enumerate(['卡关再培养','每关培养']):
        r=[x for x in allrows if x['route']==str(k)]
        fresh=[x for x in r if x['attempt']=='1']
        assert len(fresh)==60
        full=sum(int(x['hp'])==100+15*bool(int(x['crew'])&8) for x in fresh)
        lost='、'.join(x['stage'] for x in r if x['won']=='0') or '无'
        lines.append(f"|{name}|{label}|{sum(int(x['won']) for x in fresh)}/60|{lost}|{full}/60|{sum(float(x['seconds']) for x in r)/120:.1f}|")
lines+=["","上表按相同的 0、1 两组种子对照。下表列出新版本全部新档。","","|种子|路线|失败关号|通关分钟|剩余方糖 / 绿叶|","|---|---|---|---:|---:|"]
for seed in seeds:
    for mode,title in enumerate(["卡关再培养","每关培养"]):
        r=[x for x in now if x["seed"]==str(seed) and x["route"]==str(mode)]
        lost="、".join(x["stage"] for x in r if x["won"]=="0") or "无"
        lines.append(f"|{seed}|{title}|{lost}|{sum(float(x['seconds']) for x in r)/60:.1f}|{r[-1]['sugarAfter']} / {r[-1]['leavesAfter']}|")
print(chr(10).join(lines[-len(seeds)*2:]))
(out/"CrewJobs.txt").write_text("".join(f"2,30,{s},{r}"+chr(10) for s in seeds for r in range(2)))
lines.extend(['','[逐局记录](Campaign.csv) · [原专精版](../Balance/FocusRoutes.csv)','','样本只说明本次模拟开局。默认阵容通常优先杜克、布朗、莉芙和皮普。其他组合见录像。','',
'复测时使用 CrewJobs.txt 作为 Library/GardenBalance/jobs.txt，在隔离手测档的村庄首页运行 Tools/MiniGarden/Audit balance。完成后运行 python Tools/garden_crew_report.py。'])
(out/'Campaign.md').write_text(chr(10).join(lines),encoding='utf8')
print(len(now),chr(10).join(lines[6:10]))

