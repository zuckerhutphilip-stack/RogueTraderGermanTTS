"""Measure local voice workers during gameplay with a VRAM pressure stop."""
import argparse
import json
import os
import pathlib
import subprocess
import threading
import time

from benchmark_realtime import Worker, TEXTS, chunks, save_wave
from benchmark_revisions import VALIDATION_TEXTS


def gpu_sample():
    flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
    result = subprocess.run(
        ["nvidia-smi", "--query-gpu=memory.free,utilization.gpu", "--format=csv,noheader,nounits"],
        capture_output=True, text=True, timeout=5, creationflags=flags, check=True,
    )
    free, utilization = result.stdout.splitlines()[0].split(",")
    return int(free.strip()), int(utilization.strip())


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=pathlib.Path, required=True)
    p.add_argument("--out", type=pathlib.Path, required=True)
    p.add_argument("--engine", choices=("xtts", "parler", "orpheus", "bark"), action="append")
    p.add_argument("--min-free-mib", type=int, default=1024)
    args = p.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    configs = {
        "xtts": (args.tts / "Engines/xtts/cuda/XttsCuda.exe", "xtts", (0, 17, 57), 96),
        "parler": (args.tts / "Engines/CrispCuda/ParlerCuda.exe", "parler", (0, 1, 2, 3), 64),
        "orpheus": (args.tts / "Engines/orpheus/OrpheusVk.exe", "orpheus", (0, 12), 96),
        "bark": (args.tts / "Engines/bark/Bark.exe", "bark", (0, 5), 20),
    }
    os.environ["XTTS_CUDA_MODEL"] = str((args.tts / "Engines/xtts/cuda/xtts.pt").resolve())
    for engine in args.engine or configs:
        exe, folder, speakers, limit = configs[engine]
        directory = args.tts / "Engines" / folder
        initial_free, _ = gpu_sample()
        # CUDA workers also enforce their own 3 GiB startup guard.
        if initial_free < (3072 if engine in ("xtts", "parler") else args.min_free_mib):
            print(engine, "skipped: free VRAM", initial_free, flush=True)
            continue
        stop, pressure = threading.Event(), threading.Event()
        with (args.out / f"{engine}.stderr").open("wb") as err:
            worker = Worker(exe, directory, err)

            def watch():
                low = 0
                while not stop.wait(1):
                    try:
                        free, _ = gpu_sample()
                    except (OSError, ValueError, subprocess.SubprocessError):
                        continue
                    low = low + 1 if free < args.min_free_mib else 0
                    if low >= 3:
                        pressure.set()
                        if worker.proc.poll() is None:
                            worker.proc.kill()
                        return

            monitor = threading.Thread(target=watch, daemon=True)
            monitor.start()
            try:
                start = time.perf_counter()
                worker.request("Willkommen an Bord!", speakers[0])
                print(engine, "warmup", round(time.perf_counter() - start, 3), flush=True)
                texts = VALIDATION_TEXTS if engine == "bark" else {
                    "kurz": "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!", "A": TEXTS["A"]}
                for speaker in speakers:
                    for label, text in texts.items():
                        start = time.perf_counter()
                        raw, rate, first = bytearray(), 0, None
                        for part in chunks(text, limit):
                            hz, pcm = worker.request(part, speaker)
                            if rate and hz != rate:
                                raise ValueError("sample rate changed")
                            rate = hz
                            raw.extend(pcm)
                            if first is None:
                                first = time.perf_counter() - start
                        elapsed = time.perf_counter() - start
                        duration = len(raw) / 4 / rate
                        file = f"{engine}-{speaker}-{label}.wav"
                        save_wave(args.out / file, rate, raw)
                        row = dict(engine=engine, speaker=speaker, text=label,
                                   seconds=round(elapsed, 3), first_chunk_seconds=round(first, 3),
                                   audio_seconds=round(duration, 3), rtf=round(elapsed / duration, 3), file=file)
                        with (args.out / "results.jsonl").open("a", encoding="utf-8") as out:
                            out.write(json.dumps(row) + "\n")
                        print(json.dumps(row), flush=True)
            except (EOFError, OSError, ValueError, subprocess.SubprocessError) as exc:
                print(engine, "stopped for VRAM pressure" if pressure.is_set() else repr(exc), flush=True)
            finally:
                stop.set()
                monitor.join(timeout=6)
                worker.close()
        time.sleep(3)


if __name__ == "__main__":
    main()
