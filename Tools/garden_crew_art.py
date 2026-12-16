"""Tiny cel-shaded projectile atlas. Vector coordinates are local to each 128 px cell."""
from PIL import Image, ImageDraw
from pathlib import Path
import re,uuid,math
f=Path("Assets/Resources/MiniGarden")
s=4
atlas=Image.new("RGBA",(512*s,128*s))
pen=ImageDraw.Draw(atlas)
ink="#502d2b"
def points(p):return [((x+i*128)*s,y*s) for x,y in p]
def poly(color,p,w=0,line=ink):
    v=points(p);pen.polygon(v,color)
    if w:pen.line(v+[v[0]],fill=line,width=w*s,joint='curve')
def oval(color,a,b,w=0,line=ink):
    pen.ellipse(points([a,b]),color,outline=line,width=w*s)
# Firefly: luminous abdomen and veined, separate wings.
i=0
for sign in (-1,1):
    poly("#b5edce",[(74,64),(37,64+sign*14),(21,64+sign*35),(31,64+sign*47),(51,64+sign*43),(75,64+sign*17)],4,"#174449")
    poly("#f5ffe9",[(69,65),(34,64+sign*37),(42,64+sign*19)])
oval("#ee8e26",(10,44),(85,89),5)
oval("#ffdf4b",(16,49),(61,82))
oval("#ffffd2",(19,51),(43,66))
oval("#294546",(64,40),(112,87),5)
oval("#fff7bd",(89,47),(102,60))
for y in (40,88):poly("#21444b",[(89,63),(109,y),(121,y),(116,y+6)],3)
# Folded glider points along positive x.
i=1
poly("#fff3c9",[(7,18),(121,60),(8,110),(35,63)],6)
poly("#009589",[(13,25),(110,60),(38,52)])
poly("#f4833a",[(14,103),(43,73),(106,64)])
poly("#8ab7ba",[(35,63),(119,60),(47,78),(30,87)],4)
poly("#faf9d8",[(37,61),(108,60),(58,67)])
# Sugar cube and bevels.
i=2
poly("#cc7f45",[(13,33),(65,10),(115,32),(115,93),(65,119),(13,93)],6)
poly("#ffdfaa",[(16,36),(63,58),(63,114),(16,91)])
poly("#fffceb",[(16,33),(64,14),(111,33),(64,55)])
poly("#faaf66",[(67,60),(111,39),(111,90),(67,112)])
for x,y in [(26,54),(38,79),(54,88),(33,59),(83,79),(89,66),(70,38),(84,94),(94,85),(50,33)]:
    poly("#ffeacc" if x>63 else "#fffdf0",[(x-3,y),(x,y-4),(x+4,y),(x,y+4)])
# Amber hammer shock with forked edge.
i=3
poly("#ee792a",[(8,24),(65,32),(116,64),(65,96),(8,104),(46,77),(16,63),(46,51)],5)
poly("#ffdc58",[(23,31),(81,50),(111,64),(81,78),(23,97),(69,69),(40,63),(69,58)])
poly("#fffad8",[(51,45),(105,64),(51,83),(83,64)])
out=f/'CrewFlight.png'
atlas.resize((512,128),Image.Resampling.LANCZOS).save(out)
meta=Path(str(out)+'.meta')
if not meta.exists():meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,(f/'BloomArt.png.meta').read_text()))

