# SC Voice Copilot

A free, unofficial voice copilot for Star Citizen. You talk, it answers out loud in character and does what you ask in the game. No subscription, ever.

> Fan-made. Not made or endorsed by Cloud Imperium Games or Roberts Space Industries.

**It's free, and it always will be.** If it helps you and you'd like to say thanks, you can [buy me a coffee on Ko-fi](KOFI_URL) ♥

---

## Quick start (5 minutes)

1. **In Star Citizen:** Options > Comms > Game Telemetry: switch it **on**. For voice actions, also switch on **telemetry actions** there.
2. **The copilot opens Setup by itself the first time.** (Later: right-click its icon by the clock > Setup….)
3. **Brain tab: pick one of the two free routes:**
   - **My own AI box:** see [Route 1](#route-1-your-own-ai-box-linux). Type the box's address, press **Test**, then **Save**.
   - **A free API key:** pick **Google Gemini**, press **Get a free key**, sign in, make a key, paste it, press **Test**, then **Save**. Optional: add a Groq key as the backup for days you hit Google's limit.
4. **Talking tab:** pick your microphone. Press **Set button…** and press the key, mouse button or HOTAS button you'll hold to talk. Pick one that does nothing in Star Citizen.
5. **Voice tab:** pick a personality and a voice, and press **Test voice**.
6. Hold your talk button and say **"gear down"**. 🛬

The first time you talk, it downloads its speech model (148 MB) unless the AI box does the hearing.

---

## The two free routes

| | Route 1: your own AI box | Route 2: free API key |
|---|---|---|
| Cost | Free (a spare PC you already have) | Free |
| Setup | Run one script on the box | Paste a key |
| Daily limits | None | Yes, set by the company and they change |
| Privacy | Nothing leaves your house | What you say to the AI goes to that company |
| Ship status for the AI | Yes, if you allow it | Never sent |
| Cleverness | Good (a local 9B model) | Better |
| Gaming PC load | Almost none | A little CPU while you speak |

Both routes answer **instant commands** and **status questions** on your PC, without the AI, so those never use up a free limit.

### Route 1: your own AI box (Linux)

Any spare Linux PC on your home network with an NVIDIA graphics card. 8 GB of video memory (a GTX 1070/1080 or better) runs a good model. Ubuntu 24.04 or newer is easiest.

1. Copy the **AI box** folder to the box (or download `install-aibox.sh` on it).
2. On the box, run: `bash install-aibox.sh`
3. It installs:
   - **Ollama**, the AI brain, on the graphics card (port 11434). It picks a model to suit your card: `qwen3.5:9b` on 8 GB.
   - **Speaches**, Whisper speech recognition and Kokoro voices, on the CPU (port 8000), in Docker.
   - Both start by themselves whenever the box boots.
4. It prints the box's address at the end. Type that into the copilot's Setup > Brain.

**GTX 10-series (Pascal) cards:** NVIDIA's 580 driver series is the last that supports them. Keep that driver; a newer driver series would push the AI onto the CPU.

**Security:** these services have no passwords. They're for your home network only. **Never forward ports 11434 or 8000 on your router.**

Options: `--model llama3.1:8b` picks a different model; `--no-speech` installs the brain only (hearing and voice stay on the gaming PC). `uninstall-aibox.sh` removes it all again.

### Route 2: a free API key

| Service | Get a key | Notes (December 2026) |
|---|---|---|
| **Google Gemini** (recommended) | [aistudio.google.com/apikey](https://aistudio.google.com/apikey) | The most generous free tier. No card needed. In the UK, EEA and Switzerland free-tier data isn't used to improve Google's products; elsewhere it may be. |
| **Groq** (good backup) | [console.groq.com/keys](https://console.groq.com/keys) | Very fast. No card. Only about 100 requests a day per model since December 2026. |
| **Other** | | Any OpenAI-compatible service: type its address and model. |

When the first service says "limit reached", the copilot moves on to the backup. If both are out, it says so, and instant commands keep working.

---

## Talking to it

- **Push to talk** (default): hold your button, speak, let go. A short beep means it heard you.
- **Voice activation:** just talk. With **"start with my name"** on (recommended), say its name first: *"Copilot, gear down."* Use a headset so it doesn't hear the game.
- Say **"stop"** or **"quiet"** to cut it off, and **"forget that"** to start a fresh conversation.
- **Right-click the tray icon > Talk log** shows what it heard, what it said and what it did. Handy when it mishears you.

### Instant commands (no AI, no internet)

Things like *gear down / gear up, request landing, flight ready, shields on/off, weapons hot/cold, lights on/off, open/close/lock the doors, quantum mode, scan, decoupled, G-safe on/off, VTOL on/off, lock gimbals, hail, mobiGlas, starmap, helmet, wipe visor, night vision*, and more.

Edit them: tray icon > **Edit instant commands**, save in Notepad, then **Reload instant commands**. Each command has:

```json
{ "say": ["gear down", "lower the gear"], "action": "v_deploy_landing_system", "reply": "Gear down." }
```

- `say`: the phrases. Capitals, punctuation, "please" and its name are ignored.
- `action`: one of Star Citizen's official game actions (full list below).
- `keys`: **or** one of *your* Star Citizen key bindings, for things the official list doesn't have, e.g. `"ctrl+KeyS"`, `"Numpad8"`, `"ralt+KeyB"`. Only fires while Star Citizen is the window in front.
- `reply`: what it says back. Leave it out for a beep.

**Shield faces** (*boost front shields* and so on) are in the file with an empty `keys`, because the game's action list doesn't have them. Put your own shield keybinds in there to switch them on. Decoys and noise default to Star Citizen's standard **H** and **J**.

**Eject, self destruct and jettison cargo** need you to say **"confirm"** straight after.

### Status questions (answered from the game, no AI)

*How's my fuel? · Quantum fuel? · Shield status? · Hull? · Speed? · Altitude? · Where am I? · Any CrimeStat? · How much money have I got? · Oxygen? · Health? · ETA? · What's the mission?*

### Everything else goes to the AI

Lore, advice, banter, and orders it can work out: *"Lights on and gear down."* *"Get the weapons ready."* *"What's the difference between SCM and NAV?"*

The AI can use the same official game actions and your keybind commands, with firm rules: only what you asked for in that sentence, at most three actions at once, never on its own initiative, and it only says something worked if the game said so.

---

## Settings

| Tab | What's there |
|---|---|
| **Brain** | AI box or free API key, model, backup service, and whether the AI box may read your ship status |
| **Talking** | Microphone and level meter, push-to-talk button or voice activation, its name, sensitivity, speech model on this PC (fast or more accurate) |
| **Voice** | Personality (Standard, Deadpan, Smug AI, Butler, Ship computer, or your own words), Windows voice, AI box Kokoro voice, speed, volume, beeps |
| **Game** | Telemetry passphrase (normally found by itself) and voice actions on or off |

**More Windows voices:** Windows Settings > Time & language > Speech > Add voices. English (United Kingdom) has several.

Settings live in `%LOCALAPPDATA%\SCVoiceCopilot`: `settings.json`, `commands.json`, and the speech models.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| "I can't reach the game" | Star Citizen running? Options > Comms > Game Telemetry **on**? Setup > Game shows the link status. |
| Actions say "the game isn't accepting actions" | Switch on telemetry actions in the same Comms settings. |
| A keybind command says SC must be in front | Click into the game first. Key presses only go to Star Citizen, never to other windows. |
| It mishears ship and place names | Setup > Talking > **More accurate** speech model, or let the AI box do the hearing. |
| Voice activation reacts to the game | Use a headset, keep "start with my name" on, and turn the sensitivity down. |
| AI box Test fails | Same network? Box address right? On the box: `systemctl status ollama` and `sudo docker logs speaches`. |
| "Hit today's free limit" | Add a backup key, wait for the reset, or set up an AI box. |

---

## Game actions it can use

Star Citizen's official list (December 2026). The game itself has the final say on what it accepts.

| Group | Actions |
|---|---|
| lights controller | `v_lights`, `v_lights_off`, `v_lights_on` |
| player | `mobiglas`, `toggleEquipHelmet`, `toggle_flashlight`, `v_starmap`, `visor_wipe` |
| player choice | `pc_pit_inventory` |
| player emotes | `emote_agree`, `emote_angry`, `emote_atease`, `emote_attention`, `emote_blah`, `emote_bored`, `emote_bow`, `emote_burp`, `emote_cheer`, `emote_chicken`, `emote_clap`, `emote_come`, `emote_cry`, `emote_dance`, `emote_disagree`, `emote_failure`, `emote_flex`, `emote_flirt`, `emote_gasp`, `emote_gloat`, `emote_greet`, `emote_laugh`, `emote_launch`, `emote_point`, `emote_rude`, `emote_salute`, `emote_sit`, `emote_sleep`, `emote_smell`, `emote_taunt`, `emote_threaten`, `emote_wait`, `emote_wave`, `emote_whistle` |
| player input optical tracking | `foip_cyclechannel`, `foip_pushtotalk`, `foip_pushtotalk_proximity`, `foip_viewownplayer`, `headtrack_enabled`, `headtrack_recenter_device`, `hmd_recenter`, `hmd_theater_mode_toggle`, `hmd_toggle` |
| seat general | `v_close_all_doors`, `v_lock_all_doors`, `v_lock_all_ports`, `v_open_all_doors`, `v_toggle_all_doorlocks`, `v_toggle_all_doors`, `v_toggle_all_portlocks`, `v_unlock_all_doors`, `v_unlock_all_ports`, `v_eject`, `v_emergency_exit`, `v_enter_remote_turret_1`, `v_enter_remote_turret_2`, `v_enter_remote_turret_3`, `v_light_amplification_off`, `v_light_amplification_on`, `v_light_amplification_toggle`, `v_operator_mode_cycle_back`, `v_operator_mode_cycle_forward`, `v_set_flight_mode`, `v_set_guns_mode`, `v_set_mining_mode`, `v_set_quantum_mode`, `v_set_refuel_mode`, `v_set_salvage_mode`, `v_set_scan_mode` |
| spaceship docking | `v_toggle_docking_request` |
| spaceship general | `v_flightready`, `v_self_destruct` |
| spaceship mining | `v_toggle_mining_laser_type`, `v_mining_use_consumable1`, `v_mining_use_consumable2`, `v_mining_use_consumable3`, `v_mining_use_permanent_modifier`, `v_jettison_volatile_cargo` |
| spaceship movement | `v_atc_request`, `v_atc_loading_area_request`, `v_toggle_landing_system`, `v_deploy_landing_system`, `v_retract_landing_system`, `v_flight_advanced_hud_off`, `v_flight_advanced_hud_on`, `v_flight_advanced_hud_toggle`, `v_ifcs_toggle_gforce_safety`, `v_ifcs_gsafe_on`, `v_ifcs_gsafe_off`, `v_ifcs_command_off`, `v_ifcs_command_on`, `v_ifcs_command_toggle`, `v_ifcs_core_off`, `v_ifcs_core_on`, `v_ifcs_core_toggle`, `v_ifcs_gravity_compensation_off`, `v_ifcs_gravity_compensation_on`, `v_ifcs_gravity_compensation_toggle`, `v_ifcs_proximity_assist_off`, `v_ifcs_proximity_assist_on`, `v_ifcs_proximity_assist_toggle`, `v_ifcs_reset_gmeter_max`, `v_ifcs_speed_limiter_off`, `v_ifcs_speed_limiter_on`, `v_ifcs_speed_limiter_toggle`, `v_ifcs_speed_limiter_down`, `v_ifcs_speed_limiter_up`, `v_ifcs_stability_off`, `v_ifcs_stability_on`, `v_ifcs_stability_toggle`, `v_ifcs_toggle_esp`, `v_ifcs_vector_decoupling_off`, `v_ifcs_vector_decoupling_on`, `v_ifcs_vector_decoupling_toggle`, `v_ifcs_wind_compensation_off`, `v_ifcs_wind_compensation_on`, `v_ifcs_wind_compensation_toggle`, `v_ifcs_throttle_swap_mode`, `v_ifcs_throttle_set_sticky`, `v_ifcs_throttle_set_normal`, `v_master_mode_cycle`, `v_master_mode_set_nav`, `v_master_mode_set_scm`, `v_transform_cycle`, `v_transform_deploy`, `v_transform_retract`, `v_vtol_off`, `v_vtol_on`, `v_vtol_toggle` |
| spaceship power | `v_power_set_off`, `v_power_set_on`, `v_power_set_shields_off`, `v_power_set_shields_on`, `v_power_set_thrusters_off`, `v_power_set_thrusters_on`, `v_power_set_weapons_off`, `v_power_set_weapons_on`, `v_power_toggle`, `v_power_toggle_shields`, `v_power_toggle_thrusters`, `v_power_toggle_weapons` |
| spaceship quantum | `v_toggle_qdrive_engagement` |
| spaceship radar | `v_invoke_ping` |
| spaceship salvage | `v_salvage_toggle_gimbal_mode`, `v_salvage_reset_gimbal`, `v_salvage_increase_beam_spacing`, `v_salvage_decrease_beam_spacing`, `v_salvage_toggle_beam_spacing_axis`, `v_salvage_focus_all_heads`, `v_salvage_focus_left`, `v_salvage_focus_right`, `v_salvage_focus_fracture`, `v_salvage_focus_disintegrate`, `v_salvage_cycle_modifiers_focused`, `v_salvage_cycle_modifiers_left`, `v_salvage_cycle_modifiers_right`, `v_salvage_cycle_modifiers_structural`, `tractor_beam_vehicle_increase_distance`, `tractor_beam_vehicle_decrease_distance` |
| spaceship scanning | `v_scanning_trigger_scan`, `v_inc_scan_focus_level`, `v_dec_scan_focus_level` |
| spaceship target hailing | `v_target_hail` |
| spaceship weapons | `v_weapon_gimbals_state_set_locked`, `v_weapon_gimbals_state_set_unlocked`, `v_weapon_gimbals_state_toggle`, `v_weapon_pip_combination_type_set_combined_weapon_group`, `v_weapon_pip_combination_type_set_single`, `v_weapon_pip_combination_type_toggle`, `v_weapon_pip_fade_off`, `v_weapon_pip_fade_on`, `v_weapon_pip_fade_toggle`, `v_weapon_pip_prec_line_off`, `v_weapon_pip_prec_line_on`, `v_weapon_pip_prec_line_toggle`, `v_weapon_pip_set_lag`, `v_weapon_pip_set_lead`, `v_weapon_pip_toggle_lead_lag`, `v_weapon_staggered_fire_off`, `v_weapon_staggered_fire_on`, `v_weapon_staggered_fire_toggle`, `v_weapon_ui_scale_off`, `v_weapon_ui_scale_on`, `v_weapon_ui_scale_toggle` |

---

## Privacy

- Speech becomes text on your PC or on your own AI box. Recordings are never saved.
- **AI box route:** nothing leaves your home network.
- **Free API route:** only the text of what you say *to the AI* goes to the service you picked, under its terms. Instant commands and status questions never leave your PC. **Game telemetry is never sent to a cloud service.**
- No accounts, analytics or tracking. API keys are encrypted for your Windows account.
- Support and privacy contact: SUPPORT_CONTACT

## Licences

- SC Voice Copilot: MIT licence (see LICENSE).
- Star Citizen Game Telemetry API definitions: © Cloud Imperium Rights LLC, under the Star Citizen Developer Terms and Licence (see LICENSE-RSI.txt). Star Citizen® is a trademark of Cloud Imperium Rights LLC.
- Uses [NAudio](https://github.com/naudio/NAudio) (MIT), [Whisper.net](https://github.com/sandrohanea/whisper.net) and [whisper.cpp](https://github.com/ggml-org/whisper.cpp) (MIT), OpenAI Whisper model weights (MIT), gRPC for .NET (Apache 2.0) and Google.Protobuf (BSD-3-Clause).
- The AI box script installs [Ollama](https://github.com/ollama/ollama) (MIT), [Speaches](https://github.com/speaches-ai/speaches) (MIT) and [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) (Apache 2.0) from their official sources.

---

**Enjoying it?** It's free for everyone. If you'd like to help, [buy me a coffee on Ko-fi](KOFI_URL) ♥
