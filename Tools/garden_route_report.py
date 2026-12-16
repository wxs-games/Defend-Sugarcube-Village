"""Check carry-over and publish the continuous campaign ledger after the editor menu run."""
import csv
from pathlib import Path
from statistics import mean
root=Path('Library/GardenBalance')
out=Path('Docs/MiniatureGarden/Balance')
out.mkdir(exist_ok=True,parents=True)
lines=['# 米洛连续闯关记录','',
'每条路线独立从零资源开局，使用 Unity 正式出怪与结算逻辑，每秒推进 30 步。每次选卡从实际三个选项中等概率选一个。跳过剧情、菜单等待和广告，不模拟挂机、生产收取或付费。','',
'**卡关再培养**在第一关后建工坊，之后直到失败才领取任务、成就并消费。**每关培养**每次结算后都领取并消费。两者均优先建设已开放设施，再按方糖价格从低到高升级米洛或强化装备，使用默认伙伴和伤害装备。单关累计失败四次停止。','',
'|种子|路线|通关数|失败次数|首次失利关|累计战斗分钟|剩余方糖 / 绿叶|米洛等级 / 装备|',
'|---|---|---:|---:|---:|---:|---:|---:|']
details=[]
ledger=[]
for seed in range(4):
    for route in (0,1):
        file=root/f'route-{seed}-{route}.csv'
        src=file.read_text(encoding='utf-8-sig').replace('\\n','\n').splitlines()
        assert src[-1] in ('Done','Blocked')
        rows=list(csv.DictReader(src[:-1]))
        title=['卡关再培养','每关培养'][route]
        losses=[]
        stage=1
        for j,r in enumerate(rows):
            assert int(r['stage'])==stage and int(r['attempt'])==(1 if not j or rows[j-1]['won']=='1' else int(rows[j-1]['attempt'])+1)
            assert int(r['sugarBefore'])+int(r['reward'])+int(r['claimed'])-int(r['spent'])==int(r['sugarAfter'])
            assert int(r['leavesAfter'])>=0 and int(r['sugarAfter'])>=0
            if j:
                for a,b in [('leavesBefore','leavesAfter'),('sugarBefore','sugarAfter'),('rank','rankAfter'),('gear','gearAfter')]:
                    assert r[a]==rows[j-1][b],(file,j,a,b)
            ledger.append(dict(seed=seed,route=route,**r))
            if int(r['won']):stage+=1
            else:
                losses.append(r['stage'])
                nex=rows[j+1] if j+1<len(rows) else None
                verdict='停止' if not nex else ('通过' if int(nex['won']) else '再次失利')
                details.append(f"|{seed} · {title}|{stage}|{r['attempt']}|{r['sugarBefore']}|{r['reward']}|{r['claimed']}|{r['spent']}|{int(r['rankAfter'])+1} / +{r['gearAfter']}|{verdict}|")
        assert (stage==31 if src[-1]=="Done" else rows[-1]["attempt"]=="4" and rows[-1]["won"]=="0")
        secs=sum(float(r['seconds']) for r in rows)
        lines.append(f"|{seed}|{title}|{stage-1}|{len(losses)}|{losses[0] if losses else '无'}|{secs/60:.1f}|{r['sugarAfter']} / {r['leavesAfter']}|{int(r['rankAfter'])+1} / +{r['gearAfter']}|")
lines+=['','[两条路线对比图](Routes.png)','', '## 首次挑战的压力','',
'四组种子合计。按结算时显示的耐久判断，仓库伙伴上阵增加 15 点上限，园艺师可以回血，满耐久不等于全程无伤。','',
'|路线|首次通过|结束时满耐久|通过但只剩 30 点及以下|','|---|---:|---:|---:|']
for route,title in enumerate(['卡关再培养','每关培养']):
    sample=[r for r in ledger if r['route']==route and r['attempt']=='1']
    full=sum(int(r['hp'])==(115 if int(r['crew'])&8 else 100) for r in sample)
    lines.append(f"|{title}|{sum(int(r['won']) for r in sample)}/{len(sample)}|{full}|{sum(0<int(r['hp'])<=30 for r in sample)}|")
lines+=['','## 失败后资源与重试','',
'|种子 · 路线|关卡|尝试|开局方糖|失败奖励|任务和成就|花费|培养后等级 / 装备|下次挑战|',
'|---|---:|---:|---:|---:|---:|---:|---:|---|',*details,'',
'[逐局数据](Ledger.csv) 中 route 为 0 表示卡关再培养，1 表示每关培养。rank 从 0 起算，游戏显示等级为 rank + 1。每次失败重复调用结算以检测重复发奖，每局重置后检查卡牌是否清零。','',
'复测时在 Library/GardenBalance/jobs.txt 逐行写入 2,30,0,0 和 2,30,0,1，再把第三项依次改为 1、2、3 各加两行。进入隔离手测档，执行 Tools/MiniGarden/Audit balance，等 results.csv 写入 Done 后运行 python Tools/garden_route_report.py。']
with (out/'Ledger.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fieldnames=list(ledger[0]))
    w.writeheader()
    w.writerows(ledger)
(out/'Routes.md').write_text('\n'.join(lines),encoding='utf8')
print(len(ledger),'runs')
print('\n'.join(lines[8:16]+details))

import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.font_manager import FontProperties
font=FontProperties(fname='C:/Windows/Fonts/msyh.ttc')
bold=FontProperties(fname='C:/Windows/Fonts/msyhbd.ttc')
bg='#fffaf0'
ink='#173f3b'
colors=['#b95527','#047b6c']
fig,axes=plt.subplots(3,1,figsize=(12,8),height_ratios=[1.8,1.2,1.2])
fig.patch.set_facecolor(bg)
fig.subplots_adjust(top=.818,left=.08,right=.968,bottom=.095,hspace=.54)
fig.text(.048,.928,'守村三十关  /  什么时候值得回村？',fontproperties=bold,fontsize=21,color=ink)
fig.text(.05,.879,'四组随机种子，八条独立新档路线。线条是每关首次挑战的均值，红叉表示该关发生过失败。',fontproperties=font,fontsize=11,color=ink)
for route in (0,1):
    fig.text(.69+.145*route,.928,['━  卡关再培养','━  每关培养'][route],fontproperties=bold,fontsize=13,color=colors[route])
for ax,(field,title) in zip(axes,[('hp','首次挑战结束时的防线耐久'),('sugarBefore','开战前持有的方糖'),('rank','开战前米洛等级')]):
    ax.set_facecolor(bg)
    ax.set_title(title,loc='left',fontproperties=bold,fontsize=12,color=ink,pad=9)
    ax.set_xlim(.5,30.5)
    ax.set_xticks([1,5,10,15,20,25,30])
    ax.grid(axis='y',color='#e4dfd2')
    for x in range(5,31,5):ax.axvspan(x-.42,x+.42,color='#f8ebce',zorder=-2)
    for route in (0,1):
        sample=[r for r in ledger if r['route']==route]
        stages=sorted(set(int(r['stage']) for r in sample))
        y=[mean(int(r[field])+(field=='rank') for r in sample if int(r['stage'])==s and int(r['attempt'])==1) for s in stages]
        ax.plot(stages,y,color=colors[route],marker='o' if not route else 's',ms=4,lw=2,alpha=.93)
        if field=='hp':
            for stage in sorted(set(int(r['stage']) for r in sample if not int(r['won']))):
                ax.scatter(stage, -8-route*10,marker='x',s=48,color='#b43137',lw=2,zorder=10)
    ax.tick_params(labelsize=9,colors=ink,length=0,pad=5)
    for spine in ax.spines.values():spine.set_visible(False)
    if field=='hp':ax.set_ylim(-22,125);ax.set_yticks([0,50,100,115])
    else:ax.set_ylim(bottom=-.04*ax.get_ylim()[1])
fig.text(.08,.025,'横轴为关卡编号，浅黄色为章末。仓库伙伴可提高耐久上限。未使用广告、复活、挂机和生产收益。',fontproperties=font,color=ink,fontsize=10)
fig.savefig(out/'Routes.png',dpi=150)
