from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
from pathlib import Path
import subprocess
from garden_cast import render
p=Path("Docs/MiniatureGarden")
d=Path("Library/Artisan")
bg=Image.new("RGB",(1440,930),"#fff4d8")
draw=ImageDraw.Draw(bg)
def label(x,y,s,size=32,color="#533527"):
    draw.text((x,y),s,font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size),anchor="mm",fill=color)
label(360,64,"初版")
label(1080,64,"重制工匠",32,"#09604f")
draw.line((720,48,720,879),fill="#e5cfa4",width=2)
for x in [360,1080]:
    draw.rounded_rectangle((x-305,717,x+305,900),24,fill="#f5dfae")
    label(x+75,808,"约 115 像素高",23)
    shade=Image.new("L",bg.size)
    g=ImageDraw.Draw(shade)
    g.ellipse((x-206,624,x+139,673),fill=64)
    bg.paste("#65300f",(0,0,*bg.size),shade.filter(ImageFilter.GaussianBlur(11)))
proc=subprocess.Popen(['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','1440x930','-framerate','48','-i','-','-c:v','libx264','-crf','15','-pix_fmt','yuv420p','Library/Artisan/loop.mp4'],stdin=subprocess.PIPE)
for i in range(72):
    im=bg.copy()
    for x,src in [(360,render("Smith",i/72)),(1080,Image.open(d/f'{i:02}.png'))]:
        for w,px,py in [(650,x-325,83),(146,x-188,733)]:
            a=src.resize((w,w),Image.Resampling.LANCZOS)
            im.paste(a,(px,py),a)
    if i==10:im.save(p/"Artisan-Compare.png")
    proc.stdin.write(im.tobytes())
proc.stdin.close()
assert proc.wait()==0
subprocess.run(['ffmpeg','-loglevel','error','-y','-stream_loop','4','-i','Library/Artisan/loop.mp4','-c','copy','-movflags','+faststart',str(p/'Artisan-Motion.mp4')],check=True)
