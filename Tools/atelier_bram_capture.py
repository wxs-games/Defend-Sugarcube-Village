"""Package the isolated Unity freight capture and its original stereo game mix."""
from array import array
import json
import math
from pathlib import Path
import subprocess as sp

ROOT = Path(__file__).resolve().parents[1]
CAPTURE = ROOT / "Library/BramDelivery"
OUT = ROOT / "Docs/MiniatureGarden/Atelier/Bram"


def verify(movie, width, height, frames, fps):
    streams = json.loads(sp.check_output([
        "ffprobe", "-v", "error", "-of", "json", "-show_entries",
        "stream=codec_name,width,height,channels,nb_frames,duration,r_frame_rate", movie
    ]))["streams"]
    video, sound = streams
    length = frames / fps
    if not (video["codec_name"] == "h264" and (video["width"], video["height"]) == (width, height)
            and int(video["nb_frames"]) == frames and video["r_frame_rate"] == f"{fps}/1"
            and sound["codec_name"] == "aac" and sound["channels"] == 2
            and all(abs(float(s["duration"]) - length) < .025 for s in streams)):
        raise RuntimeError(f"Unexpected stream parameters in {movie}: {streams}")
    print(movie.name, movie.stat().st_size, streams)


def encode():
    checks = (CAPTURE / "checks.txt").read_text(encoding="utf-8-sig").splitlines()
    if not checks or checks[-1] != "Done":
        raise RuntimeError("Incomplete take. Check Library/BramDelivery/checks.txt")
    width, height, fps, frames, rate = next(
        map(int, row.split()[1:]) for row in checks if row.startswith("Capture "))
    cuts = [tuple(map(int, row.split()[1:])) for row in checks if row.startswith("Cut ")]
    if (width, height) != (1080, 2340) or len(cuts) != 2 or cuts[0][0] != 0 or not (
            0 < cuts[0][1] < cuts[0][2] < cuts[0][3] < cuts[1][0] < cuts[1][1]
            < cuts[1][2] < cuts[1][3] < frames):
        raise RuntimeError(f"Unexpected portrait capture or cuts: {cuts}")
    mix = CAPTURE / "mix.f32"
    # Unity renders complete DSP blocks, so the last capture boundary can
    # be up to one block short. Only pad the tail, never rescale the mix.
    size = mix.stat().st_size
    target_samples = frames * rate // fps
    if size % 8 or abs(size // 8 - target_samples) > 1024:
        raise RuntimeError("Stereo mix and captured frame lengths differ")
    print(f"Unity mix {size // 8} samples/channel, output {target_samples} samples/channel")
    # Check both actual confirmation windows. Never mix in a substitute soundtrack.
    with mix.open("rb") as source:
        for _, _, sign, _ in cuts:
            source.seek(sign * rate // fps * 8)
            data = array("f")
            data.fromfile(source, rate)
            peak = max(map(abs, data))
            if not math.isfinite(peak) or peak < .0001:
                raise RuntimeError(f"Silent or invalid mix at frame {sign}")
            print(f"Frame {sign} game mix peak: {20 * math.log10(peak):.1f} dBFS")
    OUT.mkdir(parents=True, exist_ok=True)
    names = ["Bram-Delivery", "Bram-Delivery-Close"]
    targets = [OUT / (name + ".partial.mp4") for name in names]
    # Keep both source buildings in view on the map. In the depot retain the
    # ledger, balance and both receipt rows in a single unscaled 3:4 crop.
    rooms = "+".join(f"between(n,{enter},{leave-1})" for _, enter, _, leave in cuts)
    graph = (f"[0:v]trim=end_frame={frames},split=2[full][detail];"
             f"[detail]crop=1008:1344:36:'if({rooms},0,572)'[zoom]")
    opts = ["-c:v", "libx264", "-threads", "6", "-crf", "15", "-preset", "fast",
            "-pix_fmt", "yuv420p", "-af", f"apad=whole_len={target_samples},atrim=end_sample={target_samples}",
            "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart"]
    sp.run(["ffmpeg", "-y", "-v", "error", "-framerate", str(fps), "-start_number", "0",
            "-i", CAPTURE / "%03d.jpg", "-ar", str(rate), "-ac", "2", "-f", "f32le", "-i", mix,
            "-filter_complex", graph,
            "-map", "[full]", "-map", "1:a", *opts, targets[0],
            "-map", "[zoom]", "-map", "1:a", *opts, targets[1]], check=True)
    verify(targets[0], width, height, frames, fps)
    verify(targets[1], 1008, 1344, frames, fps)
    for target, name in zip(targets, names):
        target.replace(OUT / (name + ".mp4"))


if __name__ == "__main__":
    encode()
