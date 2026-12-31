"""Compare first-chunk latency and total time for isolated streaming trials."""
import argparse
import csv
import html
import statistics
from pathlib import Path
from audit_report import lines, percentile

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--stage",type=Path,required=True)
    args=p.parse_args()
    cases={r["key"]:r for r in lines(args.stage/"latency-cases.jsonl")}
    baseline={r["key"]:r for r in lines(args.stage/"PilotResults/results.jsonl") if r["ok"]}
    table=[]
    cards=[]
    for folder in sorted(args.stage.glob("Latency-*")):
        rows=[r for r in lines(folder/"results.jsonl") if r["ok"] and r["key"] in cases]
        for model in ("scyllasband","chatterbox"):
            for sentence in ("short","medium","long"):
                samples=[r for r in rows if r["profile"].startswith(model+"_") and cases[r["key"]]["sentence"]==sentence]
                if not samples:
                    continue
                first=[r["first_chunk_seconds"] for r in samples]
                full=[r["seconds"] for r in samples]
                original=[baseline[r["key"]]["seconds"] for r in samples if r["key"] in baseline]
                rtf=sum(full)/sum(r["audio_seconds"] for r in samples)
                table.append([folder.name,model,sentence,len(samples),round(statistics.median(first),3),
                    round(percentile(first,.95),3),round(statistics.median(full),3),
                    round(statistics.median(original),3) if original else "",
                    round(rtf,3),sum(r.get("streamed",False) for r in samples)])
    with (args.stage/"latency-comparison.csv").open("w",encoding="utf-8-sig",newline="") as f:
        w=csv.writer(f,delimiter=";")
        w.writerow(["Abschnittsgrenze","Modell","Satz","Fälle","Erster Abschnitt Median s",
                    "Erster Abschnitt P95 s","Gesamt Median s","Original Gesamt Median s","RTF","Gestreamt"])
        w.writerows(table)
    for row in table:
        cards.append("<tr>"+"".join("<td>"+html.escape(str(x))+"</td>" for x in row)+"</tr>")
    page="""<!doctype html><html lang="de"><meta charset="utf-8"><title>Wartezeitvergleich</title>
<style>body{font:15px system-ui;max-width:1100px;margin:32px auto;padding:0 20px;color:#213043}
table{border-collapse:collapse;width:100%}td,th{padding:7px;border-bottom:1px solid #ddd;text-align:left}</style>
<h1>Wartezeit bis zum ersten Abschnitt</h1><p>Getrennte Testfassung, zwei Stimmen je Modell und drei Texte.
Die Zeit misst den ersten bereitgestellten Audioabschnitt einschließlich Verarbeitung und gegebenenfalls Modellstart.
Die tatsächliche Wiedergabe im Spiel wurde nicht gemessen. Kürzere Abschnitte können Klang und Prosodie verändern.</p>
<table><thead><tr><th>Grenze</th><th>Modell</th><th>Text</th><th>Fälle</th><th>Erster Median</th><th>Erster P95</th>
<th>Gesamt</th><th>Original gesamt</th><th>RTF</th><th>Gestreamt</th></tr></thead><tbody>"""+''.join(cards)+"</tbody></table></html>"
    (args.stage/"latency-vergleich.html").write_text(page,encoding="utf-8")
    print("Summaries:",len(table))

if __name__=="__main__":
    main()
