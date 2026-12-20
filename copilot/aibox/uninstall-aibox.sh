#!/usr/bin/env bash
# Removes what install-aibox.sh added. Asks before deleting the downloaded models.
set -uo pipefail
SUDO=""; [ "$(id -u)" -ne 0 ] && SUDO="sudo"
$SUDO docker rm -f speaches 2>/dev/null && echo "Removed the speech service."
read -r -p "Also delete the downloaded speech models? [y/N] " a; [[ "$a" =~ ^[Yy] ]] && $SUDO docker volume rm hf-hub-cache
$SUDO rm -f /etc/systemd/system/ollama.service.d/sc-voice-copilot.conf && $SUDO systemctl daemon-reload && $SUDO systemctl restart ollama 2>/dev/null
echo "Ollama is back to its normal settings (only this PC can reach it)."
read -r -p "Uninstall Ollama and its models completely? [y/N] " a
if [[ "$a" =~ ^[Yy] ]]; then
  $SUDO systemctl disable --now ollama 2>/dev/null
  $SUDO rm -f /etc/systemd/system/ollama.service "$(command -v ollama)"
  $SUDO rm -rf /usr/share/ollama /usr/local/lib/ollama
  $SUDO userdel ollama 2>/dev/null; $SUDO groupdel ollama 2>/dev/null
  echo "Ollama removed."
fi
