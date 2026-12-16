"""Rebuild editor-only radar atlases at double resolution, retaining frame order."""
import sys
from pathlib import Path
import cv2
import numpy as np

video = cv2.VideoCapture(sys.argv[1])
output = Path('Assets/Editor/RadarPreview')
output.mkdir(parents=True, exist_ok=True)
frames, samples = [], []
while True:
    ok, frame = video.read()
    if not ok:
        break
    frames.append(frame)
    samples.append(cv2.resize(frame, (80, 45), interpolation=cv2.INTER_AREA).astype(np.int16))
if not frames:
    raise SystemExit('Radar video could not be read')
samples = np.stack(samples)
for sheet in range(7):
    old = cv2.imread(f'Assets/Resources/DefenseUI/RadarVideoHD/RadarHD_{sheet + 1:02}.png')
    if old is None:
        raise SystemExit('Missing existing radar atlas')
    atlas = np.zeros((2176, 3856, 3), np.uint8)
    for i in range(16):
        x, y = (i % 4) * 484 + 2, (i // 4) * 274 + 2
        sample = cv2.resize(old[y:y+270, x:x+480], (80, 45), interpolation=cv2.INTER_AREA).astype(np.int16)
        error = np.mean(np.abs(samples - sample), axis=(1, 2, 3))
        frame = cv2.resize(frames[int(np.argmin(error))], (960, 540), interpolation=cv2.INTER_AREA)
        tile = cv2.copyMakeBorder(frame, 2, 2, 2, 2, cv2.BORDER_REPLICATE)
        x, y = (i % 4) * 964, (i // 4) * 544
        atlas[y:y+544, x:x+964] = tile
    if not cv2.imwrite(str(output / f'RadarPreview_{sheet + 1:02}.png'), atlas):
        raise SystemExit('Could not write radar atlas')
