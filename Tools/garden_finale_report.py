"""Read complete or blocked editor runs and validate progression."""
import csv,statistics as st,shutil
from pathlib import Path
src=Path('Library/GardenBalance')
out=Path('Docs/MiniatureGarden/Finales')
out.mkdir(exist_ok=True,parents=True)
assert (src/'results.csv').read_text().strip().endswith('Done')
before=list(csv.DictReader(open('Docs/MiniatureGarden/Crew/Campaign.csv',encoding='utf-8-sig')))
now=[]
logs=['# 六章首领测试','','[技能录像](Leaders.mp4) · [实战记录](Checks.txt) · [闯关明细](Routes.csv)','','4 组种子各建两份零资源档，默认阵容，随机选卡，无广告、复活和生产收益。自动战斗每秒 30 步。每关最多尝试 4 次。对照组为之前的伙伴独立攻击版。地图、视角和攻击也有变化，不能将差异只归因于首领。','','|种子|培养时机|通关数|失利关号（含重试）|模拟分钟|','|---|---|---:|---|---:|']
labels=['卡关再培养','每关培养']
for seed in range(4):
    for route in range(2):
        lines=(src/f'route-{seed}-{route}.csv').read_text().splitlines()
        assert lines[-1] in ('Done','Blocked')
        data=list(csv.DictReader(lines[:-1]))
        wins=[int(r['stage']) for r in data if r['won']=='1']
        assert wins==list(range(1,len(wins)+1)) and (len(wins)==30)==(lines[-1]=='Done')
        for i,r in enumerate(data):
            assert int(r['sugarBefore'])+int(r['reward'])+int(r['claimed'])-int(r['spent'])==int(r['sugarAfter'])
            if i:
                for a,b in [('rankAfter','rank'),('leavesAfter','leavesBefore'),('gearAfter','gear'),('sugarAfter','sugarBefore')]:
                    assert data[i-1][a]==r[b]
            now.append(dict(seed=str(seed),route=str(route),**r))
        lost='、'.join(r['stage'] for r in data if r['won']=='0') or '无'
        logs.append(f"|{seed}|{labels[route]}|{len(wins)}|{lost}|{sum(float(r['seconds']) for r in data)/60:.1f}|")
with (out/'Routes.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fieldnames=now[0].keys());w.writeheader();w.writerows(now)
logs+=['','|版本|路线|首次过关|章末首次剩余耐久均值（5 / 10 / 15 / 20 / 25 / 30）|','|---|---|---:|---|']
for label,data in [('旧版',before),('新版',now)]:
    for j in range(2):
        rows=[r for r in data if int(r['route'])==j and r['attempt']=='1']
        means=[]
        for n in range(5,31,5):
            hp=[float(r['hp']) for r in rows if int(r['stage'])==n]
            means.append(str(round(st.mean(hp),1)) if hp else '未到达')
        logs.append(f"|{label}|{labels[j]}|{sum(r['won']=='1' for r in rows)}/{len(rows)}|{' / '.join(means)}|")
logs+=['',f'本次共 {len(now)} 场。每次失利按剩余耐久 0 计算。样本量有限，不代表真人玩家通关率。']
print('\n'.join(logs))
(out/'Results.md').write_text('\n'.join(logs)+'\n',encoding='utf8')
shutil.copyfile(src/'jobs.txt',out/'Jobs.txt')
