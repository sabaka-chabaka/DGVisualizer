#!/bin/bash
set -euo pipefail

PUBLISH_DIR="${1:-./publish}"
OUTPUT_DIR="${2:-.}"
VERSION="${3:-1.0.0}"
ARCH="amd64"
PKG_DIR="deb-pkg"

echo "Building .deb package for DGVisualizer v${VERSION}..."

rm -rf "${PKG_DIR}"
mkdir -p "${PKG_DIR}/DEBIAN"
mkdir -p "${PKG_DIR}/opt/dgvisualizer"
mkdir -p "${PKG_DIR}/usr/local/bin"
mkdir -p "${PKG_DIR}/usr/share/applications"
mkdir -p "${PKG_DIR}/usr/share/icons/hicolor/scalable/apps"

cp -r "${PUBLISH_DIR}"/* "${PKG_DIR}/opt/dgvisualizer/"
chmod +x "${PKG_DIR}/opt/dgvisualizer/DGVisualizer.UI"
ln -sf /opt/dgvisualizer/DGVisualizer.UI "${PKG_DIR}/usr/local/bin/dgvisualizer"

cat <<EOF > "${PKG_DIR}/DEBIAN/control"
Package: dgvisualizer
Version: ${VERSION}
Section: utils
Priority: optional
Architecture: ${ARCH}
Maintainer: DGVisualizer Team
Description: DGVisualizer Application
 An interactive C# project dependency graph visualizer for modern Visual Studio / Rider solutions (.slnx).
EOF

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cp "${SCRIPT_DIR}/dgvisualizer.desktop" "${PKG_DIR}/usr/share/applications/dgvisualizer.desktop"
if [ -f "${SCRIPT_DIR}/dgvisualizer.svg" ]; then
    cp "${SCRIPT_DIR}/dgvisualizer.svg" "${PKG_DIR}/usr/share/icons/hicolor/scalable/apps/dgvisualizer.svg"
fi

mkdir -p "${OUTPUT_DIR}"
dpkg-deb --build "${PKG_DIR}" "${OUTPUT_DIR}/DGVisualizer-linux-x64.deb"
rm -rf "${PKG_DIR}"

echo "Successfully built ${OUTPUT_DIR}/DGVisualizer-linux-x64.deb"
