#!/usr/bin/env bash
# One-time setup for the bridge on a fresh Ubuntu VM.
set -euo pipefail

echo "==> Installing OS packages"
sudo apt update
sudo apt install -y python3 python3-venv python3-pip docker.io curl jq
sudo systemctl enable --now docker

echo "==> Adding $USER to docker group"
sudo usermod -aG docker "$USER" || true
echo "   (log out and back in for the docker group to take effect)"
echo "   (or run: newgrp docker)"

echo "==> Pulling ubuntu:22.04 image"
sudo docker pull ubuntu:22.04 || true

echo "==> Creating bridge venv"
cd "$(dirname "$0")/../bridge"
python3 -m venv .venv
source .venv/bin/activate
pip install --upgrade pip
pip install -r requirements.txt

echo "==> Done. Next: run ./start.sh"