"""Stage checksum-verified Windows add-ons in a separate audit directory."""
import argparse
import hashlib
import json
import shutil
import urllib.request
import zipfile
from pathlib import Path

NAMES=('kittentts','omnivoice','voxcpm','audio8','bluetts','libra-tts','ming')
def get(url):
    req=urllib.request.Request(url,headers={'User-Agent':'RogueTraderGermanTTS-local-audit'})
    return urllib.request.urlopen(req,timeout=90)
def read(url):
    with get(url) as f:return f.read()
def main():
    p=argparse.ArgumentParser()
    p.add_argument('--out',type=Path,required=True)
    a=p.parse_args()
    a.out.mkdir(parents=True,exist_ok=True)
    for name in NAMES:
        dest=a.out/name
        if (dest/'staged.json').exists():continue
        rel=json.loads(read(f'https://api.github.com/repos/Subtitld/addon-{name}/releases/latest'))
        asset=next(x for x in rel['assets'] if x['name'].endswith('windows-x86_64.zip'))
        checksum=next(x for x in rel['assets'] if x['name']==asset['name']+'.sha256')
        expected=read(checksum['browser_download_url']).decode().split()[0].lower()
        archive=a.out/(asset['name']+'.part')
        if shutil.disk_usage(a.out).free < 10*1024**3+asset['size']+256*1024**2:
            raise RuntimeError('10 GiB reserve would be crossed')
        with get(asset['browser_download_url']) as src, archive.open('wb') as out:
            shutil.copyfileobj(src,out)
        digest=hashlib.file_digest(archive.open('rb'),'sha256').hexdigest() if hasattr(hashlib,'file_digest') else hashlib.sha256(archive.read_bytes()).hexdigest()
        if digest!=expected:raise ValueError(f'{name}: checksum mismatch')
        dest.mkdir(exist_ok=True)
        with zipfile.ZipFile(archive) as z:
            for entry in z.infolist():
                target=(dest/entry.filename).resolve()
                if not target.is_relative_to(dest.resolve()):raise ValueError('Unsafe archive path')
            z.extractall(dest)
        manifest=json.loads((dest/'manifest.json').read_text(encoding='utf-8-sig'))
        (dest/'staged.json').write_text(json.dumps(dict(release=rel['tag_name'],sha256=digest,manifest=manifest),ensure_ascii=False,indent=2),encoding='utf-8')
        archive.unlink()  # Only this newly downloaded, verified temporary archive.
        print(name,rel['tag_name'],'verified',flush=True)
if __name__=='__main__':main()
