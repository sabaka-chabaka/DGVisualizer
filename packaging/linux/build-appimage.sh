#!/bin/bash
set -euo pipefail

PUBLISH_DIR="${1:-./publish}"
OUTPUT_DIR="${2:-.}"
VERSION="${3:-1.0.0}"
APP_DIR="AppDir"

echo "Building AppImage package for DGVisualizer v${VERSION}..."

rm -rf "${APP_DIR}"
mkdir -p "${APP_DIR}/usr/bin"
mkdir -p "${APP_DIR}/usr/share/applications"
mkdir -p "${APP_DIR}/usr/share/icons/hicolor/scalable/apps"

cp -r "${PUBLISH_DIR}"/* "${APP_DIR}/usr/bin/"
chmod +x "${APP_DIR}/usr/bin/DGVisualizer.UI"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cp "${SCRIPT_DIR}/dgvisualizer.desktop" "${APP_DIR}/dgvisualizer.desktop"
cp "${SCRIPT_DIR}/dgvisualizer.desktop" "${APP_DIR}/usr/share/applications/dgvisualizer.desktop"

if [ -f "${SCRIPT_DIR}/dgvisualizer.svg" ]; then
    cp "${SCRIPT_DIR}/dgvisualizer.svg" "${APP_DIR}/dgvisualizer.svg"
    cp "${SCRIPT_DIR}/dgvisualizer.svg" "${APP_DIR}/usr/share/icons/hicolor/scalable/apps/dgvisualizer.svg"
    cp "${SCRIPT_DIR}/dgvisualizer.svg" "${APP_DIR}/.DirIcon"
fi

cat <<'EOF' > "${APP_DIR}/AppRun"
#!/bin/sh
HERE="$(dirname "$(readlink -f "$0")")"
exec "$HERE/usr/bin/DGVisualizer.UI" "$@"
EOF
chmod +x "${APP_DIR}/AppRun"

if ! command -v appimagetool >/dev/null 2>&1; then
    if [ ! -f "appimagetool-x86_64.AppImage" ]; then
        echo "Downloading appimagetool..."
        wget -q -O appimagetool-x86_64.AppImage https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage
        chmod +x appimagetool-x86_64.AppImage
    fi
    APPIMAGETOOL="./appimagetool-x86_64.AppImage"
else
    APPIMAGETOOL="appimagetool"
fi

mkdir -p "${OUTPUT_DIR}"
ARCH=x86_64 "${APPIMAGETOOL}" --appimage-extract-and-run "${APP_DIR}" "${OUTPUT_DIR}/DGVisualizer-x86_64.AppImage"
rm -rf "${APP_DIR}"

echo "Successfully built ${OUTPUT_DIR}/DGVisualizer-x86_64.AppImage"
