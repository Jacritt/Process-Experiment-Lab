import os
import subprocess
import sys
import time

if len(sys.argv) > 1 and sys.argv[1] == "child":
    child_number = sys.argv[2]

    print(
        f"{child_number}|{os.getpid()}|{os.getppid()}",
        flush=True
    )

    time.sleep(2)

else:
    parent_pid = os.getpid()
    children = []

    for i in range(1, 4):
        child = subprocess.Popen(
            [
                sys.executable,
                __file__,
                "child",
                str(i)
            ],
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            text=True
        )

        children.append((i, child))

    print(f"PARENT|{parent_pid}")

    for number, child in children:
        output, error = child.communicate()

        if child.returncode != 0:
            print(f"ERROR|Child {number}: {error.strip()}")
            continue

        parts = output.strip().split("|")

        if len(parts) == 3:
            child_number, pid, ppid = parts
            print(f"CHILD|{child_number}|{pid}|{ppid}")

