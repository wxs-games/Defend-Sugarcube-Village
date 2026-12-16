"""Convert supplied idle videos to compact transparent selection-card frames."""
import sys
from pathlib import Path
import cv2
import numpy as np

video, destination, kind = sys.argv[1:]
out = Path(destination)
out.mkdir(parents=True, exist_ok=True)
cap = cv2.VideoCapture(video)
if not cap.isOpened():
    raise SystemExit('Unable to open video: ' + video)
for i in range(24):
    cap.set(cv2.CAP_PROP_POS_MSEC, i * 200)
    ok, image = cap.read()
    if not ok:
        raise SystemExit('Unable to read frame ' + str(i))
    h, w = image.shape[:2]
    # Only inspect the middle of the image, excluding the corner logo.
    if kind == 'cannon':
        image = image[0:h, int(w * .22):int(w * .78)]
    elif kind == 'sniper':
        image = image[0:int(h * .92), int(w * .20):int(w * .80)]
    else:
        image = image[20:735, 85:680]
    height, width = image.shape[:2]
    side = max(height, width)
    background = tuple(int(v) for v in image[0, 0])
    image = cv2.copyMakeBorder(image, (side-height)//2, side-height-(side-height)//2,
                               (side-width)//2, side-width-(side-width)//2,
                               cv2.BORDER_CONSTANT, value=background)
    image = cv2.resize(image, (256, 256), interpolation=cv2.INTER_AREA)
    gray = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
    mask = np.uint8(gray > 47) * 255
    mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(mask)
    result = np.zeros(mask.shape, np.uint8)
    for j in range(1, count):
        if stats[j, cv2.CC_STAT_AREA] < 120:
            continue
        part = np.uint8(labels == j) * 255
        contours, _ = cv2.findContours(part, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        cv2.drawContours(result, contours, -1, 255, cv2.FILLED)
    result = cv2.GaussianBlur(result, (3, 3), .5)
    rgba = cv2.cvtColor(image, cv2.COLOR_BGR2BGRA)
    rgba[:, :, 3] = result
    cv2.imwrite(str(out / f'Idle_{i:02}.png'), rgba)
cap.release()
