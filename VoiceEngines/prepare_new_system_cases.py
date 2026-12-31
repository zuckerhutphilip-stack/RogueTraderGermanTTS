"""Build test cases for staged profiles, preserving the mod's common texts."""
import argparse,json
from pathlib import Path
from audit_inventory import SENTENCES
p=argparse.ArgumentParser()
p.add_argument('--root',type=Path,required=True)
p.add_argument('--systems',nargs='+',required=True)
a=p.parse_args()
out=a.root/'Inventory';out.mkdir(exist_ok=True)
profiles=[]; cases=[]
for name in a.systems:
    rows=json.loads((a.root/'Runtime'/'Engines'/name/'profiles.json').read_text(encoding='utf-8-sig'))['profiles']
    for row in rows:
        profile=dict(id=row['id'],model=row['model'],variants=[],gender_hint=row['gender_hint'])
        profiles.append(profile)
        for sentence,text in SENTENCES.items():
            cases.append(dict(key=row['id']+'|neutral|'+sentence,profile=row['id'],emotion='neutral',
                              sentence=sentence,text=text,audit_model=row['model'],audit_gpu=False))
(out/'inventory.json').write_text(json.dumps(profiles,ensure_ascii=False,indent=2),encoding='utf-8')
(out/'cases.jsonl').write_text(''.join(json.dumps(c,ensure_ascii=False)+'\n' for c in cases),encoding='utf-8')
first={}
for c in cases:
    first.setdefault(c['audit_model'],c['profile'])
smoke=[c for c in cases if first[c['audit_model']]==c['profile'] and c['sentence'] in ('short','medium')]
(out/'smoke.jsonl').write_text(''.join(json.dumps(c,ensure_ascii=False)+'\n' for c in smoke),encoding='utf-8')
print(len(profiles),'profiles;',len(cases),'cases;',len(smoke),'smoke cases')
