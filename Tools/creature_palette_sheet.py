"""Validate the game dictionary and print its sRGB swatches to a review sheet."""
from pathlib import Path
import json
import re
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[1]
scripts = root / 'Assets/Scripts'
palette = json.loads((root/'Assets/Resources/OrganicCombat/CreaturePalette.json').read_text('utf8'))
source = (scripts/'DefensePrototype.cs').read_text('utf8')
types = re.search(r'enum EnemyType\s*\{([^}]+)', source)[1]
expected = set(re.findall(r'\w+', types))
source = (scripts/'DefensePrototype.OrganicCombat.cs').read_text('utf8')
expected.update(re.findall(r'new HordeVariant\("([^"]+)"', source))
members = [m for f in palette['families'] for m in f['members']]
assert len(set(members)) == len(members), 'duplicate family assignment'
assert set(members) == expected, set(members) ^ expected
print(len(members), 'creature keys verified')
sheet = Image.new('RGB', (1050, 884), '#131C30')
d = ImageDraw.Draw(sheet)
def label(x, y, text, size=22, color='#E1E8F1'):
    font = ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc', size)
    d.text((x,y),text,font=font,fill=color,anchor='lm')

label(40,53,'守住方糖村    /    怪物色彩字典',34)
label(805,55,'sRGB     ·     07  色系',19,'#A9BBCD')
for i,k in enumerate(['暗面','主色','受光面','最亮边缘']):
    label(204+i*204,126,k,20,'#A9BBCD')
for i,f in enumerate(palette['families']):
    y=193+i*82
    label(41,y,f['name'],26)
    levels=[]
    for j,k in enumerate(['shade','body','lit','crest']):
        c=f[k]
        assert re.fullmatch('#[0-9A-F]{6}',c)
        levels.append(sum(a*b for a,b in zip(bytes.fromhex(c[1:]),[.299,.587,.114])))
        x=182+j*204
        d.rounded_rectangle((x,y-34,x+195,y+34),9,c)
        label(x+23,y,c,21,'#111629' if levels[-1]>137 else '#FFFFFF')
    assert all(a<b for a,b in zip(levels,levels[1:])), f['name']
d.line((40,755,1008,755),'#41516A',2)
for i,(key,name) in enumerate([('ink','轮廓'),('bone','骨质'),('eye','眼部')]):
    x=41+i*333
    d.rounded_rectangle((x,791,x+68,848),9,palette[key],outline='#52627A')
    label(x+87,820,name+'   '+palette[key],20)
out=root/'Build/CreatureLab'
out.mkdir(parents=True,exist_ok=True)
sheet.save(out/'dictionary.png')
