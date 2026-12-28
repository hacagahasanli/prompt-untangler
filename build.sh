#!/bin/zsh
# Builds build/PromptUntangler.app and copies it into ~/Applications (or the folder given as the first argument).
# Quit the running app first; files are overwritten in place, nothing is deleted.
# For one app that runs on both kinds of Mac: ARCHS="arm64 x86_64" ./build.sh
set -e
cd "${0:A:h}"
command -v swiftc >/dev/null || { echo "Xcode Command Line Tools are missing. Run: xcode-select --install"; exit 1; }
command -v claude >/dev/null || echo "Note: the claude command was not found. Install Claude Code and sign in before using Prompt Untangler."
app=build/PromptUntangler.app
mkdir -p $app/Contents/MacOS $app/Contents/Resources build/icon.iconset
if [[ ! -f $app/Contents/Resources/icon.icns || tools/main.swift -nt $app/Contents/Resources/icon.icns || Sources/Mascot.swift -nt $app/Contents/Resources/icon.icns ]]; then
  swiftc Sources/Mascot.swift tools/main.swift -o build/icon && build/icon build/icon.iconset
  iconutil -c icns build/icon.iconset -o $app/Contents/Resources/icon.icns
fi
parts=()
for arch in ${=ARCHS:-$(uname -m)}; do
  swiftc -swift-version 5 -O -target $arch-apple-macosx13.0 Sources/*.swift -o build/PromptUntangler-$arch
  parts+=(build/PromptUntangler-$arch)
done
lipo -create $parts -output $app/Contents/MacOS/PromptUntangler
cat > $app/Contents/Info.plist <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>io.github.hacagahasanli.prompt-untangler</string>
<key>CFBundleName</key><string>Prompt Untangler</string>
<key>CFBundleDisplayName</key><string>Prompt Untangler</string>
<key>CFBundleExecutable</key><string>PromptUntangler</string>
<key>CFBundleIconFile</key><string>icon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>1.5.1</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>LSUIElement</key><true/>
</dict></plist>
P
codesign --force --sign - $app 2>/dev/null
dest="${1:-$HOME/Applications}"
mkdir -p "$dest"
ditto $app "$dest/PromptUntangler.app"
echo "$dest/PromptUntangler.app"
