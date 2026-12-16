"""Check shipped tiles, including frames that the six encounter clips don't show."""
from pathlib import Path
from PIL import Image
import hashlib

def check(path):
    with Image.open(path) as sheet:
        tile = sheet.width // 8
        assert tile * 8 == sheet.width and sheet.height % tile == 0, path
        sheet = sheet.convert("RGBA")
    seen = set()
    clearance = tile
    for y in range(0, sheet.height, tile):
        for x in range(0, sheet.width, tile):
            frame = sheet.crop((x, y, x + tile, y + tile))
            digest = hashlib.sha256(frame.tobytes()).digest()
            assert digest not in seen, (path, x, y, "duplicate")
            seen.add(digest)
            box = frame.getchannel("A").point(lambda a: 255 if a >= 128 else 0).getbbox()
            assert box, (path, x, y, "empty")
            l, t, r, b = box
            clearance = min(clearance, l, t, tile - r, tile - b)
            assert clearance > 0, (path, x, y, "clipped")
    return len(seen), clearance

if __name__ == "__main__":
    out = Path("Docs/MiniatureGarden/Gait")
    out.mkdir(parents=True, exist_ok=True)
    pages = sorted(Path("Assets/Resources/MiniGarden").glob("Stride*.png"))
    lines = ["sheet,frames,margin_px_alpha128"]
    total = 0
    for page in pages:
        count, margin = check(page)
        lines.append(f"{page.stem},{count},{margin}")
        total += count
    print(len(pages), total)
    assert (len(pages), total) == (38, 720)
    (out/"Tiles.csv").write_text("\n".join(lines)+"\n", encoding="utf8")
