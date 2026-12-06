#!/bin/bash
set -euo pipefail
export LC_ALL=C

if [[ $(uname -s) != Darwin || $# -ne 1 ]]; then
    printf 'Usage on macOS: bash %s output-directory\n' "$0" >&2
    exit 1
fi

script_dir=$(cd -- "$(dirname -- "$0")" && pwd -P)
cmake=$(command -v cmake || true)
if [[ -z $cmake ]]; then
    for candidate in /opt/homebrew/bin/cmake /usr/local/bin/cmake; do
        if [[ -x $candidate ]]; then
            cmake=$candidate
            break
        fi
    done
fi
if [[ -z $cmake ]]; then
    printf 'The ARM64 NVTT build requires CMake and the macOS SDK.\n' >&2
    exit 1
fi
mkdir -p -- "$1"
output=$(cd -- "$1" && pwd -P)
downloads=${COSMOTEER_MAC_CODEC_CACHE:-"$output/downloads"}
mkdir -p -- "$downloads"
stage=$(mktemp -d "$output/.build.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT

# Match TeximpNet 1.4.3's FreeImage version and the upstream wrapper author's
# modified NVTT branch, including its sequential dispatcher.
freeimage_sha=ec0035876daea1189f9e681ac3858c99270b6faab6c9701fe3d83333081feb9b
nvtt_revision=7224298cba98eb8cdd2936e8a465a24d8e694f97
nvtt_sha=ab3a97861795b0c2ee6d738be2290fccc89f75576ed7dcd453cd02e55ddd5cba

fetch()
{
    local name=$1 expected=$2 url=$3
    shift 3
    local archive="$downloads/$name"
    if [[ -f $archive ]] && printf '%s  %s\n' "$expected" "$archive" | shasum -a 256 -c --status; then
        return
    fi
    if [[ ${COSMOTEER_MAC_CODEC_OFFLINE:-0} == 1 ]]; then
        printf 'Offline codec build needs archive %s with SHA-256 %s\n' "$archive" "$expected" >&2
        exit 1
    fi
    curl --fail --silent --show-error --location --retry 2 "$@" --output "$stage/$name" "$url"
    printf '%s  %s\n' "$expected" "$stage/$name" | shasum -a 256 --check
    mv -f -- "$stage/$name" "$archive"
}

freeimage_archive="freeimage-3.18.0-$freeimage_sha.tar.gz"
nvtt_archive="nvtt-$nvtt_revision.tar.gz"
fetch "$freeimage_archive" "$freeimage_sha" "https://ghcr.io/v2/homebrew/core/freeimage/blobs/sha256:$freeimage_sha" \
    --header 'Authorization: Bearer QQ=='
fetch "$nvtt_archive" "$nvtt_sha" "https://codeload.github.com/Starnick/nvidia-texture-tools/tar.gz/$nvtt_revision"

freeimage_member=freeimage/3.18.0/lib/libfreeimage.3.18.0.dylib
tar -xOf "$downloads/$freeimage_archive" "$freeimage_member" > "$stage/libFreeImage.dylib"
xcrun install_name_tool -id @rpath/libFreeImage.dylib "$stage/libFreeImage.dylib"

mkdir -p -- "$stage/nvtt"
tar -xf "$downloads/$nvtt_archive" -C "$stage/nvtt" --strip-components 1
perl -pi -e 's/\r$//' "$stage/nvtt/src/nvcore/Debug.cpp" "$stage/nvtt/src/nvcore/Debug.h"
patch -d "$stage/nvtt" -p1 -F 0 < "$script_dir/nvtt-arm64.patch"
"$cmake" -S "$stage/nvtt" -B "$stage/nvtt-build" \
    -DCMAKE_POLICY_VERSION_MINIMUM=3.5 -DCMAKE_BUILD_TYPE=Release \
    -DCMAKE_OSX_ARCHITECTURES=arm64 -DCMAKE_OSX_DEPLOYMENT_TARGET=12.0 \
    -DCMAKE_INSTALL_NAME_DIR=@rpath -DCMAKE_BUILD_WITH_INSTALL_NAME_DIR=ON \
    -DNVTT_SHARED=ON -DCMAKE_DISABLE_FIND_PACKAGE_CUDA=ON
"$cmake" --build "$stage/nvtt-build" --target nvtt --parallel "${COSMOTEER_MAC_NATIVE_JOBS:-$(sysctl -n hw.logicalcpu)}"
cp "$stage/nvtt-build/src/nvtt/libnvtt.dylib" "$stage/libnvtt.dylib"

for library in libFreeImage.dylib libnvtt.dylib; do
    xcrun lipo "$stage/$library" -verify_arch arm64
    codesign --force --sign - "$stage/$library"
done
for library in libFreeImage.dylib libnvtt.dylib; do
    mv -f -- "$stage/$library" "$output/$library"
done
