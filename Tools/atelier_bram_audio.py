"""Extract the map's one-shot cues from the archived Bram mix. Run from project root."""
import argparse
import shutil
import wave
from pathlib import Path

import numpy as np
from atelier_sheets import dest, import_settings

source = Path('Docs/MiniatureGarden/Atelier/Bram/OriginalAudio/BramRoom.wav')
stage = Path('Library/AtelierMotion/Bram/Foley')
# Zero-based 30 Hz contacts from atelier_bram_film.py, end exclusive.
# Cut the landing before the separate hand-release sound at frame 149.
cues = {'BramLift': (33, 43), 'BramStep': (69, 79), 'BramSet': (142, 149)}


def build(publish=False):
    with wave.open(str(source), 'rb') as src:
        if src.getparams()[:4] != (1, 2, 24000, 144000):
            raise ValueError('Expected the original six-second 24 kHz mono PCM file')
        rate = src.getframerate()
        samples = np.frombuffer(src.readframes(src.getnframes()), dtype='<i2')
    stage.mkdir(parents=True, exist_ok=True)
    for name, (hit, end) in cues.items():
        # 3 ms of preroll keeps the initial transient free of edits.
        pre = round(rate*.003)
        start = hit*rate//30-pre
        data = samples[start:end*rate//30].astype(float)
        for edge in (data[:pre], data[::-1][:round(rate*.052)]):
            edge *= .5-.5*np.cos(np.linspace(0, np.pi, edge.size))
        pcm = np.rint(data).astype('<i2').tobytes()
        path = stage/(name+'.wav')
        with wave.open(str(path), 'wb') as f:
            f.setparams((1, 2, rate, 0, 'NONE', 'NONE'))
            f.writeframes(pcm)
        with wave.open(str(path), 'rb') as f:
            if f.readframes(f.getnframes()) != pcm or data[0] or data[-1]:
                raise ValueError(f'Invalid output for {name}')
        print(name, f'cue={hit} duration={len(data)/rate:.3f} '
              f'peak={np.abs(data).max()/32768:.3f} rms={np.sqrt(np.mean(data**2))/32768:.3f}')
        if publish:
            target = dest/path.name
            import_settings(target, source.with_suffix('.wav.meta'))
            shutil.copyfile(path, target)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--publish', action='store_true', help='install the clips in Unity')
    build(parser.parse_args().publish)
