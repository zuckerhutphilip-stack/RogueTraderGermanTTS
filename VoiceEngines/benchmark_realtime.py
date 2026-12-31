"""Measure the installed native voice workers without changing their models.

Usage: python benchmark_realtime.py --tts <installed TTS directory> --out <new directory>
The output contains timings and short WAVs for manual verification.
"""
import argparse
import array
import json
import math
import pathlib
import queue
import subprocess
import threading
import time
import wave

TEXTS = {
    "A": "Während der Freihändler die düsteren Korridore des imperialen Raumschiffs durchschritt, warnte ihn der Navigator vor den unberechenbaren Strömungen des Warp und dem gefährlichen Einfluss der verderbten Mächte des Chaos.",
    "B": "Beim goldenen Thron des Imperators! Glaubt Ihr wirklich, dass die Inquisition diesen abscheulichen Verrat dulden wird? Ergreift Eure Bolter, vernichtet die Ketzer und verteidigt das Imperium bis zu Eurem letzten Atemzug!",
}
ENGINES = {
    "xtts": ("Xtts.exe", [0, 17], [48, 96]),
    "orpheus": ("OrpheusVk.exe", [0, 12], [64, 96]),
    "parler": ("Parler.exe", [0, 2], [48, 64, 96]),
    "bark": ("Bark.exe", [0, 5], [12, 20]),
}


def chunks(text, limit):
    while text:
        end = min(limit, len(text))
        if end < len(text):
            split = max(text.rfind(c, 0, end) for c in ".?!;,")
            if split < min(40, limit // 2):
                split = text.rfind(" ", 0, end)
            if split > 0:
                end = split + 1
        yield text[:end].strip()
        text = text[end:]


class Worker:
    def __init__(self, exe, directory, stderr):
        self.proc = subprocess.Popen(
            [str(directory / exe), directory.name], cwd=directory,
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=stderr,
        )
        self.responses = queue.Queue()
        threading.Thread(target=self.read_loop, daemon=True).start()

    def read_exact(self, size):
        data = bytearray()
        while len(data) < size:
            part = self.proc.stdout.read(size - len(data))
            if not part:
                raise EOFError("worker terminated")
            data.extend(part)
        return data

    def read_loop(self):
        import struct
        try:
            while True:
                rate, count = struct.unpack("<ii", self.read_exact(8))
                if not 8000 <= rate <= 48000 or not 0 < count <= 48000 * 90:
                    raise ValueError(f"invalid header {rate} {count}")
                self.responses.put((rate, self.read_exact(count * 4)))
        except Exception as exc:
            self.responses.put(exc)

    def request(self, text, speaker):
        import struct
        data = text.encode("utf-8")
        self.proc.stdin.write(struct.pack("<iifi", speaker, 0, 1.0, len(data)) + data)
        self.proc.stdin.flush()
        response = self.responses.get(timeout=180)
        if isinstance(response, Exception):
            raise response
        return response

    def close(self):
        if self.proc.poll() is None:
            self.proc.kill()
        self.proc.wait()


def save_wave(path, rate, raw):
    floats = array.array("f")
    floats.frombytes(raw)
    if not all(math.isfinite(x) for x in floats):
        raise ValueError("nonfinite audio")
    peak = max((abs(x) for x in floats), default=0)
    gain = 0.95 / peak if peak else 1.0
    pcm = array.array("h", (int(max(-1, min(1, x * gain)) * 32767) for x in floats))
    with wave.open(str(path), "wb") as w:
        w.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        w.writeframes(pcm.tobytes())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--tts", type=pathlib.Path, required=True)
    parser.add_argument("--out", type=pathlib.Path, required=True)
    parser.add_argument("--engine", choices=ENGINES, action="append")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=False)
    for engine in args.engine or ENGINES:
        exe, speakers, limits = ENGINES[engine]
        with (args.out / (engine + ".stderr")).open("wb") as err:
            worker = Worker(exe, args.tts / "Engines" / engine, err)
            try:
                # The first call includes loading. Record it separately.
                t = time.perf_counter()
                worker.request("Willkommen an Bord!", speakers[0])
                print(engine, "warmup", round(time.perf_counter() - t, 3), flush=True)
                for speaker in speakers:
                    for label, text in TEXTS.items():
                        for limit in limits:
                            t = time.perf_counter()
                            first = None
                            raw = bytearray()
                            rate = 0
                            count = 0
                            for part in chunks(text, limit):
                                if not part:
                                    continue
                                hz, pcm = worker.request(part, speaker)
                                if rate and hz != rate:
                                    raise ValueError("sample rate changed")
                                rate = hz
                                raw.extend(pcm)
                                count += 1
                                if first is None:
                                    first = time.perf_counter() - t
                            elapsed = time.perf_counter() - t
                            duration = len(raw) / 4 / rate
                            stem = f"{engine}-{speaker}-{label}-{limit}"
                            save_wave(args.out / (stem + ".wav"), rate, raw)
                            row = dict(engine=engine, speaker=speaker, text=label,
                                       limit=limit, chunks=count, seconds=round(elapsed, 3),
                                       first_chunk_seconds=round(first, 3),
                                       audio_seconds=round(duration, 3),
                                       rtf=round(elapsed / duration, 3), file=stem + ".wav")
                            with (args.out / "results.jsonl").open("a", encoding="utf-8") as f:
                                f.write(json.dumps(row, ensure_ascii=False) + "\n")
                            print(json.dumps(row), flush=True)
            finally:
                worker.close()


if __name__ == "__main__":
    main()
