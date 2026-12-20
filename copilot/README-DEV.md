# SC Voice Copilot: building from source

- Windows app: C# (.NET 10, WinForms) in `app-src/`. Builds on Windows or Linux (`EnableWindowsTargeting`).
- `app-src/shared/GameLink.cs` and `KeyInput.cs` are shared with the Star Citizen Telemetry App (the game link).
- `app-src/proto/` holds CIG's Game Telemetry API definitions: their licence is in `proto/LICENSE-RSI.txt`.
- `aibox/` holds the Linux AI box scripts. `docs/` holds the read me and the before-you-install text.
- `release.conf` sets the Ko-fi link, support contact and version. `build.sh` needs the .NET 10 SDK, NSIS (`makensis`), Python 3 with `markdown`, and `zip`.
