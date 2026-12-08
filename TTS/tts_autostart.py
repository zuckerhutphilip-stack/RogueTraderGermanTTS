"""Run the unchanged TTS server while its owning Windows game process lives."""
import ctypes
from ctypes import wintypes
import os
from pathlib import Path
import runpy
import sys
import threading
import traceback

root = Path(__file__).resolve().parent
with (root / 'tts_autostart.log').open('w', encoding='utf-8', buffering=1) as log:
    sys.stdout = sys.stderr = log
    try:
        kernel = ctypes.WinDLL('kernel32', use_last_error=True)
        kernel.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
        kernel.OpenProcess.restype = wintypes.HANDLE
        kernel.WaitForSingleObject.argtypes = [wintypes.HANDLE, wintypes.DWORD]
        kernel.WaitForSingleObject.restype = wintypes.DWORD
        handle = kernel.OpenProcess(0x00100000, False, int(sys.argv[1]))
        if not handle:
            raise ctypes.WinError(ctypes.get_last_error())
        def watch():
            result = kernel.WaitForSingleObject(handle, 0xffffffff)
            print(f'[AUTOSTART] Game process wait ended: {result}', flush=True)
            os._exit(0 if result == 0 else 1)
        threading.Thread(target=watch, daemon=True).start()
        print('[AUTOSTART] Starting server', flush=True)
        runpy.run_path(str(root / 'tts_server_v02.py'), run_name='__main__')
    except BaseException:
        traceback.print_exc()
        raise
