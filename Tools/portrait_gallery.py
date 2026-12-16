"""Build a local review page from Tools/MiniGarden/Check portrait, after Play mode."""
from pathlib import Path
from PIL import Image
import json, shutil
source=Path("Library/PortraitCheck")
out=Path("Docs/MiniatureGarden/Portrait")
sizes={"16":"9∶16","18":"9∶18","195":"9∶19.5","20":"9∶20","Xiaomi":"小米 15 比例","21":"9∶21","Pad":"3∶4"}
pages={"Home":"村庄","Room":"工坊","Team":"守卫队","Growth":"养成","Stages":"选关","Story":"剧情","Field":"战斗","Draft":"三选一","Pause":"暂停","Result":"胜利","Loss":"失败"}
out.mkdir(parents=True,exist_ok=True)
log=(source/"log.txt").read_text()
assert log.strip().endswith("Done")
shutil.copyfile(source/"log.txt",out/"checks.txt")
dims={}
for key in sizes:
    assert "OK "+key+" " in log
    for page in pages:
        name=key+"-"+page
        with Image.open(source/(name+".png")) as a:
            w,h=a.size
            dims[key]=f"{w} × {h}"
            for box in [(0,0,1,h),(w-1,0,w,h),(0,0,w,1),(0,h-1,w,h)]:
                assert max(hi-lo for lo,hi in a.crop(box).getextrema()[:3])>2,(name,box)
            a.convert("RGB").save(out/(name+".jpg"),quality=94,subsampling=0,optimize=True)
html="""<!doctype html><html lang="zh-CN"><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>守住方糖村 · 竖屏适配检查</title>
<style>
body{margin:2.4vw;background:#fff9ed;color:#26463b;font:16px system-ui,sans-serif}h1{font-size:1.55rem;margin-bottom:0}
p{color:#685035;line-height:1.6}nav{display:flex;flex-wrap:wrap;gap:6px;margin:1.3em 0}
button{border:1px solid #decfb6;background:#fff;color:#26463b;border-radius:9px;padding:8px 14px;font:inherit;cursor:pointer}
button[aria-pressed=true]{color:white;background:#005347}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(175px,45%),1fr));gap:14px}img{width:100%;display:block;margin-top:10px;border-radius:4px}a{color:inherit;text-decoration:none;display:block}small{display:block;color:#856948}
</style><h1>守住方糖村 · 竖屏适配检查</h1>
<p>Unity 编辑器隔离测试，模拟顶部菜单、挖孔和手势区。选择页面对照七种尺寸，点击图片查看大图。小米 15 栏按模拟器画幅等比例绘制。</p>
<nav></nav><main></main><script>
const sizes=SIZES,pages=PAGES,dims=DIMS,nav=document.querySelector('nav'),main=document.querySelector('main');
function show(key){
 for(let b of nav.children)b.setAttribute('aria-pressed',b.value===key);
 main.innerHTML=Object.keys(sizes).map(k=>{let src=k+'-'+key+'.jpg';return '<a href="'+src+'"><b>'+sizes[k]+'</b><small>'+dims[k]+'</small><img alt="'+pages[key]+' '+sizes[k]+'" src="'+src+'"></a>'}).join('');
}
for(let key in pages){let b=document.createElement('button');b.value=key;b.textContent=pages[key];b.onclick=()=>show(key);nav.append(b)}
show('Home')
</script></html>"""
# Use entries so JavaScript's numeric object-key ordering does not reorder the comparison.
html=html.replace("Object.keys(sizes)",json.dumps(list(sizes)))
for key,value in [("SIZES",sizes),("PAGES",pages),("DIMS",dims)]:
    html=html.replace(key,json.dumps(value,ensure_ascii=False))
(out/"index.html").write_text(html,encoding="utf8")
print(len(sizes)*len(pages),"screens checked",out)

