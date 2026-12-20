#!/usr/bin/env bash
# SC Voice Copilot - AI box installer (Linux)
#
# Turns a spare Linux PC on your home network into the copilot's brain, ears and voice:
#   - Ollama, running a local AI model on the NVIDIA GPU         (port 11434)
#   - Speaches: Whisper speech recognition + Kokoro voices, CPU   (port 8000)
# Both start by themselves when the box boots. Nothing is sent to the internet after the downloads.
#
# Run it on the AI box:   bash install-aibox.sh
# Options:  --model NAME    use a different Ollama model (default: picked from your GPU's memory)
#           --no-speech     brain only; hearing and voices stay on the gaming PC
#           --yes           don't ask questions
set -euo pipefail

MODEL=""; SPEECH=1; YES=0
while [ $# -gt 0 ]; do
  case "$1" in
    --model) MODEL="$2"; shift 2;;
    --no-speech) SPEECH=0; shift;;
    --yes|-y) YES=1; shift;;
    *) echo "Unknown option $1"; exit 1;;
  esac
done

STT_MODEL="Systran/faster-whisper-small.en"
TTS_MODEL="speaches-ai/Kokoro-82M-v1.0-ONNX"
SPEACHES_IMAGE="ghcr.io/speaches-ai/speaches:latest-cpu"

say()  { printf '\n\033[1;36m== %s\033[0m\n' "$*"; }
warn() { printf '\033[1;33m!! %s\033[0m\n' "$*"; }
die()  { printf '\033[1;31mXX %s\033[0m\n' "$*"; exit 1; }
ask()  { [ "$YES" = 1 ] && return 0; read -r -p "$1 [Y/n] " a; [[ -z "$a" || "$a" =~ ^[Yy] ]]; }
SUDO=""; [ "$(id -u)" -ne 0 ] && SUDO="sudo"
command -v curl >/dev/null || { $SUDO apt-get update -qq && $SUDO apt-get install -y -qq curl; } || die "Please install curl first."

cat <<'TXT'

  SC Voice Copilot - AI box setup
  --------------------------------
  This installs two free, open-source services on THIS computer so the copilot
  on your gaming PC can use it instead of a cloud AI:

    Ollama    the AI brain, on your NVIDIA graphics card       port 11434
    Speaches  speech recognition and voices, on the CPU        port 8000

  They have no passwords, so they're only meant for your home network.
  Never forward these ports on your router.

TXT
ask "Carry on?" || exit 0

# ---------------------------------------------------------------- GPU
say "Checking the graphics card"
VRAM_MB=0
if command -v nvidia-smi >/dev/null && nvidia-smi >/dev/null 2>&1; then
  nvidia-smi --query-gpu=name,memory.total,driver_version,compute_cap --format=csv,noheader || true
  VRAM_MB=$(nvidia-smi --query-gpu=memory.total --format=csv,noheader,nounits | head -1 | tr -dc 0-9)
  CC=$(nvidia-smi --query-gpu=compute_cap --format=csv,noheader 2>/dev/null | head -1 || echo "")
  if [[ "$CC" == 6.* ]]; then
    warn "This is a Pascal card (GTX 10-series). It works, but NVIDIA's 580 driver series is the last one for it."
    warn "Don't let the system jump to a newer driver series, or the card drops back to the CPU."
  fi
else
  warn "No working NVIDIA driver found."
  if command -v ubuntu-drivers >/dev/null && ask "Install the recommended NVIDIA driver now? (needs a reboot afterwards)"; then
    $SUDO ubuntu-drivers install
    say "Driver installed. Reboot, then run this script again."
    exit 0
  fi
  warn "Carrying on without the GPU: the AI will run on the CPU and be much slower."
fi

# ---------------------------------------------------------------- Ollama
say "Installing Ollama (the AI brain)"
if ! command -v ollama >/dev/null; then
  curl -fsSL https://ollama.com/install.sh | sh
else
  echo "Ollama is already installed: $(ollama --version 2>/dev/null | head -1)"
fi

say "Letting the gaming PC reach Ollama, and keeping the model loaded"
$SUDO mkdir -p /etc/systemd/system/ollama.service.d
$SUDO tee /etc/systemd/system/ollama.service.d/sc-voice-copilot.conf >/dev/null <<'CONF'
[Service]
Environment="OLLAMA_HOST=0.0.0.0:11434"
Environment="OLLAMA_KEEP_ALIVE=24h"
Environment="OLLAMA_CONTEXT_LENGTH=8192"
CONF
$SUDO systemctl daemon-reload
$SUDO systemctl enable --now ollama >/dev/null 2>&1 || true
$SUDO systemctl restart ollama
for _ in $(seq 1 30); do curl -fs http://127.0.0.1:11434/api/version >/dev/null && break; sleep 1; done
curl -fs http://127.0.0.1:11434/api/version >/dev/null || die "Ollama didn't start. Check: sudo journalctl -u ollama"

# ---------------------------------------------------------------- model
if [ -z "$MODEL" ]; then
  if   [ "$VRAM_MB" -ge 11000 ]; then CANDIDATES="qwen3.5:9b qwen3:14b qwen3:8b llama3.1:8b"
  elif [ "$VRAM_MB" -ge 7000 ];  then CANDIDATES="qwen3.5:9b qwen3:8b llama3.1:8b"
  elif [ "$VRAM_MB" -ge 4500 ];  then CANDIDATES="qwen3.5:4b qwen3:4b llama3.2:3b"
  else                                CANDIDATES="qwen3.5:4b qwen3:4b llama3.2:3b"
  fi
else
  CANDIDATES="$MODEL"
fi
say "Downloading the AI model (several GB, this takes a while)"
GOT=""
for m in $CANDIDATES; do
  echo "Trying $m ..."
  if ollama pull "$m"; then GOT="$m"; break; fi
  warn "$m isn't available, trying the next one."
done
[ -n "$GOT" ] || die "Couldn't download any model. Check the internet connection and try again."

say "Warming up $GOT"
curl -fs http://127.0.0.1:11434/v1/chat/completions -H 'Content-Type: application/json' \
  -d "{\"model\":\"$GOT\",\"messages\":[{\"role\":\"user\",\"content\":\"Say ready.\"}],\"max_tokens\":20,\"reasoning_effort\":\"none\"}" >/dev/null \
  && echo "The brain answered." || warn "The model didn't answer the test. It may still be loading; the Test button in Setup will tell you."
ollama ps 2>/dev/null || true

# ---------------------------------------------------------------- Speaches
if [ "$SPEECH" = 1 ]; then
  say "Installing Docker (to run the speech service)"
  if ! command -v docker >/dev/null; then
    curl -fsSL https://get.docker.com | $SUDO sh
  fi
  $SUDO systemctl enable --now docker >/dev/null 2>&1 || true

  say "Starting Speaches (speech recognition + Kokoro voices)"
  $SUDO docker rm -f speaches >/dev/null 2>&1 || true
  $SUDO docker pull "$SPEACHES_IMAGE"
  $SUDO docker run --detach --restart unless-stopped --name speaches --publish 8000:8000 \
    --volume hf-hub-cache:/home/ubuntu/.cache/huggingface/hub "$SPEACHES_IMAGE" >/dev/null
  for _ in $(seq 1 90); do curl -fs http://127.0.0.1:8000/health >/dev/null && break; sleep 2; done
  curl -fs http://127.0.0.1:8000/health >/dev/null || die "Speaches didn't start. Check: sudo docker logs speaches"

  say "Downloading the speech models"
  curl -fs -X POST "http://127.0.0.1:8000/v1/models/$STT_MODEL" >/dev/null && echo "Hearing: $STT_MODEL" || warn "Couldn't download $STT_MODEL"
  curl -fs -X POST "http://127.0.0.1:8000/v1/models/$TTS_MODEL" >/dev/null && echo "Voices: $TTS_MODEL" || warn "Couldn't download $TTS_MODEL"
  curl -fs http://127.0.0.1:8000/v1/audio/speech -H 'Content-Type: application/json' \
    -d "{\"model\":\"$TTS_MODEL\",\"voice\":\"bm_george\",\"input\":\"Copilot online.\",\"response_format\":\"wav\"}" -o /tmp/sc-copilot-test.wav \
    && echo "Voice test OK ($(stat -c %s /tmp/sc-copilot-test.wav) bytes)." || warn "The voice test failed. Try: sudo docker logs speaches"
fi

# ---------------------------------------------------------------- firewall
if command -v ufw >/dev/null && $SUDO ufw status 2>/dev/null | grep -q "Status: active"; then
  say "Opening the ports to your home network only"
  for net in 192.168.0.0/16 10.0.0.0/8 172.16.0.0/12; do
    $SUDO ufw allow from "$net" to any port 11434 proto tcp >/dev/null
    if [ "$SPEECH" = 1 ]; then $SUDO ufw allow from "$net" to any port 8000 proto tcp >/dev/null; fi
  done
fi

# ---------------------------------------------------------------- done
IPS=$(hostname -I 2>/dev/null | tr ' ' '\n' | grep -E '^(192\.168|10\.|172\.(1[6-9]|2[0-9]|3[01]))' | head -3 | tr '\n' ' ')
cat <<TXT

  ===========================================================
   AI box ready.
   Model: $GOT
   In the copilot on your gaming PC: Setup > Brain > My own AI box
   AI box address:  ${IPS:-<the IP address of this PC>}
  ===========================================================
   Free for everyone. If it helps, you can buy the author a
   coffee on Ko-fi: see the README.
  ===========================================================

TXT
