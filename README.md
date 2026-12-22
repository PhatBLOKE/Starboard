# Starboard

*An unofficial telemetry dashboard for Star Citizen.*

**New here? Follow the [install guide](INSTALL.md).** It walks you from download to live data in about ten minutes.

Starboard shows your ship, your body and your surroundings on a second screen beside your cockpit: speed, shields, power, fuel, quantum, vitals, the tracked contract and the game's warning lamps. A tablet or phone on your Wi-Fi can be a touch panel too, where you tap a gauge to act. It runs as a Windows app, as a Linux build for Wine and Proton players, or as a plain web page.

> **Live data is built in.** The Windows app reads Star Citizen's own Game Telemetry service (5.0 and later) directly. No Stream Deck or extra program is needed. There's also a demo feed so you can try everything with the game shut.
>
> *Unofficial fan project. Not made, endorsed or supported by Cloud Imperium Games.*

## Features

**Views that follow what you're doing**
- **Flight**: speed dial with the SCM mark, heading tape, the four shield faces and hull, weapon preset and how many guns are ready, decoys and noise, gimbal and staggered-fire state, power to each system, hydrogen, quantum fuel and boost, and quantum travel (spool, calibration, destination, distance, ETA). Underneath are the flight-assist modes, the game's own warning lamps plus gear and doors, a large tracked-contract strip, and stream health (FPS, frame time, GPU, VRAM, ping, packet loss, server FPS).
- **On foot**: vitals, location, environment (radiation with the game's warning levels, temperature, atmosphere, gravity, pressure, light amp), the tracked contract with its objectives and time left, and your wallet with a summary of the session so far.
- **EVA**: the on-foot page with oxygen moved to the top, an estimate of how long your oxygen will last, and your ship's hull, shields and quantum fuel.
- **Pre-flight**: when you sit in the pilot seat of a landed ship, a checklist ticks itself from the game (power, life support, coolers, thrusters, shields, doors, fuel, hull) and shows *Ready for take-off*. It stays up until you lift off.
- The page switches between these by itself when you sit down, stand up or go out on EVA.

**Live from the game, and a touch panel for your tablet**
- **Game link**: the app connects to the game's local telemetry service (127.0.0.1:2942). It finds the passphrase in your game profile by itself, or you can type it in Setup, where it's stored encrypted.
- **Buttons send real game actions** through the game's own action list: lights, gear, doors, flight assists, gimbals, staggered fire, power, master mode and quantum. Each press sends one action. The display updating never presses anything.
- **Tablet or phone**: turn it on in Setup and open the address it shows (for example `http://192.168.1.20:8790/`) on any tablet or phone on your Wi-Fi. Then enter the 6-digit code. You get the same panel with a big button row, and you can **tap the gauges themselves**: a shield face, a power column, a flight-assist tile, gimbals, gear or doors.
- **House panel**: readings from Home Assistant (room temperature, a door, the washing machine) beside your ship's. Add **House (Home Assistant)** in the layout editor. Home Assistant sends them over the tablet connection with the same 6-digit code, and they're only ever shown, never used to press anything.
- **Keys for taps**: the game has no action for shield faces or power balance. For those, a tap presses *your own* key binding (set it in Setup > Keys for taps), once, and only while Star Citizen is the window in front.

**Make it yours**
- **Layout editor**: drag any panel to move it, or drag its corner to resize it. Everything snaps to a 30 × 24 grid. You can remove what you never look at and add it back later.
- **Gauges**: add as many as you like. Each one shows any value from the feed (about 45 of them, from G-load and radar altitude to oxygen time, ping or contract time left) in one of fourteen styles. Dials: **sweep arc**, **needle tacho**, **half needle**, **segmented ring**, **twin half-moon** (two values in one gauge), **rolling tape** and the **shield compass** (your four shield faces around the ship, hull inside). Bars: **solid**, **LED blocks**, **chevrons**, **big number with a thin line**, **power pips** and **thermometer**, plus a plain **big number**. Bars, LED blocks and chevrons turn vertical when you make them tall and thin.
- **Your own limits**: set each gauge's scale, its amber and red limits, and whether it warns when the value goes high or low, or never. It can also speak a callout on red, or on amber and red.
- **Labels and colours** per panel or gauge, overriding the theme.
- **Every gauge is switchable**: the standard layouts use gauges for G-load, radar altitude, vertical speed, hull, fuel, boost, oxygen, health, hunger, thirst, heart rate, body temperature and radiation, so any of them can take any of the fourteen styles. The fixed panels (speed dial, shields, power, quantum, vitals and so on) can still be moved, resized or removed.
- **Layouts per activity and per ship**: separate layouts for flight, on foot, EVA and pre-flight. Extra layouts are matched by ship name, so a "Gladius" layout loads when you board a Gladius and the default covers everything else.
- **Export and import** layouts as a file to back them up or share them.
- **Six styles**: holographic, amber CRT, green MFD, glass, industrial and **Gantry** (rounded elbows and colour blocks). Add **nine colours** and **five text sizes**. The two largest sizes make the text bigger without shrinking the gauges.

**Alerts you can't miss**
- A **MASTER WARNING** (red) or **CAUTION** (amber) banner across the top names what's wrong. It flashes when something new happens and shows "+2 more" when there's a queue.
- The **screen edge glows**, with a red pulse for warnings and a steady amber for cautions.
- The panel that's in trouble **flashes red**, or gets an amber outline for a caution.
- Alerts come from the game's warning lamps (missile, taking hits, shields, faults), from your gauge limits, from low oxygen and from radiation. They show through auto-dim.

**Extras**
- **Voice callouts** through Windows text-to-speech: missile, shields, hull, fuel, quantum, oxygen, radiation, armistice, crime stat, contract, pre-flight and your own gauge limits. The editor's **Voice…** page lets you choose:
  - a **personality**, each with its own original lines and a matching voice: Standard, Deadpan ship computer (male or female), Starship computer, Sarcastic test AI, Smug AI, Wingman and Butler;
  - any installed Windows voice, plus speed, pitch, volume and an attention chime;
  - which callouts you hear, with test buttons;
  - a **sound pack**, which is your own recordings in `voices\<folder>\` with one file per line (see `voices\README.txt`). Lines missing from the pack are spoken by the voice.
- **Pit lighting**: drives WLED controllers (by preset number) and Philips Hue (local API) from the panel's state: idle, landed, quantum, combat, shields low, hit, missile, EVA, hazard.
- **Session log**: a summary card when you quit (time played, aUEC earned, contracts, objectives, quantum jumps and distance, peak G, hits taken, deaths). A running summary also appears on the wallet panel.
- **Flight recorder**: records live sessions at 2 snapshots a second and keeps the last 5. Replay them with play and pause, 1× to 60× speed and scrubbing. Export and import recordings as JSON.
- **Auto-dim** by the clock, or from a Stream Deck key through the bridge.

## Voice Copilot (optional)

Starboard can install **SC Voice Copilot** alongside it: you talk, it answers out loud and does what you ask in the game ("gear down", "how's my fuel?", "plot a route home"). It's **off unless you tick it** in the installer, and it installs as its own app with its own uninstaller, so you can remove it without touching Starboard.

### Two separate installs

| Install | Where it goes | File | Needed? |
|---|---|---|---|
| **Starboard + Voice Copilot** | Your **Windows gaming PC** | `Starboard-Setup.exe`, tick **Voice Copilot** on the Components page | Yes, if you want the copilot |
| **AI box** | A **spare Linux PC** with a graphics card | `Starboard-AI-Box-Linux.tar.gz` | **Only** for brain option 2 below |

The copilot itself **always runs on Windows**, next to the game: it hears your microphone, handles push-to-talk, reads the game's telemetry and presses your keys. What changes is where its **brain** (the AI that answers the open questions) lives.

### Where the brain lives: pick one

| Option | What you need | Good | Not so good |
|---|---|---|---|
| **1. Free cloud AI (Google Gemini).** The default. | A free API key (no card). **No graphics card needed.** | Nothing else to set up. Clever. | Daily limits on the free tier. Your question goes to Google (ship status never does). |
| **2. Your own Linux AI box.** | A spare Linux PC with an NVIDIA card (8 GB works, e.g. a GTX 1080) and `Starboard-AI-Box-Linux.tar.gz` | Unlimited, private, no internet needed | A second PC, and a local AI is less clever than the big cloud ones |
| **3. Local AI on the gaming PC itself.** | [Ollama](https://ollama.com) on Windows, then in the copilot's Setup pick **Other (OpenAI-compatible)** with the address `http://localhost:11434/v1` | Unlimited, private, one PC | Fights Star Citizen for graphics memory. SC alone uses most of 8 GB, so you want **about 16 GB of VRAM or more** to run both comfortably |

Whichever you pick, **instant commands** ("gear down", "shields on", 63 of them) and **status questions** ("where am I?") work without any AI or internet, and speech recognition runs on your PC's processor, so no graphics card is needed for those either.

**Setting up the AI box (option 2):** copy `Starboard-AI-Box-Linux.tar.gz` to the Linux PC, then:
```
tar xzf Starboard-AI-Box-Linux.tar.gz
cd starboard-ai-box
./install-aibox.sh
```
It installs Ollama with a model to suit your card, plus speech services, and prints the address to type into the copilot's Setup. Keep it on your home network: **never forward its ports (11434 and 8000) on your router.** `./uninstall-aibox.sh` removes it.

The copilot's own guide (installed with it, also in `copilot/docs/README.md`) covers settings, commands and troubleshooting.

## Files

| File | What it is |
|---|---|
| `index.html` | The panel |
| `app/` | Source of the Windows app (C#, .NET 10, WebView2) and the game link. Build with `dotnet publish -c Release` |
| `app/proto/` | CIG's Game Telemetry API definitions, unchanged, with their licence |
| `linux/` | Source of the Linux version (game link and panel server, no window). Build with `dotnet publish -c Release -r linux-x64` |
| `installer/setup.nsi` | The installer script (NSIS) |
| `copilot/` | Source of the optional SC Voice Copilot (C#, .NET 10) and its AI box scripts (`copilot/aibox/`) |
| `*.bat` | Optional: run the panel in Edge's kiosk mode instead of the app |
| `voices\README.txt` | How to add your own recorded callouts |
| `config.example.js` | Settings: copy to `config.js` and edit |

## Live data: switch on the game's telemetry

1. In Star Citizen, go to **Options > Comms** and turn on **Game Telemetry**. The passphrase shown there is also saved in your profile, and the app reads it from there.
2. For buttons and taps, add this line to `user.cfg` in your game folder (for example `...\StarCitizen\LIVE\user.cfg`):
   ```
   server.game.telemetry.trigger.actions.enabled = 1
   ```
3. In the app's **Setup > Screen and data**, pick **Live from Star Citizen (built in)**. The panel's top-right tag shows *Live* once frames arrive. If it shows *No telemetry passphrase*, copy the passphrase from Options > Comms into Setup.

## Get started (Windows)

Run `Starboard-Setup.exe`. It installs for your user only, with no admin needed, into `%LOCALAPPDATA%\Programs\Starboard`, and adds Start menu shortcuts and an uninstaller. The installer isn't code-signed, so Windows SmartScreen may say *Windows protected your PC*. Click **More info**, then **Run anyway**.

**Starboard** is its own small app. It used to be called SpaceSimPit Panel and then Star Citizen Telemetry App, and installing over either keeps your settings. It doesn't open in your browser. It shows the panel full screen on the monitor you choose and sits in the system tray. The panel window never takes focus, so Star Citizen keeps your keyboard and mouse. Play the game in borderless mode.

**The panel window** is a normal window: drag its edges to resize it, and use the minimise, maximise and close buttons at the top. **F11** toggles true full screen. Closing it leaves the app running in the tray. It remembers its size and place. While you fly, Settings > Screen and data > *Panel window* can switch it to a borderless full-screen panel that never takes focus from the game. A normal window takes focus when you click it, so click back into Star Citizen afterwards.

**Getting to the settings**: the panel's top bar has **Settings** and **Layout** buttons, the view tabs (Auto, Flight, On foot, EVA) and Dim. Click them with the mouse or the pen. The panel never takes focus from the game, even when you click it. Two shortcuts work from anywhere, even mid-flight: **Ctrl+Alt+S** opens Settings and **Ctrl+Alt+P** shows or hides the panel. Settings also opens by itself the first time you start the app. If you'd rather the panel ignored the mouse completely, tick *Lock the panel* in Settings > Screen and data.

You can also right-click the tray icon for:
- **Show / Hide panel**
- **Settings…**: look (style, colour, text size), which screen the panel is on, demo or live data, voice, alerts, pit lighting, night dimming, recorder, pre-flight, start with Windows
- **Edit layout…**: the layout editor
- **Replay a session…**
- **Open the settings folder**: holds `config.js` and the `voices` folder for sound packs

The app draws the panel with Microsoft's **WebView2 Runtime**. It doesn't use Edge or any other browser, and you don't need one installed. Your layouts, settings and recordings are stored in `%LOCALAPPDATA%\SpaceSimPit`.

**WebView2**: it's part of Windows 11 and up-to-date Windows 10, but some PCs don't have it. The installer checks, and if it's missing it downloads Microsoft's installer and sets it up for you. The portable version offers to do the same the first time it starts. Both need internet for this step. To install it by hand, open [Microsoft's WebView2 page](https://developer.microsoft.com/microsoft-edge/webview2/), download the **Evergreen Bootstrapper** and run it. Then start the app again.

**In a browser instead:** `index.html` works on its own in Chrome, Edge or Firefox. Open `index.html?setup` for the Setup screen or `index.html?edit` for the editor. The three `.bat` launchers in the repository start it full screen in Edge's kiosk mode. That's the original method, kept for anyone who prefers it.

## Linux

For Star Citizen running under Wine or Proton (Lutris, the LUG helper, Steam), unpack `starboard-linux-x64.tar.gz` and run `./starboard`. It has no window of its own. It reads the game's telemetry and serves the panel:
- on the same computer at `http://localhost:8790/index.html` (add `?touch` for the tap version). Open it full screen in any browser, for example `chromium --kiosk http://localhost:8790/index.html`;
- on a tablet or phone at the address it prints, with the 6-digit code.

It looks for the passphrase in the usual Wine prefixes (`~/Games/star-citizen`, `~/.wine`, Lutris). If your game is somewhere else, start it with `SC_ROOT=/path/to/StarCitizen ./starboard`, or run `./starboard --setup` to type the passphrase, set the tap keys and change the port. Tap keys use `xdotool`, which needs X11 or XWayland. Settings are saved in `~/.config/spacesimpit/link.json`, which only you can read. Layouts and voice settings live in the browser you open it in.

## The layout editor

Open it from the tray menu (**Edit layout…**), from **Setup… → Layout**, or with `index.html?edit` in a browser. The demo feed keeps running so you can see real values while you edit. A pen or a mouse both work.

- **Move**: drag a panel. **Resize**: drag its bottom-right corner. If you drop it on top of something, it goes back where it was.
- **Change**: tap a panel. The box on the side lets you set the label, colour and exact position. For a gauge you also set what it shows, its style, scale, warning limits and callout.
- **Add gauge** puts a new gauge in the first free space. **Add panel…** brings back a panel you removed.
- **Activity** chooses which page you're editing: Flight, On foot, EVA or Pre-flight.
- **Layout** chooses which layout set you're editing. **New layout** copies the current one. Give it a name and type part of a ship's name in *Use when ship name contains*. The first layout that matches the ship you're in is used, and the default covers everything else.
- **Reset activity** puts the current page back to the built-in layout.
- **Save** stores everything in the panel's profile. A panel that's already open updates straight away. **Export** downloads `pit-layouts.json`, and **Import** loads one back.

To ship a layout with the files (for example, in your own fork), paste an export into `config.js` as `layouts: { ... }`. A layout saved in the editor takes priority over that.

## Settings

Use **Setup…** for everything day to day. `config.js` in the settings folder is optional. It sets defaults for a fresh install or a shared setup, and anything chosen in Setup wins over it. Anything you leave out keeps its default.

| Key | What it does |
|---|---|
| `look` | Default style, colour and size (address options take priority) |
| `voice` | `on`, `lang`, `name` (part of a Windows voice name), `rate`, `volume`, and `off`, a list of callout groups to mute: `shields`, `hull`, `missile`, `fuel`, `quantum`, `o2`, `radiation`, `armistice`, `crime`, `contract`, `preflight`, `gauge` |
| `lights.wled` | `host` (one address or a list) and the preset number for each state. Make presets 1 to 9 in WLED first |
| `lights.hue` | `bridge` address, `user` (see the example file for how to make one), `group`, and optional light states |
| `dim` | `from`, `to` (24-hour times) and `level` (5 to 100). `from: ''` turns it off |
| `record` | `on`, `hz`, `keep` |
| `preflight` | `on` |
| `alerts` | `on`, `banner`, `edge`, `flash` |
| `layouts` | A layout export, used when the editor hasn't saved one |

The voice uses Windows' default audio output, so set your headset as the default in Windows' sound settings. The launcher's `--autoplay-policy` flag lets the page speak without a click first.

## Address options

| Option | Values |
|---|---|
| `demo` | Built-in demo feed (a 3-minute loop through pre-flight, take-off, quantum travel, a fight, landing, a walk and an EVA) |
| `bridge=ws://HOST:PORT/pit` | Live data from a bridge |
| `style=` | `holo`, `crt`, `mfd`, `glass`, `industrial`, `gantry` |
| `colour=` | `cyan`, `amber`, `green`, `red`, `violet`, `white`, `orange`, `yellow`, `blue` |
| `size=` | `s`, `m`, `l`, `xl`, `xxl` |
| `pick` | Show the style picker |
| `edit` | Layout editor |
| `replay` or `replay=<id>` | Replay a recorded session |
| `record` | Record the demo feed as well (normally only live sessions are recorded) |
| `buttons` | Hold-to-fire button row and view tabs (off by default, because buttons belong on a Stream Deck) |
| `touch` | Tablet mode: big button row, and you tap gauges to act (the app's tablet server adds this for you) |
| `app` | Used inside the Windows app: frames come straight from the app's game link |

If no feed is given and the page is served over HTTP from a LAN host, it connects to `ws://<that host>/pit`. Otherwise it runs the demo.

## Bridge protocol

Bridge to page:
```json
{"type":"state","data":{ ...any part of the state, deep-merged... }}
{"type":"status","status":"waiting for game" | "connected" | "live" | "incompatible build"}
{"type":"dim","level":45}          // 5-100, or null to go back to the clock
```
Page to bridge (only with `?buttons` or `?touch`):
```json
{"type":"action","action":"v_lights"}       // a game action from CIG's list
{"type":"key","id":"shield_f"}              // one of the player's own key bindings (Setup > Keys for taps)
{"type":"rig","cmd":"haptics_mute"}
```
Bridge to page, after each press: `{"type":"result","action":"v_lights","status":"ok"}`. Other statuses are `offline`, `disabled`, `unknown_action`, `map_inactive`, `rate_limited`, `filtered`, `no_key` and `not_focused`.
The full state shape and how each field maps to the game's telemetry are in the comment at the top of `index.html`. The mapping follows the field catalogue in CIG's StarDeck plugin as of December 2026. Field names can change between game builds.

## Good to know

- **Focus**: the app's panel window is set never to activate, and the page ignores clicks and hides the cursor. Use borderless mode in the game.
- **What isn't in the feed**: there's no target, cargo or salvage data in the game's telemetry, so the panel doesn't show any.
- **Lights from a local file**: WLED is called with simple GET requests, which work from `file://`. Hue needs the bridge to accept cross-origin requests. If it doesn't, serve the folder over HTTP or let the bridge relay it.
- **Recordings and layouts** live in the browser profile, so they survive restarts but not deleting that folder. Export anything you want to keep.

## Credits and licence

**Data and privacy**: telemetry stays on your PC. It only reaches a tablet or phone on your own network if you turn that on and enter the code there. Nothing goes to the internet, and the author collects nothing. Settings, layouts and recordings live in `%LOCALAPPDATA%\SpaceSimPit`, so delete that folder to remove them. The passphrase is never logged. For support and privacy questions, use this repository's Issues page.

The game's telemetry API definitions (`app/proto/`, unchanged) are © Cloud Imperium Games and are used under the Star Citizen Developer Terms and Licence (`app/proto/LICENSE-RSI.txt`). They may be used for free, non-commercial Star Citizen tools only. Anyone building or distributing this tool must be 18 or over and accept those terms.

The look is drawn from scratch in the spirit of sci-fi cockpit displays. It uses no game assets or logos. Fonts (Rajdhani, Oxanium, VT323, Share Tech Mono, Inter, Barlow Condensed) load from Google Fonts under the SIL Open Font License.

Released under the MIT licence (see `LICENSE`).

Star Citizen® is a registered trademark of Cloud Imperium Rights LLC. This is an unofficial fan project, not affiliated with or endorsed by Cloud Imperium Games.
