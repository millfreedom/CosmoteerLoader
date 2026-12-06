#!/bin/bash
set -euo pipefail

if [[ $# != 2 ]]; then
    echo 'Usage: bash build-bundle.sh x64|arm64 output.app' >&2
    exit 2
fi

case $1 in
    x64) architecture=x86_64 ;;
    arm64) architecture=arm64 ;;
    *) printf 'Unsupported macOS architecture: %s\n' "$1" >&2; exit 2 ;;
esac

source=$(cd -- "$(dirname -- "$0")" && pwd -P)
mkdir -p -- "$(dirname -- "$2")"
output="$(cd -- "$(dirname -- "$2")" && pwd -P)/$(basename -- "$2")"
stage=$(mktemp -d "$(dirname -- "$output")/.cosmoteer-bundle.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
bundle="$stage/Cosmoteer.app"

bash "$source/build.sh" "$1" "$bundle/Contents/MacOS"
cp "$source/Launcher/Info.plist" "$bundle/Contents/Info.plist"
clang -arch "$architecture" -mmacosx-version-min=12.0 -std=gnu17 -Wall -Wextra -Werror \
    "$source/Launcher/LaunchCosmoteer.c" -o "$bundle/Contents/MacOS/LaunchCosmoteer"
plutil -lint "$bundle/Contents/Info.plist"
lipo "$bundle/Contents/MacOS/LaunchCosmoteer" -verify_arch "$architecture"
codesign --force --deep --sign - "$bundle"
codesign --verify --deep --strict "$bundle"

if [[ -e $output || -L $output ]]; then
    mv "$output" "$stage/previous.app"
fi
if ! mv "$bundle" "$output"; then
    if [[ -e "$stage/previous.app" ]]; then
        mv "$stage/previous.app" "$output"
    fi
    exit 1
fi
