"""Compare installed workers with a separately built CrispASR revision."""
import argparse
import json
import os
import pathlib
import time

from benchmark_realtime import Worker, TEXTS, chunks, save_wave

VALIDATION_TEXTS = {
    "V1": "Der Maschinist prüfte die Kühlleitungen, während die Brücke schweigend auf den Funkruf wartete.",
    "V2": "Habt Ihr das Signal empfangen? Bereitet die Mannschaft vor, bevor wir den Orbit verlassen!",
}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--tts", type=pathlib.Path, required=True)
    parser.add_argument("--build", type=pathlib.Path, required=True)
    parser.add_argument("--out", type=pathlib.Path, required=True)
    parser.add_argument("--engine", choices=("bark", "orpheus", "parler"), action="append")
    parser.add_argument("--cuda", action="store_true", help="Use the separately built CUDA workers")
    parser.add_argument("--only-new", action="store_true", help="Reuse prior installed-worker measurements")
    parser.add_argument("--only-installed", action="store_true", help="Measure only the installed worker")
    parser.add_argument("--quick", action="store_true", help="Use the short text and sentence A")
    parser.add_argument("--all-parler", action="store_true", help="Test all four Parler voice presets")
    parser.add_argument("--program", help="Override the candidate executable filename")
    parser.add_argument("--validation", action="store_true", help="Use independent validation sentences")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    engines = {
        "bark": ("Bark.exe", "TestBark.exe", (0, 5), 20),
        "orpheus": ("OrpheusVk.exe", "TestOrpheus.exe", (0, 12), 96),
        "parler": ("Parler.exe", "TestParler.exe", (0, 2), 64),
    }
    texts = {"kurz": "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!", **TEXTS}
    if args.validation:
        texts = VALIDATION_TEXTS
    for engine in args.engine or engines:
        old, new, speakers, limit = engines[engine]
        if engine == "parler" and args.all_parler:
            speakers = (0, 1, 2, 3)
        directory = args.tts / "Engines" / engine
        os.environ["PATH"] = str(directory) + os.pathsep + os.environ.get("PATH", "")
        if args.cuda:
            new = {"bark": "BarkCuda.exe", "orpheus": "OrpheusCuda.exe", "parler": "ParlerCuda.exe"}[engine]
        if args.program:
            new = args.program
        revisions = [("current", args.build / new)]
        if not args.only_new:
            revisions.insert(0, ("installed", directory / old))
        if args.only_installed:
            revisions = [("installed", directory / old)]
        for revision, exe in revisions:
            with (args.out / f"{engine}-{revision}.stderr").open("wb") as err:
                worker = Worker(exe, directory, err)
                try:
                    start = time.perf_counter()
                    worker.request("Willkommen an Bord!", speakers[0])
                    print(engine, revision, "warmup", round(time.perf_counter() - start, 2), flush=True)
                    for speaker in speakers:
                        for label, text in texts.items():
                            if args.quick and label == "B":
                                continue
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
                            filename = f"{engine}-{revision}-{speaker}-{label}.wav"
                            save_wave(args.out / filename, rate, raw)
                            row = dict(engine=engine, revision=revision, speaker=speaker,
                                       text=label, seconds=round(elapsed, 3),
                                       first_chunk_seconds=round(first, 3), audio_seconds=round(duration, 3),
                                       rtf=round(elapsed / duration, 3), file=filename)
                            with (args.out / "results.jsonl").open("a", encoding="utf-8") as out:
                                out.write(json.dumps(row) + "\n")
                            print(json.dumps(row), flush=True)
                finally:
                    worker.close()


if __name__ == "__main__":
    main()
