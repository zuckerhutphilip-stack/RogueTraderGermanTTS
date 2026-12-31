"""Optional offline word check for the WAVs created by the speed benchmarks.

Requires faster-whisper and a local converted Whisper model. Recognition errors
are possible, so this is a screening measurement, not a listening test.
"""
import argparse
import json
import pathlib
import re
from faster_whisper import WhisperModel
from benchmark_realtime import TEXTS
from benchmark_revisions import VALIDATION_TEXTS


def words(text):
    return re.findall(r"[^\W\d_]+", text.casefold(), re.UNICODE)


def distance(a, b):
    row = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        new = [i]
        for j, y in enumerate(b, 1):
            new.append(min(new[-1] + 1, row[j] + 1, row[j - 1] + (x != y)))
        row = new
    return row[-1]


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--model", type=pathlib.Path, required=True)
    p.add_argument("--dir", type=pathlib.Path, required=True)
    args = p.parse_args()
    model = WhisperModel(str(args.model), device="cpu", compute_type="int8",
                         cpu_threads=4, local_files_only=True)
    refs = {**TEXTS, **VALIDATION_TEXTS, "kurz": "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!"}
    with (args.dir / "transcripts.jsonl").open("w", encoding="utf-8") as out:
        for line in (args.dir / "results.jsonl").read_text(encoding="utf-8").splitlines():
            row = json.loads(line)
            segments, _ = model.transcribe(str(args.dir / row["file"]), language="de",
                                            beam_size=3, temperature=0,
                                            condition_on_previous_text=False)
            transcript = " ".join(s.text.strip() for s in segments)
            reference = words(refs[row["text"]])
            wer = distance(reference, words(transcript)) / max(1, len(reference))
            result = dict(file=row["file"], wer=round(wer, 3), transcript=transcript)
            out.write(json.dumps(result, ensure_ascii=False) + "\n")
            out.flush()
            print(row["file"], round(wer, 3), flush=True)


if __name__ == "__main__":
    main()
