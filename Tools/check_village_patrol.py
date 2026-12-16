"""Measure patrol range from numbered Douyin village captures (590x1278, empty village)."""
from pathlib import Path
import sys
import cv2
import numpy as np

def track(folder):
    shots=sorted((p for p in Path(folder).glob("*.png") if p.stem.isdigit()),key=lambda p:int(p.stem))
    points=[]
    for shot in shots:
        image=cv2.imread(str(shot))
        if image.shape[:2] != (1278,590):
            raise ValueError("Expected 590 x 1278 captures")
        b,g,r=cv2.split(image[650:870,215:375].astype(float))
        mask=((r>155)&(r>g*1.65)&(b<115)&(g<110)).astype('uint8')
        _,_,stats,centers=cv2.connectedComponentsWithStats(mask)
        i=1+np.argmax(stats[1:,4])
        if stats[i,4]<60:
            raise ValueError(f"Red hat missing in {shot}")
        points.append(centers[i]+[215,650])
    elapsed=shots[-1].stat().st_mtime-shots[0].stat().st_mtime
    print(f"{len(points)} captures, {elapsed:.2f}s",np.round(points).astype(int).tolist())
    span=np.ptp(points,axis=0)
    print("range x/y (px)",span.round(1))
    return elapsed>=9.6 and span[0]>29 and span[1]>54

if __name__=="__main__":
    sys.exit(0 if track(sys.argv[1]) else 1)
