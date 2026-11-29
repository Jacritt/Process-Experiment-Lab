#!/usr/bin/env bash
# Verify the bridge is running and all three experiments respond.
set -euo pipefail
URL="${1:-http://127.0.0.1:8000/run}"

for exp in normal unshare docker; do
  echo "==> experiment: $exp"
  curl -fsS -X POST "$URL" \
    -H "Content-Type: application/json" \
    -d "{\"experiment\":\"$exp\"}" | head -c 300
  echo
  echo
done