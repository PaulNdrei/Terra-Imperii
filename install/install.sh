#!/bin/sh
# Installs Terra Imperii on Linux or macOS for this user: curl -fsSL https://github.com/guplem/Terra-Imperii/releases/latest/download/install.sh | sh
set -eu
from="${TERRA_RELEASE_URL:-https://github.com/guplem/Terra-Imperii/releases/latest/download}"
root="${TERRA_INSTALL_DIR:-$HOME/.local/share/terra-imperii}"
system="$(uname -s)"
if [ "$system" = Darwin ]; then
  # `uname -m` can say x86_64 on Apple Silicon, when the terminal runs in the translator for Intel programs.
  [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = 1 ] || { echo "Terra Imperii needs a Mac with Apple Silicon (M1 or newer)." >&2; exit 1; }
  zip=terra-imperii-macos-arm64.zip
  launcher=terra-imperii-launcher-macos-arm64
  sha256() { shasum -a 256 "$1" | cut -d' ' -f1; }
else
  zip=terra-imperii-linux-x64.zip
  launcher=terra-imperii-launcher-linux-x64
  sha256() { sha256sum "$1" | cut -d' ' -f1; }
fi
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$root/versions"
echo "Downloading Terra Imperii..."
for name in SHA256SUMS "$zip" "$launcher"; do curl -fsSL "$from/$name" -o "$work/$name"; done
version="$(sed -n '1s/^# version \([0-9.]*\)$/\1/p' "$work/SHA256SUMS")"
[ -n "$version" ] || { echo "The release has no version." >&2; exit 1; }
for name in "$zip" "$launcher"; do
  hash="$(sha256 "$work/$name")"
  grep -qx "$hash  $name" "$work/SHA256SUMS" || { echo "$name is damaged. Try again." >&2; exit 1; }
done
target="$root/versions/$version"
# Always a fresh copy, so this command also repairs a damaged game.
fresh="$target.$$.tmp"
unzip -q "$work/$zip" -d "$fresh"
rm -rf "$target"
mv "$fresh" "$target"
install -m 755 "$work/$launcher" "$root/TerraImperii"
if [ -n "${TERRA_NO_SHORTCUT:-}" ]; then
  :
elif [ "$system" = Darwin ]; then
  # A small app that only starts the launcher, so the game is in the applications and in Spotlight.
  app="${TERRA_SHORTCUT_DIR:-$HOME/Applications}/Terra Imperii.app/Contents"
  mkdir -p "$app/MacOS" "$app/Resources"
  cp "$target/TerraImperiiGame.app/Contents/Resources/icon.icns" "$app/Resources/icon.icns"
  printf '#!/bin/sh\nexec "%s"\n' "$root/TerraImperii" > "$app/MacOS/start"
  chmod 755 "$app/MacOS/start"
  cat > "$app/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Terra Imperii</string>
<key>CFBundleIdentifier</key><string>com.triunitystudios.terra-imperii.start</string>
<key>CFBundleExecutable</key><string>start</string>
<key>CFBundleIconFile</key><string>icon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>LSArchitecturePriority</key><array><string>arm64</string></array>
<key>LSUIElement</key><true/>
</dict></plist>
PLIST
else
  menu="${TERRA_SHORTCUT_DIR:-$HOME/.local/share/applications}"
  mkdir -p "$menu"
  # Outside the folder of the version, because an update deletes that folder later.
  cp "$target/icon.png" "$root/TerraImperii.png"
  printf '[Desktop Entry]\nType=Application\nName=Terra Imperii\nExec="%s"\nIcon=%s\nCategories=Game;\n' "$root/TerraImperii" "$root/TerraImperii.png" > "$menu/terra-imperii.desktop"
fi
echo "Terra Imperii $version is ready. Open it from your applications."
