"""Compare Orpheus top-k implementations built from the same native source."""
import argparse
import hashlib
import json
import pathlib
import time

from benchmark_realtime import Worker, TEXTS, chunks, save_wave


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=pathlib.Path, required=True)
    p.add_argument("--baseline", type=pathlib.Path, required=True)
    p.add_argument("--candidate", type=pathlib.Path, required=True)
    p.add_argument("--out", type=pathlib.Path, required=True)
    p.add_argument("--candidate-only", action="store_true")
    args = p.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    directory = args.tts / "Engines" / "orpheus"
    texts = {**TEXTS, "kurz": "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!"}
    modes=(("candidate",args.candidate),) if args.candidate_only else (("baseline",args.baseline),("candidate",args.candidate))
    for mode, exe in modes:
        with (args.out / (mode + ".stderr")).open("wb") as err:
            worker = Worker(str(exe.resolve()), directory, err)
            try:
                start = time.perf_counter()
                worker.request("Willkommen an Bord!", 0)
                print(mode, "warmup", round(time.perf_counter() - start, 3), flush=True)
                for speaker in (0, 12):
                    for label, text in texts.items():
                        start = time.perf_counter()
                        raw = bytearray()
                        rate = 0
                        for part in chunks(text, 96):
                            hz, pcm = worker.request(part, speaker)
                            if rate and rate != hz:
                                raise ValueError("sample rate changed")
                            rate = hz
                            raw.extend(pcm)
                        elapsed = time.perf_counter() - start
                        duration = len(raw) / 4 / rate
                        filename = f"{mode}-{speaker}-{label}.wav"
                        save_wave(args.out / filename, rate, raw)
                        row = dict(mode=mode, speaker=speaker, text=label,
                                   seconds=round(elapsed, 3), audio_seconds=round(duration, 3),
                                   rtf=round(elapsed / duration, 3), file=filename,
                                   pcm_sha256=hashlib.sha256(raw).hexdigest())
                        with (args.out / "results.jsonl").open("a", encoding="utf-8") as f:
                            f.write(json.dumps(row) + "\n")
                        print(json.dumps(row), flush=True)
            finally:
                worker.close()


if __name__ == "__main__":
    main()
