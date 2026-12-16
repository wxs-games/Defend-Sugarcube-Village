from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

root = Path(__file__).resolve().parents[1]
art = Image.open(root/'Docs/MiniatureGarden/Battle-v2.png').convert('RGB')
out = root/'Assets/Resources/MiniGarden'


def cut(box, outline=None):
    img = art.crop(box)
    arr = np.array(img)
    r,g,b = arr.astype(float).transpose(2,0,1)
    mask = ((r < 112) | (r < g*1.16) | (b > g) | (g < 95)).astype('uint8')
    if outline:
        path = Image.new('L',img.size)
        ImageDraw.Draw(path).polygon(outline,fill=255)
        mask = np.array(path)
    contours,_ = cv2.findContours(mask,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_SIMPLE)
    alpha = np.zeros_like(mask)
    cv2.drawContours(alpha,[max(contours,key=cv2.contourArea)],0,255,-1)
    img.putalpha(Image.fromarray(alpha).filter(ImageFilter.GaussianBlur(.65)))
    return img


atlas = Image.new('RGBA',(512,512))
for xy,box in [((0,0),(249,74,368,185)),((128,0),(204,231,372,370)),((304,0),(394,506,602,678))]:
    atlas.paste(cut(box),xy)
hero = cut((250,1200,458,1480),[(9,266),(11,254),(27,244),(37,220),(47,217),(61,197),(49,189),(51,178),(42,171),(35,159),(34,149),(46,141),(60,135),(61,130),(45,140),(22,149),(4,148),(16,129),(33,120),(60,118),(33,103),(18,90),(22,67),(29,46),(45,28),(74,12),(97,10),(107,14),(119,9),(139,24),(145,43),(137,48),(143,60),(134,60),(138,80),(151,71),(159,58),(153,42),(157,32),(169,42),(193,31),(199,37),(177,57),(180,69),(167,87),(133,108),(125,115),(135,141),(134,164),(150,164),(164,179),(169,204),(162,212),(178,213),(181,220),(190,222),(189,235),(174,242),(149,248),(143,239),(144,225),(128,221),(113,204),(102,200),(67,229),(69,238),(61,246),(65,269),(58,272),(17,271)])
atlas.paste(hero,(0,192))
atlas.save(out/'PathCast.png')
wall=art.crop((0,1007,910,1167))
alpha=Image.new('L',wall.size)
d=ImageDraw.Draw(alpha)
for x in [22,809]:
    d.rounded_rectangle((x,7,x+78,147),radius=26,fill=255)
d.rounded_rectangle((36,48,870,128),radius=20,fill=255)
d.polygon([(380,53),(397,48),(521,48),(511,115),(456,147),(397,116)],fill=255)
for i in (124,292,566,725):d.rounded_rectangle((i,48,i+65,131),radius=10,fill=255)
wall.putalpha(alpha.filter(ImageFilter.GaussianBlur(.8)))
wall.save(out/'GardenRail.png')
plate=Image.open(out/'clearing.png').convert('RGB')
wood=plate.crop((211,45,709,602)).resize((910,1728),Image.Resampling.BICUBIC)
mask=Image.new('L',plate.size)
ImageDraw.Draw(mask).polygon([(210,595),(699,595),(828,1340),(842,1728),(138,1728),(163,1430)],fill=255)
plate.paste(wood,(0,0),mask.filter(ImageFilter.GaussianBlur(22)))
# Keep the illustrated margins, but break up the centre with fine sand and dappled light.
y,x=np.mgrid[0:1728,0:910]
rng=np.random.default_rng(48)
noise=cv2.resize(rng.normal(size=(25,14)),plate.size,interpolation=cv2.INTER_CUBIC)
edge=np.minimum(x,910-x)
blend=np.clip((edge-88-50*np.sin(.009*y)-noise*24)/100,0,1)*np.clip((y-160)/220,0,1)*np.clip((1380-y)/165,0,1)
light=1+.024*noise+.018*rng.normal(size=y.shape)
rgb=np.array(plate,dtype=float)
rgb=rgb*(1-blend[:,:,None])+(rgb*[.55,.55,.55]+[91,64,39])*blend[:,:,None]
plate=Image.fromarray(np.clip(rgb*light[:,:,None],0,255).astype('uint8'))
d=ImageDraw.Draw(plate,'RGBA')
for n in range(550):
    xx=int(rng.integers(70,845)); yy=int(rng.integers(210,1240)); w=int(rng.choice([1,2,2,3,4,5,7]))
    if blend[yy,xx]<.1:continue
    d.ellipse((xx,yy,xx+w,yy+.65*w),fill=(122,64,30,65))
    d.ellipse((xx,yy-1,xx+w*.78,yy+w*.3),fill=(255,238,152,126))
plate.resize((1024,2048),Image.Resampling.LANCZOS).save(out/'GardenPath.jpg',quality=94,subsampling=0)
