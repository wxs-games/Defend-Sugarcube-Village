from pathlib import Path
root=Path('Library/Finales').resolve()
roles={
    'DewQueen':('crab','127d79','b1f6cf','saw',1.49,.35,.56,216),
    'FrostHorn':('ram','385399','94eaff','tower',1.18,.48,.63,232),
    'CrumbKing':('giant','9b492c','ffba54','iron',1.37,.49,.68,224),
    'CandyCrown':('giant','af285c','ffedc1','crown',1.56,.48,.66,240)}
if __name__=='__main__':
    import sys
    sys.path.insert(0,'Library/WatchEncoder')
    from atelier_sheets import import_settings,dest
    import imagequant
    from PIL import Image
    for key in sys.argv[1:] or roles:
        size=roles[key][-1]
        sheet=Image.new('RGBA',(8*size,3*size))
        for j in range(24):
            with Image.open(root/key/f'{j:02}.png') as im:
                x,y,r,b=im.getchannel('A').point(lambda a:255 if a>128 else 0).getbbox()
                assert min(x,y,im.width-r,im.height-b)>0,(key,j,(x,y,r,b))
                sheet.paste(im.resize((size,size),Image.Resampling.LANCZOS),(j%8*size,j//8*size))
        dst=dest/('Stride'+key+'.png')
        imagequant.quantize_pil_image(sheet,dithering_level=.12).save(dst,compress_level=8)
        import_settings(dst,dest/'Smith.png.meta')
        print(key,dst.stat().st_size)
