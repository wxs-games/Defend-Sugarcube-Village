"""Compare natural random-choice routes with the preceding combo-only ledger."""
from pathlib import Path
import csv
from statistics import mean
out=Path("Docs/MiniatureGarden/Balance")
tmp=Path("Library/GardenBalance")
assert (tmp/"results.csv").read_text().splitlines()[-1]=="Done"
prev=list(csv.DictReader((out/"DraftRoutes.csv").read_text(encoding="utf-8-sig").splitlines()))
now=[]
for seed in range(2):
    for policy in range(2):
        lines=(tmp/f"route-{seed}-{policy}.csv").read_text().splitlines()
        assert lines[-1]=="Done"
        data=list(csv.DictReader(lines[:-1]))
        assert [int(r["stage"]) for r in data if r["won"]=="1"]==list(range(1,31))
        for i,r in enumerate(data):
            assert int(r["sugarBefore"])+int(r["reward"])+int(r["claimed"])-int(r["spent"])==int(r["sugarAfter"])
            if i:
                assert all(data[i-1][a]==r[b] for a,b in (("leavesAfter","leavesBefore"),("sugarAfter","sugarBefore"),("rankAfter","rank"),("gearAfter","gear")))
            if int(r["stage"])>=3 and len(r["build"])>=4:assert int(r["build"][3])<3
            now.append(dict(seed=str(seed),route=str(policy),**r))
with (out/"FocusRoutes.csv").open("w",encoding="utf-8-sig",newline="") as f:
    writer=csv.DictWriter(f,fieldnames=list(now[0]))
    writer.writeheader()
    writer.writerows(now)
report=["# 专精版本连续闯关记录","","两组种子、两种回村策略，各自从零开始。随机选择三张卡中的一张，包含第四次专精选择。未使用广告、复活、生产收取或离线产出。","","|版本|路线|首次通过|失败关号（含重试）|平均总分钟|","|---|---|---:|---|---:|"]
for name,group in (("联动",prev),("专精",now)):
    for mode,label in (("0","卡关再培养"),("1","每关培养")):
        rows=[r for r in group if r["route"]==mode]
        first=[r for r in rows if r["attempt"]=="1"]
        assert len(first)==60
        losses="、".join(r["stage"] for r in rows if r["won"]=="0") or "无"
        report.append(f"|{name}|{label}|{sum(int(r['won']) for r in first)}/60|{losses}|{sum(float(r['seconds']) for r in rows)/120:.1f}|")
report.extend(["","[逐局数据](FocusRoutes.csv) · [更新前](DraftRoutes.csv) · [专精对照](Focus.md)","","关卡顺序一致，培养和随机选择引起的差异会跨关累积。这组测试不用于分离某个技能的伤害贡献。复测使用同目录的 FocusRoutesJobs.txt，进入编辑器隔离手测档运行 Tools/MiniGarden/Audit balance，结束后运行 python Tools/garden_focus_routes.py。"])
(out/"FocusRoutes.md").write_text(chr(10).join(report),encoding="utf8")
print(len(now),chr(10).join(report[6:10]))
