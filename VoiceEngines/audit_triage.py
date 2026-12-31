"""Summarize measured timings and flag samples for review without judging quality."""
import argparse
import collections
import csv
import html
import json
import statistics
from pathlib import Path
from audit_report import lines, percentile

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--inventory", type=Path, required=True)
    p.add_argument("--results", type=Path, required=True)
    args = p.parse_args()
    profiles = {x["id"]: x for x in json.loads(
        (args.inventory/"inventory.json").read_text(encoding="utf-8-sig"))}
    cases = {x["key"]: x for x in lines(args.inventory/"cases.jsonl")}
    results = {x["key"]: x for x in lines(args.results/"results.jsonl")}
    asr = {x["key"]: x for x in lines(args.results/"transcripts.jsonl")}
    groups = collections.defaultdict(list)
    review = []
    for key, row in results.items():
        if not row["ok"] or key not in cases:
            continue
        groups[profiles[row["profile"]]["model"]].append(row)
        reasons = []
        if row.get("clipped_samples", 0):
            reasons.append("clipping")
        if row.get("quiet_fraction", 0) > .55:
            reasons.append("high_quiet_fraction")
        if key in asr and asr[key]["wer"] >= .2:
            reasons.append("asr_word_difference")
        if row["audio_seconds"] < .8:
            reasons.append("very_short_audio")
        if reasons:
            review.append(dict(key=key,profile=row["profile"],file=row["file"],
                reasons=reasons,wer=asr.get(key,{}).get("wer"),
                text=cases[key]["text"],audio_seconds=row["audio_seconds"]))
    cards=[]
    scale=max((max(r["seconds"] for r in rows) for rows in groups.values()),default=1)
    with (args.results/"performance.csv").open("w",encoding="utf-8-sig",newline="") as f:
        w=csv.writer(f,delimiter=";")
        w.writerow(["Modell","Fälle","Profile","Median Sekunden","P95 Sekunden",
                    "Maximum Sekunden","RTF gewichtet","Unter 1 s vollständig",
                    "Erste Ausgabe Median s","Gestreamte Fälle"])
        for model, rows in sorted(groups.items()):
            times=[r["seconds"] for r in rows]
            audio=sum(r["audio_seconds"] for r in rows)
            w.writerow([model,len(rows),len({r["profile"] for r in rows}),
                        round(statistics.median(times),3),round(percentile(times,.95),3),
                        round(max(times),3),round(sum(times)/audio,3) if audio else "",
                        sum(t<1 for t in times),
                        round(statistics.median(r["first_chunk_seconds"] for r in rows),3),
                        sum(r.get("streamed",False) for r in rows)])
            med=statistics.median(times)
            p95=percentile(times,.95)
            cards.append(f"<section><h2>{html.escape(model)}</h2>"
                f"<p>{len(rows)} Fälle · {sum(t<1 for t in times)} vollständig unter 1 s</p>"
                f"<p>Median {med:.2f} s</p><div class='bar' style='width:{100*med/scale:.2f}%'></div>"
                f"<p>P95 {p95:.2f} s</p><div class='bar p95' style='width:{100*p95/scale:.2f}%'></div></section>")
    with (args.results/"performance-by-sentence.csv").open("w",encoding="utf-8-sig",newline="") as f:
        w=csv.writer(f,delimiter=";")
        w.writerow(["Modell","Satzgruppe","Fälle","Median Sekunden","P95 Sekunden",
                    "Maximum Sekunden","RTF gewichtet","Unter 1 s vollständig"])
        for model, rows in sorted(groups.items()):
            by_sentence=collections.defaultdict(list)
            for r in rows:
                by_sentence[cases[r["key"]]["sentence"]].append(r)
            for sentence, samples in sorted(by_sentence.items()):
                times=[r["seconds"] for r in samples]
                audio=sum(r["audio_seconds"] for r in samples)
                w.writerow([model,sentence,len(samples),round(statistics.median(times),3),
                            round(percentile(times,.95),3),round(max(times),3),
                            round(sum(times)/audio,3) if audio else "",sum(t<1 for t in times)])
    with (args.results/"review-queue.jsonl").open("w",encoding="utf-8") as f:
        for row in review:
            f.write(json.dumps(row,ensure_ascii=False)+"\n")
    page="""<!doctype html><html lang="de"><meta charset="utf-8"><title>Leistungsübersicht</title>
<style>body{font:16px system-ui;max-width:800px;margin:32px auto;padding:0 20px;color:#213043}
section{padding:16px 24px;margin:16px 0;background:#f1f5f9;border-radius:12px}
.bar{height:16px;background:#277f69;border-radius:4px;min-width:2px}.p95{background:#bd7032}</style>
<h1>Leistungsübersicht</h1><p>Vollständige Generierungszeit inklusive Sprachverarbeitung und gegebenenfalls Modellstart. 
Die Balken haben eine gemeinsame Zeitskala. P95 bezeichnet das 95. Perzentil.</p>"""+''.join(cards)+"""
<p><a href="performance-by-sentence.csv">Messwerte je Satzgruppe</a> ·
<a href="performance.csv">Gesamttabelle</a> · <a href="profiles.csv">Profile</a></p>
<p>Die Messung bewertet Geschwindigkeit und Signalhinweise. Aussprache, Natürlichkeit und Emotionen benötigen gesonderte Prüfung.</p></html>"""
    (args.results/"leistung.html").write_text(page,encoding="utf-8")
    print("Models",len(groups),"review hints",len(review),"completed",sum(map(len,groups.values())))

if __name__ == "__main__":
    main()
