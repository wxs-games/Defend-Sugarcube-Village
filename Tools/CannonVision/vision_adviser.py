"""Cannon visual QA: inputs are portrait JPG pixels and frame timestamps only."""
import argparse
import json
import sys
import threading
import time
from pathlib import Path
import numpy as np
from PIL import Image


def lane(x):
    return '左' if x < 104 else '右' if x > 166 else '中'


def runs(mask):
    starts = np.flatnonzero(np.diff(np.r_[False, mask, False].astype(int)) == 1)
    ends = np.flatnonzero(np.diff(np.r_[False, mask, False].astype(int)) == -1)
    return zip(starts, ends)


class Adviser:
    def __init__(self):
        self.tracks = []

    def step(self, im, t):
        p = np.asarray(im.convert('RGB').resize((270, 585)), dtype=np.int16)
        r, g, b = p.transpose(2, 0, 1)
        status_roi = p[573:579, 143:203]
        sr, sg, sb = status_roi.transpose(2, 0, 1)
        scores = [np.count_nonzero((sg > 140) & (sg > sr + 55) & (sg > sb + 16)),
                  np.count_nonzero((sb > 135) & (sg > 125) & (sb >= sg - 15) & (sg > sr + 50)),
                  np.count_nonzero((sr > 155) & (sg > 100) & (sr > sb + 65))]
        states = ['可开火', '射击冷却', '装填中']
        status = states[int(np.argmax(scores))] if max(scores) >= 20 else '状态不明'
        # Read enemy health bars, then track their on-screen motion. Exclude static chrome.
        mask = (g > 113) & (g > r + 29) & (b > r + 16) & (g >= b - 5)
        candidates = []
        for y in range(45, 403):
            for a, z in runs(mask[y, 25:250]):
                if not 7 <= z - a <= 45:
                    continue
                x = (a + z) / 2 + 25
                if any(abs(x - u) < 6 and abs(y - v) < 4 for u, v in candidates):
                    continue
                body = p[y + 3:min(410, y + 31), max(17, int(x) - 10):min(254, int(x) + 11)]
                if not len(body) or (np.abs(body - np.array([61, 74, 109])).max(axis=2) > 27).mean() < .08:
                    continue
                candidates.append((float(x), float(y)))
        tracks = []
        remove = set()
        for x, y in candidates:
            options = [(abs(x - q['x']) + abs(y - q['y']), i, q) for i, q in enumerate(self.tracks)
                       if i not in remove and t - q['last'] <= .26 and abs(x - q['x']) <= 12 and -5 <= y - q['y'] <= 29]
            if options:
                _, i, q = min(options)
                remove.add(i)
                hist = [h for h in q['hist'] if t - h[0] <= .40]
            else:
                hist = []
            hist.append((t, y))
            tracks.append(dict(x=x, y=y, last=t, hist=hist))
        self.tracks = tracks + [q for i, q in enumerate(self.tracks) if i not in remove and t - q['last'] <= .26]
        threats = []
        for q in self.tracks:
            hist = q['hist']
            duration = t - hist[0][0]
            if q['last'] != t or len(hist) < 3 or duration < .12 or q['y'] < 235:
                continue
            vy = (q['y'] - hist[0][1]) / duration
            if not 6 <= vy <= 270:
                continue
            eta = max(0, (393 - q['y']) / vy)
            if eta <= 1.30:
                threats.append((eta, q['x'], q['y']))
        threats.sort()
        near_inactive = any(q['last'] != t and q['y'] > 329 for q in self.tracks)
        old_controls = np.count_nonzero((r[336:363, 204:260] < 43) & (g[336:363, 204:260] < 43) & (b[336:363, 204:260] < 65)) > 350
        warning = None
        alternatives = []
        if threats:
            eta, x, y = threats[0]
            alternatives = sorted({lane(xx) for ee, xx, yy in threats if ee - eta < .32})
            warning = dict(lane=lane(x), eta=round(eta, 3), x=round(x), y=round(y), possible_lanes=alternatives)
        uncertain = bool(near_inactive or old_controls or len(alternatives) > 1)
        return dict(status=status, warning=warning, uncertain=uncertain,
                    hint='威胁可能被遮挡／优先路不确定' if uncertain else
                         ('暂无确认的近墙威胁' if warning is None else warning['lane'] + '路逼近 · ' + status))


class SessionTracker:
    """Apply 3-frame same-lane persistence on top of Adviser.step."""

    def __init__(self):
        self.adviser = Adviser()
        self.lane_history = []
        self.previous_hint = None

    def update(self, im, t):
        result = self.adviser.step(im, t)
        warning = result['warning']
        current_lane = warning['lane'] if warning and not result['uncertain'] else None
        if current_lane is None or (self.lane_history and self.lane_history[-1] != current_lane):
            self.lane_history.clear()
        if current_lane is not None:
            self.lane_history.append(current_lane)
            self.lane_history = self.lane_history[-3:]
        hint = result['hint'] if current_lane is None or len(self.lane_history) >= 3 else '正在确认近墙威胁'
        changed = hint != self.previous_hint
        self.previous_hint = hint
        return result, hint, changed


def resolve_frames_folder(target: Path):
    """Return a frames folder from either a direct frames path or recordings root."""
    if (target / 'frames').is_dir():
        return target / 'frames'
    if target.name == 'frames' and target.is_dir():
        return target
    if not target.is_dir():
        return None
    runs_dirs = [d for d in target.iterdir() if d.is_dir() and (d / 'frames').is_dir()]
    if not runs_dirs:
        return None
    newest = max(runs_dirs, key=lambda d: d.stat().st_mtime)
    return newest / 'frames'


def hint_colors(hint: str):
    if '逼近' in hint:
        if '装填中' in hint:
            return '#1b1d2b', '#f6ca79'
        if '可开火' in hint:
            return '#2c171b', '#ff8e7a'
        return '#1b2233', '#7be3d0'
    if '不确定' in hint or '遮挡' in hint:
        return '#282018', '#f0b86e'
    if '正在确认' in hint:
        return '#182433', '#9ec5e8'
    return '#131d29', '#a5e6c1'


class HudWindow:
    """Lightweight topmost HUD outside Unity viewport so captured JPGs stay untouched."""

    def __init__(self):
        import tkinter as tk
        self.tk = tk
        self.root = tk.Tk()
        self.root.title('赤隼纯视觉提示（仅读像素）')
        self.root.attributes('-topmost', True)
        self.root.geometry('420x130+40+40')
        self.root.configure(bg='#131d29')
        self.title_var = tk.StringVar(value='等待 Unity 录制帧…')
        self.meta_var = tk.StringVar(value='只读取 JPG 像素，不读游戏内部数据')
        self.hint_label = tk.Label(
            self.root, textvariable=self.title_var,
            font=('Microsoft YaHei UI', 18, 'bold'),
            fg='#a5e6c1', bg='#131d29', pady=14
        )
        self.hint_label.pack(fill='x')
        self.meta_label = tk.Label(
            self.root, textvariable=self.meta_var,
            font=('Microsoft YaHei UI', 10),
            fg='#9db2c6', bg='#131d29', pady=4
        )
        self.meta_label.pack(fill='x')
        self.closed = False
        self.root.protocol('WM_DELETE_WINDOW', self._on_close)

    def _on_close(self):
        self.closed = True
        self.root.destroy()

    def set_state(self, hint: str, meta: str):
        if self.closed:
            return
        bg, fg = hint_colors(hint)
        self.root.configure(bg=bg)
        self.hint_label.configure(bg=bg, fg=fg)
        self.meta_label.configure(bg=bg)
        self.title_var.set(hint)
        self.meta_var.set(meta)

    def pump(self):
        if self.closed:
            return False
        self.root.update_idletasks()
        self.root.update()
        return True


def live(target: Path, output: Path = None, show_hud: bool = False, stop_event: threading.Event = None):
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    hud = HudWindow() if show_hud else None
    out_file = None
    if output is not None:
        output.parent.mkdir(parents=True, exist_ok=True)
        out_file = output.open('a', encoding='utf-8')

    active_folder = None
    seen = set()
    tracker = None
    start = time.monotonic()
    last_t = -1.0
    processed = 0
    print('等待新的画面帧；只读取画面，不发出游戏输入。', flush=True)
    try:
        while stop_event is None or not stop_event.is_set():
            if hud is not None and not hud.pump():
                break
            resolved = resolve_frames_folder(target)
            if resolved is not None and resolved != active_folder:
                # Ignore pre-existing frames on startup so finished historical runs aren't replayed;
                # when a brand-new run folder appears later, read it from frame 1.
                first_attach = active_folder is None
                active_folder = resolved
                existing = set(active_folder.glob('*.jpg'))
                seen = existing if first_attach else set()
                tracker = SessionTracker()
                start = time.monotonic()
                last_t = -1.0
                run_name = active_folder.parent.name
                print(f'已切换到录制目录：{run_name}', flush=True)
                if hud is not None:
                    hud.set_state('正在等待首帧…', f'目录: {run_name}')

            if active_folder is None or tracker is None:
                time.sleep(.04)
                continue

            files = sorted(active_folder.glob('*.jpg'))
            fresh = [f for f in files if f not in seen]
            if not fresh:
                time.sleep(.02)
                continue

            # If a large backlog accumulated before attaching, skip to the recent tail of 3 frames.
            if len(fresh) > 8:
                seen.update(fresh[:-3])
                fresh = fresh[-3:]

            for f in fresh:
                try:
                    with Image.open(f) as im:
                        im.load()
                        now_t = max(last_t + 0.01, time.monotonic() - start)
                        result, hint, changed = tracker.update(im, now_t)
                        last_t = now_t
                except (OSError, ValueError):
                    break
                seen.add(f)
                processed += 1
                if out_file is not None:
                    record = {
                        **result,
                        'run': active_folder.parent.name,
                        'frame': f.name,
                        't': round(now_t, 4),
                        'raw_hint': result['hint'],
                        'hint': hint,
                    }
                    out_file.write(json.dumps(record, ensure_ascii=False) + '\n')
                    out_file.flush()
                if changed:
                    print(f'{f.name}  {hint}', flush=True)
                    if hud is not None:
                        eta_text = f" · ETA {result['warning']['eta']:.2f}s" if result['warning'] else ''
                        hud.set_state(hint, f"{active_folder.parent.name} · {f.name}{eta_text}")
            time.sleep(.015)
    except KeyboardInterrupt:
        pass
    finally:
        if out_file is not None:
            out_file.close()


if __name__ == '__main__':
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    default_root = Path('Library/CannonHumanRecordings')
    parser = argparse.ArgumentParser(description='赤隼纯视觉实时提示（仅读取 JPG 像素）')
    parser.add_argument('target', nargs='?', type=Path, default=default_root,
                        help='录制目录中的 frames 文件夹，或 Library/CannonHumanRecordings 根目录（默认自动跟踪最新一局）')
    parser.add_argument('--output', type=Path, default=None,
                        help='可选：将每帧纯视觉输出写入 JSONL 文件以便复盘')
    parser.add_argument('--hud', action='store_true',
                        help='打开置顶浮窗显示实时纯视觉提示（位于 Unity 画面外，不干扰像素识别）')
    args = parser.parse_args()
    live(args.target, output=args.output, show_hud=args.hud)
