"""Inspect the actual TTSDK export. No uploads, unpacked data goes to Library only."""
import sys,struct,json,subprocess,hashlib
from pathlib import Path
import brotli

def inspect(root):
    folder=root/'tt-minigame'
    game=json.loads((folder/'game.json').read_text(encoding='utf-8-sig'))
    assert game['deviceOrientation']=='portrait' and game['enableWebGL2']
    assert all((folder/d['root']/'game.js').exists() for d in game['subpackages'])
    paths=list(folder.rglob('*.br'))
    data,=[f for f in paths if '.data.' in f.name]
    wasm,=[f for f in paths if '.wasm.' in f.name]
    code=brotli.decompress(wasm.read_bytes())
    assert code[:4]==b'\0asm'
    raw=brotli.decompress(data.read_bytes())
    assert raw.startswith(b'UnityWebData1.0\0')
    end,=struct.unpack_from('<I',raw,16)
    pos=20
    table={}
    while pos<end:
        off,n,k=struct.unpack_from('<III',raw,pos)
        pos+=12
        name=raw[pos:pos+k].decode()
        pos+=k
        assert off>=end and off+n<=len(raw)
        table[name]=n
    assert pos==end and 'data.unity3d' in table
    js=(folder/'webgl.framework.js').read_text(encoding='utf-8-sig')
    for tag in ['var outpostSound = createOutpostAudio(','outpostSound.load,','outpostSound.length,','outpostSound.release,']:
        assert tag in js,tag
    cache=Path('Library/CheckAudio.data')
    cache.write_bytes(raw)
    audio=subprocess.check_output(['node','Tools/test_douyin_audio.cjs',cache],text=True).strip()
    return dict(export=str(root),bytes=sum(p.stat().st_size for p in folder.rglob('*') if p.is_file()),
                compressed_data=data.stat().st_size,compressed_wasm=wasm.stat().st_size,raw_data=len(raw),
                symbols=sum(p.stat().st_size for p in folder.rglob('*.symbols.json')),files=table,audio=audio,
                data_sha256=hashlib.sha256(data.read_bytes()).hexdigest())
if __name__=='__main__':
    for path in sys.argv[1:]:
        report=inspect(Path(path))
        print(json.dumps(report,indent=2))

