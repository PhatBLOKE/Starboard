# Starboard 1.4.6 (pre-release)

*An unofficial telemetry dashboard for Star Citizen. Not made by or affiliated with Cloud Imperium Games.*

## Lighter on the graphics card
- **The panel now draws on the CPU only by default**, leaving the graphics card alone. This stops the panel fighting NVIDIA Broadcast (noise or music bleeding into Discord) and other GPU tools.
- Tray menu **Drawing (restarts)** lets you pick: **CPU only** (default), **Shared** (CPU paints, card shows: still upset NVIDIA Broadcast in testing), or **Graphics card only**. This replaces the 1.4.4 "Safe graphics" switch.
- The panel does about half the work it did: it updates 10 times a second instead of 20, stops completely when minimised, only redraws what changed, and no longer runs non-stop animations (warning lights blink twice a second instead).

## Fixes
- The session summary closes when you tap or click it. On the demo feed it closes by itself after 8 seconds.
- Layout editor: the new **Panel** box at the top of a selected panel swaps it for any other panel or a gauge in the same spot, so you no longer have to remove it and add another.
- Brighter: the top-bar button (now **Bright**) starts at 200% and steps down 170, 140, 120, 100, 70, 45, 25%. Night dimming still takes over at night.
- **Govee lights** (Settings > Pit lighting): works locally over Wi-Fi with Govee LAN Control, no cloud. "Find Govee lights" lists them, tick the ones to use, and they follow the same situations as WLED and Hue (hits and missiles flash). Windows app only.
- **Change things in place:** right-click (or long-press) any panel to change what it is, what it shows, its style and colour, right there. The new **Style** button in the top bar changes the whole look (including Gantry), colour, text size, and all gauges at once.
- The installer now asks where to put the Voice Copilot when you tick it (defaults to beside Starboard, or its current folder if already installed), instead of always using your user folder.

## Earlier fixes (1.4.3, 1.4.4)
- Settings and layout messages from the page are handled after the page event returns, to avoid a stall when Settings opens.
- Restarting after a drawing change now waits for the old copy to close.

## Files
- `Starboard-Setup.exe`: Windows installer (Voice Copilot optional, unticked).
- `Starboard-Portable.zip`: Windows, no install.
- `starboard-linux-x64.tar.gz`: Linux panel.
- `Starboard-AI-Box-Linux.tar.gz`: optional AI box for the Voice Copilot.
