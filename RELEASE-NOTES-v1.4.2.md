# Starboard v1.4.2 (pre-release)

*Unofficial fan project. Not made, endorsed or supported by Cloud Imperium Games.*

## Two separate installs

| Install | Where | File |
|---|---|---|
| **Starboard** (with the optional Voice Copilot) | Your **Windows gaming PC** | `Starboard-Setup.exe` |
| **AI box** for the copilot's brain (optional) | A **spare Linux PC** with a graphics card | `Starboard-AI-Box-Linux.tar.gz` |

Also here: `Starboard-Portable.zip` (Windows, no install, no copilot) and `starboard-linux-x64.tar.gz` (Starboard for people who play Star Citizen on Linux).

## Fixed in 1.4.2
- **Mouse freeze:** the Voice Copilot (0.1.2) no longer watches the mouse or keyboard until you bind a push-to-talk button, and when it does, it does so on its own thread, so a busy copilot can't stall the mouse.
- The panel's pointer now always shows in a normal window; it only hides in the borderless no-focus mode.
- The installer's Components page says clearly where the Voice Copilot tickbox is.

## New in 1.4.1
- **SC Voice Copilot is now an optional tickbox** in `Starboard-Setup.exe` ("Voice Copilot (optional): talk to your ship", off by default). If you tick it, a page explains what it does before anything is installed. It installs as its own app with its own uninstaller.
- **The copilot always runs on Windows. Its brain can live in one of three places:**
  1. **Free cloud AI (Gemini)**, the default. No graphics card needed.
  2. **Your own Linux AI box**, using `Starboard-AI-Box-Linux.tar.gz`. Unlimited and private.
  3. **Local AI on the gaming PC** (Ollama). Only sensible with about 16 GB of graphics memory or more, because Star Citizen already uses most of 8 GB.
- README and install guide explain all of this. The copilot's source is in `copilot/`.

## From 1.4.0
- Nine new gauge styles (needle tacho, segmented ring, twin half-moon, rolling tape, shield compass, chevrons, big number with thin line, power pips, thermometer) and the **Gantry** rounded-elbow style.

New here? Follow the [install guide](https://github.com/PhatBLOKE/starboard/blob/main/INSTALL.md).
