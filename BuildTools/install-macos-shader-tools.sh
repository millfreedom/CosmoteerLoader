#!/bin/bash
set -euo pipefail

if [[ $# != 1 || $(uname -s) != Darwin ]]; then
    echo 'Usage on macOS: bash BuildTools/install-macos-shader-tools.sh <sdk-directory>' >&2
    exit 2
fi

# This SDK supplies both slices of DXC and SPIRV-Cross in one installation.
# The checksum is published at https://vulkan.lunarg.com/sdk/home.
version=1.4.341.1
checksum=632cbe96c8ed6ed00c6ce25e3a7738c466134f76586e1c51f1419410d7f9042e
mkdir -p -- "$(dirname -- "$1")"
output="$(cd -- "$(dirname -- "$1")" && pwd -P)/$(basename -- "$1")"
if [[ -e $output || -L $output ]]; then
    printf 'SDK directory already exists: %s\n' "$output" >&2
    exit 1
fi

stage=$(mktemp -d "${TMPDIR:-/tmp}/cosmoteer-vulkan.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
archive="$stage/vulkan_sdk.zip"

curl --fail --silent --show-error --location --retry 3 --output "$archive" \
    "https://sdk.lunarg.com/sdk/download/$version/mac/vulkansdk-macos-$version.zip"
printf '%s  %s\n' "$checksum" "$archive" | shasum -a 256 --check
ditto -x -k "$archive" "$stage/extracted"

installer_app=("$stage/extracted/"*.app)
if [[ ${#installer_app[@]} != 1 || ! -d ${installer_app[0]} ]]; then
    echo 'Expected one Vulkan SDK installer application.' >&2
    exit 1
fi
executable=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "${installer_app[0]}/Contents/Info.plist")
"${installer_app[0]}/Contents/MacOS/$executable" --root "$output" \
    --accept-licenses --default-answer --confirm-command install copy_only=1

for tool in bin/dxc lib/libdxcompiler.dylib lib/libspirv-cross-c-shared.dylib; do
    lipo "$output/macOS/$tool" -verify_arch x86_64 arm64
done
