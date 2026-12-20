#!/usr/bin/env bash
# Builds the Windows app, the installer, the portable zip and the source zip into ./dist
set -euo pipefail
cd "$(dirname "$0")"
source <(grep -E '^[A-Z_]+=' release.conf | sed 's/^\([A-Z_]*\)=\(.*\)$/\1="\2"/')
rm -rf stage dist && mkdir -p stage/app stage/aibox dist

# app
sed -i "s|public const string KofiUrl = \".*\";|public const string KofiUrl = \"$KOFI_URL\";|; s|public const string SupportUrl = \".*\";|public const string SupportUrl = \"$KOFI_URL\";|" app-src/Program.cs
sed -i "s|<Version>.*</Version>|<Version>$VERSION</Version>|" app-src/VoiceCopilot.csproj
dotnet publish app-src/VoiceCopilot.csproj -c Release -o stage/app --nologo -v q
rm -f stage/app/*.pdb; rm -rf stage/app/runtimes/win-arm64 stage/app/runtimes/win-x86

# docs, with the Ko-fi link and support contact filled in
fill() { sed "s|\[KOFI_URL\]|$KOFI_URL|g; s|KOFI_URL|$KOFI_URL|g; s|\[SUPPORT_CONTACT\]|$SUPPORT_CONTACT|g; s|SUPPORT_CONTACT|$SUPPORT_CONTACT|g" "$1"; }
fill docs/README.md > stage/app/README.md
fill docs/BEFORE-YOU-INSTALL.txt > stage/app/BEFORE-YOU-INSTALL.txt
python3 tools-mkhtml.py stage/app/README.md stage/app/README.html
cp LICENSE stage/app/LICENSE
cp app-src/proto/LICENSE-RSI.txt app-src/proto/NOTICE-StarDeck.txt stage/app/
cp app-src/copilot.ico stage/app/
for f in aibox/*.sh; do fill "$f" > "stage/aibox/$(basename "$f")"; done
cp stage/app/README.html stage/aibox/README.html

# installer + portable + source
makensis -V2 -DVER="$VERSION" -DKOFI="$KOFI_URL" -DSRC=stage -DOUT=dist/SC-Voice-Copilot-Setup.exe setup.nsi
(cd stage && mkdir -p "portable/SC Voice Copilot" && cp -r app/* "portable/SC Voice Copilot/" && cp -r aibox "portable/SC Voice Copilot/AI box (Linux)" \
  && cd portable && zip -qr ../../dist/SC-Voice-Copilot-Portable.zip "SC Voice Copilot")
zip -qr dist/sc-voice-copilot-source.zip app-src aibox docs LICENSE release.conf setup.nsi build.sh tools-mkhtml.py README-DEV.md .gitignore -x 'app-src/bin/*' 'app-src/obj/*'
ls -la dist
