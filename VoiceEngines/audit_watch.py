"""Refresh local audit reports and screen finished WAVs once the game closes."""
import argparse
import os
import subprocess
import sys
import time
from pathlib import Path
import psutil

def game_running():
    return any((p.info["name"] or "").lower() == "wh40krt.exe"
               for p in psutil.process_iter(["name"]))

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--root", type=Path, required=True)
    p.add_argument("--asr-tools", type=Path, required=True)
    p.add_argument("--asr-model", type=Path, required=True)
    args = p.parse_args()
    scripts = Path(__file__).resolve().parent
    pairs = [(args.root / "Inventory-v4", args.root / "Results"),
             (args.root / "Experimental/Inventory", args.root / "Experimental/PilotResults")]
    env = dict(os.environ, PYTHONDONTWRITEBYTECODE="1", HF_HUB_OFFLINE="1",
               PYTHONPATH=str(args.asr_tools), OMP_NUM_THREADS="2", OPENBLAS_NUM_THREADS="2")
    def report():
        for inventory, results in pairs:
            subprocess.run([sys.executable,str(scripts/"audit_report.py"),"--inventory",str(inventory),
                            "--results",str(results)],check=True,env=env)
    missing = 0
    while missing < 3:
        missing = 0 if game_running() else missing + 1
        report()
        time.sleep(60)
    for inventory, results in pairs:
        if game_running() or psutil.disk_usage(str(args.root.anchor)).free < 10 * 1024**3:
            break
        subprocess.run([sys.executable,str(scripts/"audit_analyze.py"),
                        "--cases",str(inventory/"cases.jsonl"),"--results",str(results),
                        "--model",str(args.asr_model),"--stop-on-game"],check=True,env=env)
    report()

if __name__ == "__main__":
    main()
