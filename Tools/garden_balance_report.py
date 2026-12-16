"""Publish the measured curves, including incomplete wins and sample sizes."""
import csv,json,statistics as stats
from pathlib import Path
root=Path('Library/GardenBalance')
dst=Path('Docs/MiniatureGarden/Balance')
dst.mkdir(parents=True,exist_ok=True)
def read(key):
    file=root/(key+'.csv')
    rows=list(csv.DictReader(file.read_text(encoding='utf-8-sig').splitlines()))
    assert rows[-1]['legacy']=='Done'
    return rows[:-1]
curve=json.loads(Path('Assets/Resources/MiniGarden/GardenBalance.json').read_text(encoding='utf-8-sig'))
assert len(curve['stages'])==30 and len(curve['power'])==6 and sorted(set(curve['picks']))==curve['picks']
old=[r for r in read('first') if r['legacy']=='1']
new=[]
for key in ('early','lateTrial','finales'):
    source=json.loads((root/(key+'.json')).read_text(encoding='utf-8-sig'))
    for row in read(key):
        i=int(row['stage'])-1
        if key=='lateTrial' and (i+1)%5==0:continue
        assert row['legacy']=='0' and float(row['seconds'])<500 and float(row['first'])>0
        assert source['stages'][i]==curve['stages'][i]
        assert all(curve[k]==source[k] for k in ('radius','power','picks','pause'))
        new.append(row)
new.sort(key=lambda r:tuple(int(r[k]) for k in ['stage','growth','seed']))
assert len({(r['stage'],r['seed'],r['growth']) for r in new})==len(new)
with (dst/'Runs.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(old[0]))
    writer.writeheader()
    writer.writerows(old+new)
def rowtext(rows):
    if not rows:return '—'
    wins=sum(int(r['won']) for r in rows)
    return f"{wins}/{len(rows)} · {stats.median(float(r['hp']) for r in rows):.0f}"
def median(rows,k):
    return stats.median(float(r[k]) for r in rows)
text=f"""# 微缩花园 · 守村平衡测试

[第二轮调优说明](Pacing.md) · [两轮对比](Pacing.png) · [连续闯关复测](Routes.md) · [培养路线对比图](Routes.png) · [连续闯关逐局记录](Ledger.csv)

## 第一轮独立关卡测试（历史记录）

Unity 编辑器中的正式战斗逻辑，每步 1/30 秒。共 {len(old)} 场旧参数对照、{len(new)} 场新参数测试。[原始记录](Runs.csv)

各关独立准备进度，无广告、无礼包、无挂机产出、无复活。直接挑战保留系统默认伙伴，不主动建设。回村培养按此前全部首通奖励重新分配，建造已开放建筑，优先升米洛一级和强化一次装备，剩余资源优先继续升级米洛。队伍自动补位。第一关无培养差异。两条路线均从实际三张卡里随机挑选。结果只说明这组样本，不代表玩家真实胜率。

两条路线各列为通关场数 / 样本数及结束防线中位数，失败计零。用时、首选和构筑次数取培养路线中位数，第一关取直接挑战。自动选择不计思考时间。后续关卡时长包含失败局。

|关卡|直接挑战|回村培养|战斗秒数|首次选卡秒数|构筑次数|
|---|---|---|---:|---:|---:|
"""
for i in range(1,31):
    a,b=([r for r in new if int(r['stage'])==i and int(r['growth'])==g] for g in (0,1))
    d=b or a
    text+=f"|{i}|{rowtext(a)}|{rowtext(b)}|{median(d,'seconds'):.0f}|{median(d,'first'):.1f}|{median(d,'cards'):.0f}|\n"
text+="""
## 复现

在手测档村庄首页，写入 Library/GardenBalance/jobs.txt，每行依次是旧参数标志、关卡号、随机种子、培养标志，使用英文逗号分隔。执行 Tools/MiniGarden/Audit balance，等 results.csv 末行出现 Done。测试只写编辑器手测档的内存副本。每次运行覆盖 results.csv，修改曲线前需保存本轮 CSV 和对应 JSON。

第一轮曲线存于 [Pass1](Pass1/GardenBalance.json)。正式配置为 Assets/Resources/MiniGarden/GardenBalance.json。health 乘到原关卡及波次生命系数，boss 为首领变体加成前的生命值。power 按橡果轰炸、蜂群、荆棘、露珠、旋风、普通投掷排列。picks 按本局累计击倒计算。调整普通攻击与范围技时应同时看持续伤害、出卡速度及首领存活时间。

本表按单关独立测试。连续消费见上方复测记录。样本未覆盖装备改为攻速、挑选最佳技能、广告和真机帧率。第 8 关起若无直接挑战数据，表中用横线标记。"""
extra=read("rate60")
def key(r): return (r["stage"],r["seed"],r["growth"])
main={key(r):r for r in new}
matches=sum(main[key(r)]["won"]==r["won"] for r in extra)
with (dst/'Runs60.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(extra[0]))
    writer.writeheader()
    writer.writerows(extra)
text+=f"""

## 频率复核与工坊

另取第 1、3、5、7、10、20、30 关进行 [60 步复测](Runs60.csv)。同一关、培养条件和种子下，胜负一致 {matches}/{len(extra)}，剩余防线和用时有差异。这里的步长用于战斗模拟，不能推算手机性能。

[工坊按钮实测](Workshop.png)。以 40 方糖和 4 绿叶开始，升级米洛一次、强化装备一次，剩余 22 方糖和 3 绿叶。实际成长入口使用原有存档和扣费逻辑。
"""
(dst/'README.md').write_text(text,encoding='utf8')
print(len(new),'new runs')
