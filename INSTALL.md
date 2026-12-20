# Installing Starboard

*Starboard is an unofficial telemetry dashboard for Star Citizen. It's a fan project, not made or endorsed by Cloud Imperium Games.*

This guide takes about 10 minutes. Each step is short. Skip straight to the bit you need:

1. [Download](#1-download)
2. [Install on Windows](#2-install-on-windows)
3. [Switch on the game's telemetry](#3-switch-on-the-games-telemetry)
4. [First start and Settings](#4-first-start-and-settings)
5. [Put the panel on the right screen](#5-put-the-panel-on-the-right-screen)
6. [Buttons and taps (optional)](#6-buttons-and-taps-optional)
7. [Tablet or phone over Wi-Fi (optional)](#7-tablet-or-phone-over-wi-fi-optional)
8. [Linux](#8-linux)
9. [Updating](#9-updating)
10. [Uninstalling](#10-uninstalling)
11. [Troubleshooting](#11-troubleshooting)

**You need:** Windows 10 or 11 (64-bit), or Linux with Star Citizen running under Wine or Proton. You also need Star Citizen 5.0 or later, because that's the version that has Game Telemetry. A second screen is nice but optional.

---

## 1. Download

Open the [Releases page](https://github.com/PhatBLOKE/starboard/releases) and download **one** of these:

| File | Use it if |
|---|---|
| `Starboard-Setup.exe` | You're on Windows. **Pick this one if unsure.** |
| `Starboard-Portable.zip` | You're on Windows and don't want to install anything (for example, it runs from a USB stick) |
| `starboard-linux-x64.tar.gz` | You play Star Citizen on Linux |

**Want the Voice Copilot?** There are two separate installs, for two different computers:
- **Windows gaming PC:** `Starboard-Setup.exe`. Tick **Voice Copilot** on the Components page. That's all most people need.
- **Spare Linux PC (optional):** `Starboard-AI-Box-Linux.tar.gz`, only if you want the copilot's brain on your own machine. See [section 7b](#7b-voice-copilot-optional).

---

## 2. Install on Windows

1. Double-click **`Starboard-Setup.exe`**.
2. **"Windows protected your PC"?** That's normal for small free apps that aren't code-signed. Click **More info**, then **Run anyway**.
3. Click through the pages:
   - **What this tool does.** Read it if you like. It covers what the app reads and what it never does.
   - **Licence**, then **Install folder**. The default is fine. It installs for your Windows user only and doesn't need admin rights.
4. **WebView2.** Starboard draws its screens with Microsoft's WebView2 engine. Most PCs already have it. If yours doesn't, the installer downloads and installs it for you, which takes a minute and needs internet. If that fails, get the **Evergreen Bootstrapper** from [Microsoft's WebView2 page](https://developer.microsoft.com/microsoft-edge/webview2/), run it, then run the Starboard installer again.
5. On the last page, leave **Start it now** ticked and click **Finish**.

You'll find Starboard in the Start menu, and its icon in the system tray (bottom right, next to the clock; click the **^** arrow if it's hidden).

**Portable zip instead?** Unzip it anywhere and double-click **`Starboard.exe`**. If WebView2 is missing, the app offers to install it.

---

## 3. Switch on the game's telemetry

Starboard reads the game's own telemetry service on your PC. You have to switch it on once:

1. Start Star Citizen.
2. Go to **Options > Comms** and turn on **Game Telemetry**.
3. That screen also shows a **passphrase**. You normally don't need to copy it: Starboard finds it in your game profile by itself. Keep the screen in mind in case it doesn't.

Nothing leaves your PC. Starboard talks to the game on your own machine (127.0.0.1) only.

---

## 4. First start and Settings

The first time Starboard starts, it opens **Settings**. You can get back to them any time:

- click **Settings** in the panel's top bar,
- press **Ctrl+Alt+S** (this works from anywhere, even in the game),
- or right-click the tray icon and choose **Settings…**.

Go to **Screen and data**:

1. **Data**: pick **Live from Star Citizen (built in)**. (*Demo feed* plays a 3-minute sample flight, which is handy for trying things out with the game shut.)
2. Look at **Game link**. When you're in the game it should say **Live**. If it says something else, see [Troubleshooting](#11-troubleshooting).
3. **Passphrase**: leave it empty unless Game link says *No passphrase found*. In that case, copy it from the game's Options > Comms screen into this box.

Then have a look at **Look** (style, colour and **text size**: *Large*, *Extra large* and *Huge* are easy on the eyes), **Voice** and **Alerts**. Changes apply straight away.

---

## 5. Put the panel on the right screen

In **Settings > Screen and data**:

- **Show the panel on**: pick your second screen (pen display, side monitor and so on).
- **Panel window**:
  - **Normal window** (default): resize it, minimise it, maximise it and close it with the buttons at the top. **F11** toggles true full screen. It remembers where you left it. Clicking it takes focus from the game, so click back into Star Citizen afterwards.
  - **Borderless full screen that never takes focus**: the best choice while flying. Clicking the panel never pulls you out of the game.
- **Lock the panel**: makes it ignore the mouse completely. You can still reach Settings with **Ctrl+Alt+S**.
- **Start with Windows**: tick it if you want Starboard ready every time.

**Ctrl+Alt+P** shows or hides the panel from anywhere. Closing the panel leaves Starboard running in the tray.

**Move things around:** click **Layout** in the panel's top bar. Drag panels to move them, and drag their corners to resize them. Use **Add gauge** for bars, dials and numbers, then **Save**. Use **Layouts…** for layouts per ship and for export and import.

---

## 6. Buttons and taps (optional)

Starboard can send **game actions** when you press one of its buttons or tap a gauge on a tablet: lights, landing gear, doors, flight assists, gimbals, power on and off, NAV/SCM and quantum. It only ever sends **one** action per press, and never by itself.

To allow it:

1. Close Star Citizen.
2. Open your game folder, usually `C:\Program Files\Roberts Space Industries\StarCitizen\LIVE`.
3. Open **`user.cfg`** with Notepad. If it doesn't exist, create a new text file with exactly that name, and make sure it doesn't end in `.txt`.
4. Add this line, then save:
   ```
   server.game.telemetry.trigger.actions.enabled = 1
   ```
5. Start the game again.

**Shield faces and power balance** have no game action, so Starboard presses **your own key binding** for them instead. Set them up in **Settings > Keys for taps**: click a box, then press the key you use in Star Citizen. These keys only fire while Star Citizen is the window in front.

You can switch all of this off with **Let my button presses send actions to the game** in Settings > Screen and data.

---

## 7. Tablet or phone over Wi-Fi (optional)

Turn any tablet or phone into a touch panel. Tap a shield face, a power column or a flight-assist tile to act.

1. On the PC: **Settings > Screen and data > Tablet or phone**. Tick **Let a tablet or phone on my Wi-Fi open the panel**.
2. Windows may ask whether to allow Starboard on networks. Allow **Private networks**.
3. Settings now shows an address such as **`http://192.168.1.20:8790/`** and a **6-digit code**.
4. On the tablet (on the same Wi-Fi), open that address in its browser and type the code. It remembers the tablet after that.
5. Tip: use the browser's *Add to Home screen* so it opens full screen like an app.

Data only goes to devices on your own network that know the code. After 5 wrong codes, Starboard stops accepting codes for a minute.

---

## 7b. Voice Copilot (optional)

1. When you run `Starboard-Setup.exe`, tick **Voice Copilot (optional)** on the Components page.
2. The next page explains what the copilot does and how it uses your data. Read it, then click **I understand**.
3. After install, start **SC Voice Copilot** from the Start menu. Its Setup opens the first time.
4. **Pick where its brain lives.** The copilot always runs on Windows; only the AI part can live elsewhere:
   - **Free cloud AI (Gemini), the default.** No graphics card needed. In Setup pick **Google Gemini**, press **Get a free key**, sign in, paste the key, **Test**, **Save**.
   - **Your own Linux AI box.** On the Linux PC: `tar xzf Starboard-AI-Box-Linux.tar.gz`, `cd starboard-ai-box`, `./install-aibox.sh`. It prints an address; type it into the copilot's Setup. Never forward its ports on your router.
   - **Local AI on the gaming PC.** Install [Ollama](https://ollama.com) on Windows, then in Setup pick **Other (OpenAI-compatible)** with the address `http://localhost:11434/v1` and the model you pulled. Only sensible with about **16 GB of graphics memory or more**, because Star Citizen already uses most of 8 GB.
5. Instant commands ("gear down") and status questions ("how's my fuel?") work with any option, even offline.

To remove the copilot, uninstall **SC Voice Copilot** in Windows' **Settings > Apps**. Starboard stays.

---

## 8. Linux

For Star Citizen under Wine or Proton (Lutris, the LUG helper, Steam):

1. Unpack the download:
   ```
   tar xzf starboard-linux-x64.tar.gz
   cd starboard
   ./starboard
   ```
2. Open **http://localhost:8790/index.html** in your browser. For full screen, use for example `chromium --kiosk http://localhost:8790/index.html`. Add `?touch` to the address for the tap version.
3. A tablet or phone can use the address and code that Starboard prints in the terminal.
4. **Passphrase not found?** Starboard looks in the usual places (`~/Games/star-citizen`, `~/.wine`, Lutris). If your game lives somewhere else, run:
   ```
   SC_ROOT="/path/to/drive_c/Program Files/Roberts Space Industries/StarCitizen" ./starboard
   ```
   Or run `./starboard --setup` and type the passphrase.
5. **Keys for taps** on Linux need `xdotool`, which works on X11 and XWayland. Set the keys with `./starboard --setup`.
6. `starboard.desktop` is a launcher you can copy to `~/.local/share/applications/`.

The `user.cfg` line from [step 6](#6-buttons-and-taps-optional) goes in the game's `LIVE` folder inside your Wine prefix.

---

## 9. Updating

Download the new `Starboard-Setup.exe` and run it. It replaces the old version and **keeps your settings, layouts and voice choices**. It also tidies away older versions called *SpaceSimPit Panel* or *Star Citizen Telemetry App*.

Portable or Linux: replace the files with the new ones. Your settings live elsewhere, so they stay.

---

## 10. Uninstalling

**Windows Settings > Apps > Installed apps > Starboard > Uninstall.** It asks whether to delete your settings too. Say **No** if you might come back.

Your settings live in `%LOCALAPPDATA%\SpaceSimPit`. Delete that folder to remove every trace. On Linux, delete the folder you unpacked and `~/.config/spacesimpit`.

---

## 11. Troubleshooting

| You see | Do this |
|---|---|
| Discord or NVIDIA Broadcast picks up noise, or music bleeds into voice chat, while the panel is open | The panel was sharing the graphics card with NVIDIA Broadcast. Since 1.4.5 the CPU paints the panel and the card only shows it (**Drawing: Shared**, the default). If it still happens, right-click the tray icon, open **Drawing** and pick **CPU only**. |
| The mouse and keyboard lock up, or the screen freezes, when a Starboard window opens | Press **Ctrl+Alt+Del** and use the arrow keys to **Sign out**. Then right-click Starboard's tray icon, open **Drawing** and pick **CPU only**: it draws without the graphics card. Updating your graphics driver may also fix it. Please report it on Issues. |
| **Waiting for game** | Star Citizen isn't running yet, or you're still loading. It turns **Live** once you're in the game. |
| **No telemetry passphrase** / *No passphrase found* | Turn on **Game Telemetry** in the game (Options > Comms). Still nothing? Copy the passphrase from that screen into Settings > Screen and data. |
| **Passphrase refused** | The game changed it. Clear the box in Settings (**Forget the typed passphrase**) so Starboard reads the new one, or paste the new one in. |
| **Game telemetry is off** | Switch on Game Telemetry in Options > Comms. |
| Buttons say **Game actions are off** | Add the `user.cfg` line ([step 6](#6-buttons-and-taps-optional)) and restart the game, or tick *Let my button presses send actions* in Settings. |
| **Set a key for this in Settings > Keys** | That tap uses your own key binding. Set it in Settings > Keys for taps. |
| **Star Citizen has to be the window in front** | Key taps only work while the game has focus. Click into the game once. |
| Panel shows **Demo feed** | Settings > Screen and data > Data: choose **Live from Star Citizen**. |
| "WebView2 Runtime … wasn't found" | Install the **Evergreen Bootstrapper** from [Microsoft](https://developer.microsoft.com/microsoft-edge/webview2/), then start Starboard again. |
| Can't find the panel or Settings | Press **Ctrl+Alt+P** (panel) or **Ctrl+Alt+S** (Settings), or right-click the tray icon. |
| Clicking the panel kicks me out of the game | Settings > Screen and data > Panel window: **Borderless full screen that never takes focus**. |
| Tablet can't connect | Both devices must be on the same Wi-Fi. Allow Starboard on **Private networks** in Windows Firewall, and check that the address matches what Settings shows. Guest Wi-Fi networks often block this. |
| Some gauges stay empty | The game doesn't send everything in every situation (for example, quantum fuel on ships without a quantum drive). There's no target, cargo or salvage data at all. |
| No voice | Settings > Voice: check it's on and press a test button. It uses Windows' default audio device. |

Still stuck? Open an issue on the [Issues page](https://github.com/PhatBLOKE/starboard/issues). Say what you see, which version you have, and whether you're on Windows or Linux. Please **never** post your telemetry passphrase.

**Privacy:** Starboard keeps telemetry on your PC, plus your own tablet if you switch that on. It sends nothing to the internet and collects nothing.
