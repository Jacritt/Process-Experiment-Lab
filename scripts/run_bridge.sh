#!/usr/bin/env bash
# Start the bridge service. Stop with Ctrl+C.
set -euo pipefail
cd "$(dirname "$0")/../bridge"

if [[ ! -d .venv ]]; then
  echo "ERROR: .venv/ not found in bridge/. Run scripts/setup_ubuntu.sh first." >&2
  exit 1
fi

source .venv/bin/activate
exec uvicorn bridge:app --host 127.0.0.1 --port 8000 "$@"