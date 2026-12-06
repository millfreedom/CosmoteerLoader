#!/bin/bash
set -euo pipefail
export LC_ALL=C

if [[ $(uname -s) != Darwin || $# -ne 2 ]]; then
    printf 'Usage on macOS: bash %s x86_64|arm64 output-directory\n' "$0" >&2
    exit 1
fi

arch=$1
case $arch in
    x86_64|arm64) ;;
    *) printf 'Unsupported macOS architecture: %s\n' "$arch" >&2; exit 1 ;;
esac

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
    printf 'The macOS SDL2 build requires CMake and the macOS SDK.\n' >&2
    exit 1
fi

mkdir -p -- "$2"
output=$(cd -- "$2" && pwd -P)
downloads=${COSMOTEER_MAC_SDL2_CACHE:-"$output/downloads"}
mkdir -p -- "$downloads"
stage=$(mktemp -d "$output/.build.XXXXXXXX")
download=
cleanup()
{
    rm -rf -- "$stage"
    if [[ -n $download ]]; then
        rm -f -- "$download"
    fi
}
trap cleanup EXIT

version=2.32.10
sha256=5f5993c530f084535c65a6879e9b26ad441169b3e25d789d83287040a9ca5165
archive_name="SDL2-$version.tar.gz"
archive="$downloads/$archive_name"
if [[ ! -f $archive ]] || ! printf '%s  %s\n' "$sha256" "$archive" | shasum -a 256 --check --status; then
    if [[ ${COSMOTEER_MAC_SDL2_OFFLINE:-0} == 1 ]]; then
        printf 'Offline SDL2 build needs archive %s with SHA-256 %s\n' "$archive" "$sha256" >&2
        exit 1
    fi
    download=$(mktemp "$downloads/.$archive_name.XXXXXXXX")
    curl --fail --silent --show-error --location --retry 2 --output "$download" \
        "https://github.com/libsdl-org/SDL/releases/download/release-$version/$archive_name"
    printf '%s  %s\n' "$sha256" "$download" | shasum -a 256 --check
    mv -f -- "$download" "$archive"
    download=
fi

mkdir -- "$stage/source"
tar -xf "$archive" -C "$stage/source" --strip-components 1
patch -d "$stage/source" -p1 -F 0 < "$script_dir/sdl2-cocoa-hotplug.patch"

sdk=$(xcrun --sdk macosx --show-sdk-path)
clang=$(xcrun --sdk macosx --find clang)
"$cmake" -G 'Unix Makefiles' -S "$stage/source" -B "$stage/build" \
    -DCMAKE_POLICY_VERSION_MINIMUM=3.5 -DCMAKE_BUILD_TYPE=Release \
    -DCMAKE_OSX_ARCHITECTURES="$arch" -DCMAKE_OSX_DEPLOYMENT_TARGET=12.0 \
    -DCMAKE_OSX_SYSROOT="$sdk" -DCMAKE_C_COMPILER="$clang" -DCMAKE_OBJC_COMPILER="$clang" \
    -DSDL_SHARED=ON -DSDL_STATIC=OFF -DSDL_TEST=OFF -DSDL_TESTS=OFF
"$cmake" --build "$stage/build" --target SDL2 --parallel "${COSMOTEER_MAC_NATIVE_JOBS:-$(sysctl -n hw.logicalcpu)}"

cp "$stage/build/libSDL2-2.0.0.dylib" "$stage/libSDL2.dylib"
xcrun install_name_tool -id @rpath/libSDL2.dylib "$stage/libSDL2.dylib"
xcrun lipo "$stage/libSDL2.dylib" -verify_arch "$arch"
if ! xcrun nm -gU "$stage/libSDL2.dylib" | awk '
    $NF == "_SDL_CosmoteerRefreshCocoaDisplays" { refresh = 1 }
    $NF == "_SDL_CosmoteerGetCocoaDisplayModePixels" { pixels = 1 }
    END { exit !(refresh && pixels) }'; then
    printf 'SDL2 for %s does not export the required Cocoa display functions.\n' "$arch" >&2
    exit 1
fi
codesign --force --sign - "$stage/libSDL2.dylib"
codesign --verify --strict "$stage/libSDL2.dylib"
cp "$stage/source/LICENSE.txt" "$stage/SDL2-LICENSE.txt"
mv -f -- "$stage/SDL2-LICENSE.txt" "$output/SDL2-LICENSE.txt"
mv -f -- "$stage/libSDL2.dylib" "$output/libSDL2.dylib"
