import subprocess, time, json
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel

app = FastAPI()
app.add_middleware(CORSMiddleware, allow_origins=["*"],
                   allow_methods=["*"], allow_headers=["*"])

# Fixed, predefined experiments only — never accept arbitrary commands.
DOCKER_EXPERIMENT = [
    "docker", "run", "--rm",
    "--hostname", "docker-lab",
    "--pids-limit", "64",
    "--memory", "256m",
    "--cpus", "0.5",
    "ubuntu:22.04",
    "sh", "-c",
    'echo "Hostname: $(hostname)"; '
    'echo "PID: $$"; '
    'echo "--- processes ---"; '
    'ps -ef || ls /proc | grep -E "^[0-9]+$"'
]

class RunRequest(BaseModel):
    experiment: str  # "docker" | "normal" | "unshare"

@app.post("/run")
def run_experiment(req: RunRequest):
    if req.experiment == "docker":
        cmd = DOCKER_EXPERIMENT
    elif req.experiment == "normal":
        cmd = ["sh", "-c",
               'echo "Hostname: $(hostname)"; echo "PID: $$"; '
               'echo "--- processes ---"; ps -ef']
    elif req.experiment == "unshare":
        cmd = ["sudo", "unshare", "--fork", "--pid", "--mount-proc", "--uts",
               "sh", "-c",
               'hostname lab-container; echo "Hostname: $(hostname)"; '
               'echo "PID: $$"; echo "--- processes ---"; ps -ef']
    else:
        return {"ok": False, "error": "unknown experiment"}

    start = time.monotonic()
    try:
        p = subprocess.run(cmd, capture_output=True, text=True, timeout=60)
        elapsed = round(time.monotonic() - start, 2)
        return {
            "ok": p.returncode == 0,
            "exit_code": p.returncode,
            "stdout": p.stdout,
            "stderr": p.stderr,
            "seconds": elapsed,
            "command": " ".join(cmd),
        }
    except subprocess.TimeoutExpired:
        return {"ok": False, "error": "timeout after 60s"}