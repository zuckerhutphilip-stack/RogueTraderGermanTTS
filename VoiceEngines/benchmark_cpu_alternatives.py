"""Explore CPU and Vulkan backends for the native Bark and Parler workers."""
import argparse
import json
import os
import pathlib
import time

from benchmark_realtime import Worker, save_wave


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=pathlib.Path, required=True)
    p.add_argument("--experiments", type=pathlib.Path, required=True)
    p.add_argument("--out", type=pathlib.Path, required=True)
    args = p.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    for engine, title in (("bark", "Bark"), ("parler", "Parler")):
        directory = args.tts / "Engines" / engine
        os.environ["PATH"] = str(directory) + os.pathsep + os.environ.get("PATH", "")
        for mode, threads in (("gpu", 4), ("cpu", 8), ("cpu", 16)):
            os.environ["RTTTS_THREADS"] = str(threads)
            exe = title + ".exe" if mode == "gpu" else str((args.experiments / (title + "Cpu.exe")).resolve())
            stem = f"{engine}-{mode}-{threads}"
            with (args.out / (stem + ".stderr")).open("wb") as err:
                worker = Worker(exe, directory, err)
                try:
                    t = time.perf_counter()
                    worker.request("Willkommen an Bord!", 0)
                    warmup = time.perf_counter() - t
                    t = time.perf_counter()
                    rate, pcm = worker.request("Hört Ihr das Flüstern im Warp?", 0)
                    elapsed = time.perf_counter() - t
                    audio = len(pcm) / 4 / rate
                    filename = stem + ".wav"
                    save_wave(args.out / filename, rate, pcm)
                    row = dict(engine=engine, mode=mode, threads=threads, text="probe",
                               warmup=round(warmup, 3), seconds=round(elapsed, 3),
                               audio_seconds=round(audio, 3), rtf=round(elapsed / audio, 3),
                               file=filename)
                    with (args.out / "results.jsonl").open("a", encoding="utf-8") as f:
                        f.write(json.dumps(row) + "\n")
                    print(json.dumps(row), flush=True)
                finally:
                    worker.close()


if __name__ == "__main__":
    main()
