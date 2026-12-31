"""Build an evidence-based snapshot from the resumable audit files."""
import argparse
import collections
import csv
import html
import json
import statistics
from pathlib import Path
from datetime import datetime

def lines(path):
    if not path.exists():
        return []
    text = path.read_text(encoding="utf-8-sig")
    rows = []
    for line in text.splitlines(keepends=True):
        if not line.strip():
            continue
        try:
            rows.append(json.loads(line))
        except json.JSONDecodeError:
            if not line.endswith(("\n", "\r")):
                break  # Writer is still appending the last record.
            raise
    return rows

def percentile(values, fraction):
    values = sorted(values)
    if not values:
        return None
    import math
    return values[max(0, math.ceil(len(values) * fraction) - 1)]

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--inventory", type=Path, required=True)
    p.add_argument("--results", type=Path, required=True)
    args = p.parse_args()
    profiles = json.loads((args.inventory / "inventory.json").read_text(encoding="utf-8-sig"))
    cases = {r["key"]: r for r in lines(args.inventory / "cases.jsonl")}
    expected = collections.Counter(r["profile"] for r in cases.values())
    attempts = lines(args.results / "results.jsonl")
    latest = {r["key"]: r for r in attempts}
    transcripts = {r["key"]: r for r in lines(args.results / "transcripts.jsonl")}
    by_profile = collections.defaultdict(list)
    for r in latest.values():
        by_profile[r["profile"]].append(r)
    with (args.results / "profiles.csv").open("w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["Profil","Modell","Varianten","Erfolgreiche Fälle","Fehlerfälle",
                    "ASR-Prüfungen","ASR-Hinweise ab 20% WER","Offene Fälle"])
        for profile in profiles:
            rows = by_profile[profile["id"]]
            good = [r for r in rows if r["ok"]]
            checks = [transcripts[r["key"]] for r in good if r["key"] in transcripts]
            w.writerow([profile["id"],profile["model"],"|".join(profile["variants"]),
                        len(good),len(rows)-len(good),len(checks),
                        sum(t["wer"] >= .2 for t in checks),expected[profile["id"]]-len(good)])
    groups = collections.defaultdict(list)
    model_by_id = {p["id"]: p["model"] for p in profiles}
    for r in latest.values():
        groups[model_by_id.get(r["profile"], "unknown")].append(r)
    table = []
    for model, rows in sorted(groups.items()):
        good = [r for r in rows if r["ok"]]
        seconds = sum(r["seconds"] for r in good)
        audio = sum(r["audio_seconds"] for r in good)
        times = [r["seconds"] for r in good]
        rtf = f"{seconds/audio:.2f}" if audio else "—"
        med = f"{statistics.median(times):.2f}" if times else "—"
        p95 = f"{percentile(times,.95):.2f}" if times else "—"
        table.append(f"<tr><td>{html.escape(model)}</td><td>{len(good)}</td><td>{len(rows)-len(good)}</td><td>{rtf}</td><td>{med}</td><td>{p95}</td></tr>")
    success = sum(r["ok"] for r in latest.values())
    percent = 100 * success / max(1,len(cases))
    result_file = args.results / "results.jsonl"
    last_write = datetime.fromtimestamp(result_file.stat().st_mtime) if result_file.exists() else None
    last_key = attempts[-1]["key"] if attempts else "—"
    next_key = next((key for key in cases if key not in latest or not latest[key]["ok"]), "—")
    summary = dict(created=datetime.now().isoformat(timespec="seconds"),profiles=len(profiles),
                   planned=len(cases),successful=success,failed=len(latest)-success,
                   pending=len(cases)-len(latest),asr_checked=len(transcripts),
                   last_saved=last_write.isoformat(timespec="seconds") if last_write else None,
                   last_case=last_key,next_open_case=next_key)
    (args.results / "summary.json").write_text(json.dumps(summary,indent=2),encoding="utf-8")
    page = f"""<!doctype html><html lang="de"><meta charset="utf-8"><meta http-equiv="refresh" content="30"><title>TTS-Prüfung</title>
<style>body{{font:16px system-ui;max-width:1000px;margin:32px auto;padding:0 20px;color:#213043}}
table{{border-collapse:collapse;width:100%}}td,th{{padding:8px;text-align:left;border-bottom:1px solid #ddd}}
.track{{background:#e2e8f0;height:22px;border-radius:6px;overflow:hidden}}.bar{{background:#268364;height:100%}}</style>
<h1>Sprachprüfung</h1><p>Stand {summary['created']}</p><div class="track"><div class="bar" style="width:{percent:.2f}%"></div></div>
<p>{success} von {len(cases)} Fällen erfolgreich ({percent:.2f}%). Fehler {summary['failed']}, noch offen {summary['pending']}.
{len(transcripts)} automatische Wortprüfungen.</p>
<p>Zuletzt gespeichert {last_write.strftime('%d.%m.%Y %H:%M:%S') if last_write else 'noch keine Daten'}<br>
Letzter Fall <code>{html.escape(last_key)}</code><br>
Nächster offener Fall <code>{html.escape(next_key)}</code></p>
<p>Ein Fall kann bei langsamen Systemen mehrere Minuten dauern. Der Balken zählt abgeschlossene Fälle und bewegt sich während einer Synthese nicht.</p>
<p>Die Messung verwendet den Sprachdienst der installierten Mod bei parallel laufendem Spiel. Sie misst keine Bildrate und keine durch das Spiel ausgelösten Dialoge. RTF ist Gesamtzeit geteilt durch Audiodauer. Einzelne Fälle erlauben keine belastbare Qualitätsbewertung.</p>
<table><thead><tr><th>Modell</th><th>Erfolg</th><th>Fehler</th><th>RTF</th><th>Median s</th><th>P95 s</th></tr></thead><tbody>{''.join(table)}</tbody></table>
<p>Die CSV enthält den Stand je Profil. Worterkennung und Signalwerte liefern Hinweise. Aussprache, Natürlichkeit und Emotionen benötigen weitere Prüfungen.</p></html>"""
    (args.results / "bericht.html").write_text(page, encoding="utf-8")
    print(json.dumps(summary,ensure_ascii=False))

if __name__ == "__main__":
    main()
