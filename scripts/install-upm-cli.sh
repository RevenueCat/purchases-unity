#!/usr/bin/env bash
# Installs a pinned version of Unity's Package Manager CLI (used to sign UPM packages) on Linux x64.
#
# Unity's own install.sh checks the download against a checksum served by the same CDN, which does
# not protect against a compromised CDN. This downloads the release directly and checks it against
# the checksum committed here, so nothing runs unless it is the exact binary that was reviewed.
#
# Renovate opens a PR when a new version is out, but it only changes the version, so CI fails on
# that PR until the checksum is set too. Published checksum:
# https://cdn.packages.unity.com/upm-cli/releases/<version>/upm-linux-x64.zip.sha256

set -euo pipefail

UPM_CLI_VERSION="v10.0.1"
UPM_CLI_SHA256="e755bba086b0ad3ea009f1c4826dbadf1ad20973fdd0488acfce97e1f835a597"

if [ $# -ne 1 ]; then
    echo "Usage: $0 <install_dir>" >&2
    exit 1
fi
INSTALL_DIR="$1"

if [ "$(uname -s)-$(uname -m)" != "Linux-x86_64" ]; then
    echo "The pinned checksum is for Linux x64 only, this is $(uname -s) $(uname -m)." >&2
    exit 1
fi

DOWNLOAD_DIR="$(mktemp -d)"
trap 'rm -rf "$DOWNLOAD_DIR"' EXIT
ZIP_PATH="$DOWNLOAD_DIR/upm-linux-x64.zip"

curl --fail --silent --show-error --location --proto '=https' --tlsv1.2 \
    --output "$ZIP_PATH" \
    "https://cdn.packages.unity.com/upm-cli/releases/$UPM_CLI_VERSION/upm-linux-x64.zip"

echo "$UPM_CLI_SHA256  $ZIP_PATH" | sha256sum --check --strict

mkdir -p "$INSTALL_DIR"
unzip -q "$ZIP_PATH" -d "$INSTALL_DIR"
chmod +x "$INSTALL_DIR/UnityPackageManager"

echo "Installed UPM CLI $UPM_CLI_VERSION to $INSTALL_DIR/UnityPackageManager"
