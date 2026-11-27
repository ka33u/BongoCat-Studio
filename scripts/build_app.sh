#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
APP_NAME="BongoCat"
DIST_DIR="$PROJECT_DIR/dist"
APP_BUNDLE="$DIST_DIR/${APP_NAME}.app"
CONTENTS_DIR="$APP_BUNDLE/Contents"
MACOS_DIR="$CONTENTS_DIR/MacOS"
RESOURCES_DIR="$CONTENTS_DIR/Resources"

echo "🔨 Building ${APP_NAME} (release)..."
cd "$PROJECT_DIR"
export TMPDIR="/tmp/bongocat-tmp"
export CLANG_MODULE_CACHE_PATH="/tmp/bongocat-module-cache"
mkdir -p "$TMPDIR" "$CLANG_MODULE_CACHE_PATH" "$DIST_DIR"

SDK_PATH="$(xcrun --show-sdk-path)"
ARCH="$(uname -m)"
BIN_PATH="$DIST_DIR/BongoCatApp"

SWIFT_FILES=()
while IFS= read -r f; do
  SWIFT_FILES+=("$f")
done < <(find "$PROJECT_DIR/Sources/BongoCatApp" -name "*.swift" | sort)

swiftc \
  -O \
  -sdk "$SDK_PATH" \
  -target "${ARCH}-apple-macosx13.0" \
  -module-cache-path "$CLANG_MODULE_CACHE_PATH" \
  -framework AppKit \
  -framework SwiftUI \
  -framework Combine \
  -framework ApplicationServices \
  -framework AVFoundation \
  -framework QuartzCore \
  "${SWIFT_FILES[@]}" \
  -o "$BIN_PATH"

if [ ! -f "$BIN_PATH" ]; then
  echo "❌ Build output not found at $BIN_PATH"
  exit 1
fi

echo "📦 Packaging ${APP_BUNDLE}..."
rm -rf "$APP_BUNDLE"
mkdir -p "$MACOS_DIR" "$RESOURCES_DIR"
cp "$BIN_PATH" "$MACOS_DIR/$APP_NAME"
rm -f "$BIN_PATH"
chmod +x "$MACOS_DIR/$APP_NAME"

# Generate crisp app icon using macOS AppKit via swift one-liner + iconutil
ICONSET_DIR="$DIST_DIR/AppIcon.iconset"
rm -rf "$ICONSET_DIR"
mkdir -p "$ICONSET_DIR"

swift -module-cache-path "$CLANG_MODULE_CACHE_PATH" - "$ICONSET_DIR" <<'EOF'
import AppKit
import Foundation

let iconsetPath = CommandLine.arguments[1]

func renderIcon(size: Int) -> Data? {
    let s = CGFloat(size)
    let rep = NSBitmapImageRep(
        bitmapDataPlanes: nil,
        pixelsWide: size,
        pixelsHigh: size,
        bitsPerSample: 8,
        samplesPerPixel: 4,
        hasAlpha: true,
        isPlanar: false,
        colorSpaceName: .deviceRGB,
        bytesPerRow: 0,
        bitsPerPixel: 0
    )!
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    guard let ctx = NSGraphicsContext.current?.cgContext else { return nil }

    let rect = CGRect(x: 0, y: 0, width: s, height: s)
    let inset = s * 0.06
    let bgRect = rect.insetBy(dx: inset, dy: inset)
    let bgPath = CGPath(roundedRect: bgRect, cornerWidth: s * 0.22, cornerHeight: s * 0.22, transform: nil)

    // Warm gradient background
    ctx.saveGState()
    ctx.addPath(bgPath)
    ctx.clip()
    let colors = [
        CGColor(red: 1.0, green: 0.78, blue: 0.84, alpha: 1),
        CGColor(red: 0.99, green: 0.89, blue: 0.72, alpha: 1)
    ] as CFArray
    if let grad = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(), colors: colors, locations: [0, 1]) {
        ctx.drawLinearGradient(grad, start: CGPoint(x: 0, y: s), end: CGPoint(x: s, y: 0), options: [])
    }
    ctx.restoreGState()

    // Ears
    let earFill = CGColor(red: 1, green: 1, blue: 1, alpha: 1)
    let strokeCol = CGColor(red: 0.16, green: 0.16, blue: 0.20, alpha: 1)
    let pinkCol = CGColor(red: 1.0, green: 0.68, blue: 0.76, alpha: 1)
    let lw = max(2.0, s * 0.028)

    for dir in [-1.0, 1.0] {
        let d = CGFloat(dir)
        let ear = CGMutablePath()
        ear.move(to: CGPoint(x: s * 0.5 + d * s * 0.12, y: s * 0.62))
        ear.addQuadCurve(to: CGPoint(x: s * 0.5 + d * s * 0.26, y: s * 0.83), control: CGPoint(x: s * 0.5 + d * s * 0.13, y: s * 0.77))
        ear.addQuadCurve(to: CGPoint(x: s * 0.5 + d * s * 0.30, y: s * 0.54), control: CGPoint(x: s * 0.5 + d * s * 0.32, y: s * 0.68))
        ear.closeSubpath()
        ctx.setFillColor(earFill)
        ctx.addPath(ear)
        ctx.fillPath()
        ctx.setStrokeColor(strokeCol)
        ctx.setLineWidth(lw)
        ctx.setLineJoin(.round)
        ctx.addPath(ear)
        ctx.strokePath()
    }

    // Head
    let headRect = CGRect(x: s * 0.20, y: s * 0.23, width: s * 0.60, height: s * 0.48)
    ctx.setFillColor(earFill)
    ctx.fillEllipse(in: headRect)
    ctx.setStrokeColor(strokeCol)
    ctx.setLineWidth(lw)
    ctx.strokeEllipse(in: headRect)

    // Eyes
    ctx.setFillColor(strokeCol)
    ctx.fillEllipse(in: CGRect(x: s * 0.34, y: s * 0.45, width: s * 0.085, height: s * 0.085))
    ctx.fillEllipse(in: CGRect(x: s * 0.575, y: s * 0.45, width: s * 0.085, height: s * 0.085))

    // Blush
    ctx.setFillColor(pinkCol)
    ctx.fillEllipse(in: CGRect(x: s * 0.26, y: s * 0.38, width: s * 0.10, height: s * 0.055))
    ctx.fillEllipse(in: CGRect(x: s * 0.64, y: s * 0.38, width: s * 0.10, height: s * 0.055))

    // Cute w mouth
    let mouth = CGMutablePath()
    mouth.move(to: CGPoint(x: s * 0.43, y: s * 0.41))
    mouth.addQuadCurve(to: CGPoint(x: s * 0.50, y: s * 0.41), control: CGPoint(x: s * 0.465, y: s * 0.36))
    mouth.addQuadCurve(to: CGPoint(x: s * 0.57, y: s * 0.41), control: CGPoint(x: s * 0.535, y: s * 0.36))
    ctx.setStrokeColor(strokeCol)
    ctx.setLineWidth(lw * 0.85)
    ctx.setLineCap(.round)
    ctx.addPath(mouth)
    ctx.strokePath()

    NSGraphicsContext.restoreGraphicsState()
    return rep.representation(using: .png, properties: [:])
}

let sizes = [
    ("icon_16x16.png", 16),
    ("icon_16x16@2x.png", 32),
    ("icon_32x32.png", 32),
    ("icon_32x32@2x.png", 64),
    ("icon_128x128.png", 128),
    ("icon_128x128@2x.png", 256),
    ("icon_256x256.png", 256),
    ("icon_256x256@2x.png", 512),
    ("icon_512x512.png", 512),
    ("icon_512x512@2x.png", 1024)
]

for (name, px) in sizes {
    if let data = renderIcon(size: px) {
        let url = URL(fileURLWithPath: iconsetPath).appendingPathComponent(name)
        try? data.write(to: url)
    }
}
EOF

if command -v iconutil >/dev/null 2>&1; then
  iconutil -c icns "$ICONSET_DIR" -o "$RESOURCES_DIR/AppIcon.icns" || true
fi
rm -rf "$ICONSET_DIR"

cat > "$CONTENTS_DIR/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>zh_CN</string>
    <key>CFBundleExecutable</key>
    <string>BongoCat</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundleIdentifier</key>
    <string>com.custom.bongocat.studio</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>BongoCat</string>
    <key>CFBundleDisplayName</key>
    <string>桌面打字猫 BongoCat</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>CFBundleVersion</key>
    <string>1</string>
    <key>LSMinimumSystemVersion</key>
    <string>13.0</string>
    <key>LSUIElement</key>
    <true/>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

echo "🔏 Ad-hoc signing ${APP_BUNDLE}..."
codesign --force --deep --sign - "$APP_BUNDLE" >/dev/null 2>&1 || true

echo "✅ Build succeeded: $APP_BUNDLE"
