"""Probe the staged German Kokoro weights through the local CrispASR runtime."""
import argparse
import ctypes as c
import json
import os
from pathlib import Path
import time
import wave


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--bin", type=Path, required=True)
    p.add_argument("--models", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    a = p.parse_args()
    a.out.mkdir(parents=True, exist_ok=True)
    dll_dir = os.add_dll_directory(str(a.bin.resolve()))
    lib = c.CDLL(str((a.bin / "crispasr.dll").resolve()))

    def api(name, result, *args):
        f = getattr(lib, name)
        f.restype, f.argtypes = result, list(args)
        return f

    ptr, string, integer = c.c_void_p, c.c_char_p, c.c_int
    open_session = api("crispasr_session_open_explicit", ptr, string, string, integer)
    set_language = api("crispasr_session_set_source_language", integer, ptr, string)
    set_voice = api("crispasr_session_set_voice", integer, ptr, string, string)
    synth = api("crispasr_session_synthesize", c.POINTER(c.c_float), ptr, string, c.POINTER(integer))
    free = api("crispasr_pcm_free", None, ptr)
    close = api("crispasr_session_close", None, ptr)
    model = a.models / "kokoro-de-hui-base-q8_0.gguf"
    session = open_session(os.fsencode(model.resolve()), b"kokoro", 2)
    if not session:
        raise RuntimeError("Kokoro session could not be opened")
    results = []
    try:
        if set_language(session, b"de") != 0:
            raise RuntimeError("German language setting failed")
        for voice in ("df_eva", "dm_bernd", "df_victoria", "dm_martin"):
            path = a.models / f"kokoro-voice-{voice}.gguf"
            if set_voice(session, os.fsencode(path.resolve()), None) != 0:
                results.append(dict(voice=voice, error="voice rejected"))
                continue
            n = integer()
            start = time.perf_counter()
            pcm = synth(session, "Hört Ihr das Flüstern im Warp? Bleibt dicht bei mir!".encode(), c.byref(n))
            elapsed = time.perf_counter() - start
            if not pcm or n.value <= 0:
                results.append(dict(voice=voice, error="no audio", seconds=elapsed))
                continue
            try:
                samples = (c.c_float * n.value).from_address(c.addressof(pcm.contents))
                import array
                data = array.array("h", (max(-32768, min(32767, round(x * 32767))) for x in samples))
                with wave.open(str(a.out / f"{voice}.wav"), "wb") as w:
                    w.setparams((1, 2, 24000, 0, "NONE", "not compressed"))
                    w.writeframes(data.tobytes())
                results.append(dict(voice=voice, seconds=elapsed, samples=n.value,
                                    duration=n.value / 24000))
            finally:
                free(c.cast(pcm, ptr))
    finally:
        close(session)
        dll_dir.close()
        (a.out / "probe.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
