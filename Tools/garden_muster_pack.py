"""Pack complete ortho renders. Columns follow BaseSite, with Milo in the last slot."""
from PIL import Image
from atelier_sheets import dest,import_settings
from pathlib import Path
folder=Path('Library/Muster')
sheet=Image.new('RGBA',(1536,720))
for i,role in enumerate(['Hazel','Duke','Pip','Bram','Fern','Lily','Kit','Milo']):
    for row,view in enumerate(['line','field','left']):
        if row and role=='Milo':continue
        im=Image.open(folder/f'{role}-{view}.png')
        bounds=im.getchannel('A').point(lambda a:255 if a>10 else 0).getbbox()
        assert min(bounds[:2])>0 and max(bounds[2:])<im.width,(role,bounds)
        sprite=im.crop((bounds[0]-2,bounds[1]-2,bounds[2]+2,bounds[3]+2))
        sprite.thumbnail((184,224),Image.Resampling.LANCZOS)
        sheet.paste(sprite,(i*192+(192-sprite.width)//2,row*240+232-sprite.height))
path=dest/'Muster.png'
sheet.save(path,optimize=True)
import_settings(path,dest/'Smith.png.meta')
print(path,path.stat().st_size)
