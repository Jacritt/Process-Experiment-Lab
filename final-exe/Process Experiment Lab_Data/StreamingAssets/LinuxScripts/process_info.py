import os
import platform
import subprocess
from datetime import datetime

print("=== PROCESS EXPERIMENT LAB ===")
print("Experiment time:", datetime.now().isoformat(timespec="seconds"))
print("Operating system:", platform.system())
print("Hostname:", platform.node())
print("Process ID (PID):", os.getpid())
print("Parent Process ID (PPID):", os.getppid())

print("\n=== PROCESSES VISIBLE TO THIS PROGRAM ===")

result = subprocess.run(
    ["ps", "-eo", "pid,ppid,comm"],
    capture_output=True,
    text=True,
    check=True
)

print(result.stdout)
