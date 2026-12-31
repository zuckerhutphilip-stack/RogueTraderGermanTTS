"""Measure installed file metadata without copying or hashing model weights."""
import argparse
import collections
import json
import os
from pathlib import Path

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tts", type=Path, required=True)
    p.add_argument("--out", type=Path, required=True)
    args = p.parse_args()
    seen = set()
    groups = {}
    roots = [(x.name, x) for x in sorted((args.tts / "Engines").iterdir()) if x.is_dir()]
    roots += [("voices", args.tts / "voices"), ("shared", args.tts / "Shared")]
    for name, root in roots:
        logical = unique = count = 0
        extensions = collections.Counter()
        if not root.exists():
            continue
        for directory, _, files in os.walk(root, followlinks=False):
            for file in files:
                path = Path(directory) / file
                try:
                    st = path.stat()
                except OSError:
                    continue
                logical += st.st_size
                count += 1
                extensions[path.suffix.lower()] += 1
                identity = (st.st_dev, st.st_ino) if st.st_ino else str(path)
                if identity not in seen:
                    unique += st.st_size
                    seen.add(identity)
        groups[name] = dict(files=count,logical_bytes=logical,
                            first_seen_unique_bytes=unique,extensions=dict(extensions))
    result = dict(groups=groups,logical_bytes=sum(g["logical_bytes"] for g in groups.values()),
                  unique_bytes=sum(g["first_seen_unique_bytes"] for g in groups.values()),
                  note="Shared hardlinks are attributed to the first group encountered. File size excludes filesystem overhead.")
    args.out.write_text(json.dumps(result,indent=2),encoding="utf-8")
    print("Groups",len(groups),"logical",result["logical_bytes"],"unique",result["unique_bytes"])

if __name__ == "__main__":
    main()
