"""Sample game and audit process-tree resources without changing either process."""
import argparse
import json
import subprocess
import time
from datetime import datetime, timezone
from pathlib import Path
import psutil

def tree(root):
    try:
        return [root, *root.children(recursive=True)]
    except psutil.Error:
        return [root]

def usage(procs):
    cpu = ram = read = written = 0
    for proc in {p.pid: p for p in procs}.values():
        try:
            t = proc.cpu_times()
            cpu += t.user + t.system
            ram += proc.memory_info().rss
            io = proc.io_counters()
            read += io.read_bytes
            written += io.write_bytes
        except psutil.Error:
            pass
    return dict(cpu_seconds=cpu, working_set_bytes=ram, read_bytes=read, write_bytes=written)

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--interval", type=float, default=5)
    args = p.parse_args()
    missing = 0
    with args.out.open("a",encoding="utf-8") as f:
        while missing < 3:
            game, audit = [], []
            for proc in psutil.process_iter(["name","cmdline"]):
                try:
                    name = (proc.info["name"] or "").lower()
                    cmd = " ".join(proc.info["cmdline"] or [])
                    if name == "wh40krt.exe":
                        game.extend(tree(proc))
                    elif name == "dotnet.exe" and "AuditRunner.dll" in cmd:
                        audit.extend(tree(proc))
                except psutil.Error:
                    pass
            missing = 0 if game else missing + 1
            gpu = None
            try:
                s = subprocess.check_output(["nvidia-smi",
                    "--query-gpu=utilization.gpu,memory.used,memory.free,temperature.gpu",
                    "--format=csv,noheader,nounits"],text=True,timeout=4,
                    creationflags=subprocess.CREATE_NO_WINDOW).splitlines()[0]
                values = [float(x.strip()) for x in s.split(",")]
                gpu = dict(zip(("util_percent","used_mib","free_mib","temperature_c"), values))
            except (OSError,ValueError,subprocess.SubprocessError):
                pass
            row = dict(time=datetime.now(timezone.utc).isoformat(),game=usage(game),
                       audit=usage(audit),gpu=gpu,system_ram_available=psutil.virtual_memory().available,
                       system_cpu_percent=psutil.cpu_percent(),game_visible=bool(game))
            f.write(json.dumps(row)+"\n")
            f.flush()
            time.sleep(max(1,args.interval))

if __name__ == "__main__":
    main()
