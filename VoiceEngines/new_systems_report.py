"""Create a refreshable report for the separate staged systems."""
import argparse,html,json,statistics
from pathlib import Path
from audit_report import lines,percentile
p=argparse.ArgumentParser();p.add_argument('--root',type=Path,required=True);a=p.parse_args()
r=a.root; out=r/'Results';out.mkdir(exist_ok=True)
cases=lines(r/'Inventory/cases.jsonl')
results={x['key']:x for x in lines(out/'results.jsonl')}
smoke={x['key']:x for x in lines(r/'SmokeLongResults/results.jsonl')}
state=json.loads((r/'state.json').read_text(encoding='utf-8')) if (r/'state.json').exists() else {}
trans={x['key']:x for x in lines(out/'transcripts.jsonl')}
rows=[]
for model in sorted({c['audit_model'] for c in cases}):
    cc=[c for c in cases if c['audit_model']==model]
    good=[results[c['key']] for c in cc if results.get(c['key'],{}).get('ok')]
    ss=[x for x in smoke.values() if x.get('model')==model and x.get('ok')]
    first=[x['first_chunk_seconds'] for x in good]
    if not first:first=[x['first_chunk_seconds'] for x in ss]
    med=f'{statistics.median(first):.2f}' if first else '—'
    p95=f'{percentile(first,.95):.2f}' if first else '—'
    fast=sum(x<=2 for x in first)
    rows.append(f'<tr><td>{html.escape(model)}</td><td>{len({c["profile"] for c in cc})}</td><td>{len(good)}/{len(cc)}</td><td>{med}</td><td>{p95}</td><td>{fast}/{len(first)}</td></tr>')
good=sum(bool(x.get('ok')) for x in results.values())
bad=sum(not x.get('ok') for x in results.values())
page=f"""<!doctype html><html lang="de"><meta charset="utf-8"><meta http-equiv="refresh" content="30"><title>Neue Sprachsysteme</title>
<style>body{{font:16px system-ui;max-width:950px;margin:32px auto;padding:0 20px;color:#213043}}td,th{{padding:9px;text-align:left;border-bottom:1px solid #ccc}}table{{border-collapse:collapse;width:100%}}section{{background:#e8f4ef;padding:16px;border-radius:10px}}</style>
<h1>Neue Sprachsysteme</h1><section><strong>{html.escape(state.get('phase','Vorbereitung'))}</strong><p>{html.escape(state.get('detail',''))}</p></section>
<p>{good} von {len(cases)} neutralen Fällen erfolgreich, {bad} zuletzt fehlgeschlagen. {len(trans)} automatische Wortprüfungen.</p>
<table><tr><th>System</th><th>Profile</th><th>Erfolg</th><th>Median bis Audio s</th><th>P95 s</th><th>Bis 2 s</th></tr>{''.join(rows)}</table>
<p>Solange keine vollständigen Fälle vorliegen, zeigen die Zeitspalten die Anbindungsproben. Zeiten umfassen die Sprachverarbeitung. Fehlendes Streaming bedeutet Ausgabe erst nach Erzeugung des Abschnitts.</p>
<p>Die Profile sind technische Vorlagen. Eigenständigkeit, deutsche Aussprache und Emotionen sind dadurch noch nicht bestätigt. Libra-Sprechstile sind gesondert zu prüfen. Audio8 wurde auf Wunsch ausgeschlossen. Keine Änderung der installierten Mod.</p></html>"""
(out/'bericht.html').write_text(page,encoding='utf-8')
