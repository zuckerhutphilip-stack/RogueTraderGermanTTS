"""Screen audit WAVs with local ASR. Recognition errors require human review."""
import argparse
import collections
import json
import re
import statistics
from pathlib import Path

def words(text):
    return re.findall(r"[^\W_]+", text.casefold(), re.UNICODE)

def distance(a, b):
    row = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        nxt = [i]
        for j, y in enumerate(b, 1):
            nxt.append(min(nxt[-1] + 1, row[j] + 1, row[j-1] + (x != y)))
        row = nxt
    return row[-1]

def read_lines(path):
    with path.open(encoding="utf-8-sig") as f:
        for line in f:
            if line.strip():
                yield json.loads(line)

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--cases", type=Path, required=True)
    p.add_argument("--results", type=Path, required=True)
    p.add_argument("--model", type=Path, required=True, help="Local faster-whisper model directory")
    p.add_argument("--limit", type=int, default=0, help="Maximum new files; 0 means all")
    p.add_argument("--stop-on-game", action="store_true", help="Pause analysis if the game starts")
    args = p.parse_args()
    from faster_whisper import WhisperModel
    model = WhisperModel(str(args.model), device="cpu", compute_type="int8",
                         cpu_threads=2, local_files_only=True)
    cases = {c["key"]: c for c in read_lines(args.cases)}
    out = args.results / "transcripts.jsonl"
    done = {r["key"] for r in read_lines(out)} if out.exists() else set()
    count = 0
    with out.open("a", encoding="utf-8") as f:
        for r in read_lines(args.results / "results.jsonl"):
            if not r["ok"] or r["key"] in done:
                continue
            if args.stop_on_game:
                import psutil
                if any((p.info["name"] or "").lower() == "wh40krt.exe"
                       for p in psutil.process_iter(["name"])):
                    print("Game running; analysis paused")
                    break
            c = cases[r["key"]]
            try:
                segments, info = model.transcribe(str(args.results / r["file"]), language="de",
                    beam_size=3, temperature=0, condition_on_previous_text=False)
                transcript = " ".join(s.text.strip() for s in segments)
            except Exception as exc:
                with (args.results / "transcript-errors.jsonl").open("a",encoding="utf-8") as errors:
                    errors.write(json.dumps(dict(key=r["key"],error=str(exc)),ensure_ascii=False)+"\n")
                continue
            ref, hyp = words(c["text"]), words(transcript)
            edits = distance(ref, hyp)
            row = dict(key=r["key"], profile=r["profile"], reference=c["text"],
                       transcript=transcript, word_edits=edits, reference_words=len(ref),
                       wer=edits / max(1, len(ref)), language=info.language,
                       note="ASR screening only; not a verified pronunciation or emotion judgment")
            f.write(json.dumps(row, ensure_ascii=False) + "\n")
            f.flush()
            count += 1
            if args.limit and count >= args.limit:
                break
    print("New transcripts:", count)

if __name__ == "__main__":
    main()
