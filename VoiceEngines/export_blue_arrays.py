"""Export the known BlueTTS arrays as individually inspectable, non-pickle NPY files."""
import argparse
import hashlib
import json
from pathlib import Path
import numpy as np

EXPECTED = {
    'stats': {'mean': (144,), 'std': (144,), 'normalizer_scale': (1,)},
    'uncond': {'u_text': (1, 256, 1), 'u_ref': (1, 50, 256), 'u_key': (1, 50, 256)}
}

def export(folder, output):
    output.mkdir(parents=True, exist_ok=False)
    entries = []
    for group, shapes in EXPECTED.items():
        path = folder / (group + '.npz')
        with np.load(path, allow_pickle=False) as arrays:
            if sorted(arrays.files) != sorted(shapes):
                raise ValueError('Unexpected fields in ' + path.name)
            for key, shape in shapes.items():
                a = arrays[key]
                if a.dtype.str != '<f4' or a.shape != shape or not np.isfinite(a).all():
                    raise ValueError(key)
                target = output / (group + '_' + key + '.npy')
                np.save(target, a, allow_pickle=False)
                copy = np.load(target, allow_pickle=False)
                if copy.dtype != a.dtype or copy.shape != shape or copy.tobytes() != a.tobytes():
                    raise ValueError('Round trip failed: ' + key)
                entries.append(dict(source=path.name, field=key, shape=shape, dtype=a.dtype.str,
                                    file=target.name, sha256=hashlib.sha256(target.read_bytes()).hexdigest()))
    (output / 'arrays.json').write_text(json.dumps(entries, indent=2), encoding='utf8')
    print(len(entries), 'arrays verified')

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    export(args.folder, args.output)
