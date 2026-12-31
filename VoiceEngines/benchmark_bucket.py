"""Compare the native opt-in KV bucket paths with their default paths."""
import argparse
import hashlib
import json
import os
import pathlib
import time

from benchmark_realtime import Worker, TEXTS, chunks, save_wave


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=pathlib.Path, required=True)
    p.add_argument("--out", type=pathlib.Path, required=True)
    p.add_argument("--engine", choices=("orpheus","parler"))
    args = p.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    for engine, exe, flag, speakers in (
        ("orpheus", "OrpheusVk.exe", "CRISPASR_ORPHEUS_BUCKET", (0, 12)),
        ("parler", "Parler.exe", "CRISPASR_PARLER_BUCKET", (0, 2)),
    ):
        if args.engine and engine!=args.engine:
            continue
        directory = args.tts / "Engines" / engine
        os.environ["PATH"] = str(directory) + os.pathsep + os.environ.get("PATH", "")
        for mode in ("default", "bucket"):
            os.environ[flag] = "1" if mode == "bucket" else "0"
            with (args.out / f"{engine}-{mode}.stderr").open("wb") as err:
                worker = Worker(exe, directory, err)
                try:
                    worker.request("Willkommen an Bord!", 0)
                    for speaker in speakers:
                        for label, text in (("kurz", "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir."), ("A", TEXTS["A"])):
                            start = time.perf_counter()
                            raw = bytearray()
                            rate = 0
                            first = None
                            for part in chunks(text, 64):
                                hz, pcm = worker.request(part, speaker)
                                if rate and hz != rate:
                                    raise ValueError("sample rate changed")
                                rate = hz
                                raw.extend(pcm)
                                if first is None:
                                    first = time.perf_counter() - start
                            elapsed = time.perf_counter() - start
                            audio = len(raw) / 4 / rate
                            filename = f"{engine}-{mode}-{speaker}-{label}.wav"
                            save_wave(args.out / filename, rate, raw)
                            row = dict(engine=engine, mode=mode, speaker=speaker, text=label,
                                       seconds=round(elapsed, 3), first_chunk_seconds=round(first, 3),
                                       audio_seconds=round(audio, 3), rtf=round(elapsed / audio, 3),
                                       pcm_sha256=hashlib.sha256(raw).hexdigest(), file=filename)
                            with (args.out / "results.jsonl").open("a", encoding="utf-8") as f:
                                f.write(json.dumps(row) + "\n")
                            print(json.dumps(row), flush=True)
                finally:
                    worker.close()


if __name__ == "__main__":
    main()
