"""Extract clean direction poses from the user's mortar video for battle aiming."""
import sys
from pathlib import Path
import uuid

import cv2
import numpy as np

cap = cv2.VideoCapture(sys.argv[1])
out = Path('Assets/Resources/DefenseArena/MortarVideoAim')
out.mkdir(parents=True, exist_ok=True)
meta = Path('Assets/Resources/DefenseArena/MortarAim/Aim_00.png.meta').read_text(encoding='utf8')
# Order follows the existing mortar aim convention: right, center, left.
times = [3.20, 3.08, 3.00, 2.96, 2.92, 2.84, 2.76, 0.00,
         0.12, 0.20, 0.32, 0.48, 0.60, 0.76, 0.96]
for i, second in enumerate(times):
    cap.set(cv2.CAP_PROP_POS_MSEC, second * 1000)
    ok, frame = cap.read()
    if not ok:
        raise SystemExit(f'Missing frame at {second}s')
    frame = frame[:, 420:1500]
    gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    mask = np.uint8(gray > 47) * 255
    mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((13, 13), np.uint8))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(mask)
    clean = np.zeros_like(mask)
    for component in range(1, count):
        if stats[component, cv2.CC_STAT_AREA] < 2000:
            continue
        part = np.uint8(labels == component) * 255
        contours, _ = cv2.findContours(part, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        cv2.drawContours(clean, contours, -1, 255, cv2.FILLED)
    rgba = cv2.cvtColor(frame, cv2.COLOR_BGR2BGRA)
    rgba[:, :, 3] = cv2.GaussianBlur(clean, (5, 5), .8)
    rgba = cv2.resize(rgba, (512, 512), interpolation=cv2.INTER_AREA)
    file = out / f'Aim_{i:02}.png'
    if not cv2.imwrite(str(file), rgba):
        raise SystemExit(f'Could not write {file}')
    (out / (file.name + '.meta')).write_text(
        '\n'.join('guid: ' + uuid.uuid4().hex if line.startswith('guid: ') else line
                  for line in meta.splitlines()) + '\n', encoding='utf8')
cap.release()
