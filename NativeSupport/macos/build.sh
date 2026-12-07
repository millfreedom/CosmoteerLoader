#!/bin/bash
set -euo pipefail

if [[ $# != 2 || $(uname -s) != Darwin ]]; then
    printf 'Usage on macOS: bash %s x64|arm64 output-directory\n' "$0" >&2
    exit 2
fi

case $1 in
    x64) machine_arch=x86_64; default_prefix=/usr/local ;;
    arm64) machine_arch=arm64; default_prefix=/opt/homebrew ;;
    *) printf 'Unsupported macOS architecture: %s\n' "$1" >&2; exit 2 ;;
esac
rid="osx-$1"
source=$(cd -- "$(dirname -- "$0")" && pwd -P)
native_prefix=${COSMOTEER_MAC_NATIVE_PREFIX:-$default_prefix}
dxc="$native_prefix/bin/dxc"
dxcompiler="$native_prefix/lib/libdxcompiler.dylib"
spirv="$native_prefix/lib/libspirv-cross-c-shared.dylib"
for file in "$dxc" "$dxcompiler" "$spirv"; do
    if [[ ! -f $file ]] || ! lipo "$file" -verify_arch "$machine_arch"; then
        printf 'Missing %s macOS dependency: %s\n' "$machine_arch" "$file" >&2
        exit 1
    fi
done

copy_native()
{
    local input=$1 destination=$2
    if [[ $(lipo -archs "$input") == "$machine_arch" ]]; then
        cp -Lp "$input" "$destination"
    else
        lipo "$input" -thin "$machine_arch" -output "$destination"
        chmod "$(stat -L -f '%Lp' "$input")" "$destination"
    fi
}

mkdir -p -- "$(dirname -- "$2")"
output="$(cd -- "$(dirname -- "$2")" && pwd -P)/$(basename -- "$2")"
if [[ -e $output || -L $output ]]; then
    printf 'Output already exists: %s\n' "$output" >&2
    exit 1
fi
stage=$(mktemp -d "$(dirname -- "$output")/.cosmoteer-native.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
payload="$stage/payload"

game_bin=${COSMOTEER_GAME_BIN:-}
if [[ $game_bin != /* || ! -f $game_bin/Cosmoteer.dll || ! -r $game_bin/Cosmoteer.dll ||
      ! -f $game_bin/HalflingCore.dll || ! -r $game_bin/HalflingCore.dll ]]; then
    printf 'Set COSMOTEER_GAME_BIN to the absolute path to the original Steam Cosmoteer 0.30.5a Bin directory.\n' >&2
    exit 2
fi

dotnet publish "$source/Source/HalflingPlatform/HalflingPlatform.csproj" -c Release -r "$rid" -p:Platform="$rid" \
    -p:CosmoteerGameBin="$game_bin" \
    --self-contained false -p:UseAppHost=false -p:PublishReadyToRun=false -p:PublishTrimmed=false \
    -p:PublishSingleFile=false --disable-build-servers -p:UseSharedCompilation=false -m:1 -o "$payload"

for file in HalflingPlatform.dll HalflingPlatformMac.dll HalflingPlatform.deps.json; do
    if [[ ! -s "$payload/$file" ]]; then
        printf 'The macOS payload is missing %s.\n' "$file" >&2
        exit 1
    fi
done
unexpected=$(find "$payload" \( -iname Cosmoteer.dll -o -iname HalflingCore.dll -o -iname '*.patch.dll' -o -iname 0Harmony.dll \) -print)
if [[ -n $unexpected ]]; then
    printf 'Found unexpected assemblies in the macOS backend payload:\n%s\n' "$unexpected" >&2
    exit 1
fi

# TraceEvent includes these Windows P/Invoke libraries for AnyCPU references.
for architecture in amd64 arm64 x86; do
    rm -f -- "$payload/$architecture/"{KernelTraceControl,msdia140}.dll
    rmdir -- "$payload/$architecture" 2>/dev/null || true
done

mkdir -p "$payload/Helpers/bin" "$payload/Helpers/lib" "$payload/Licenses"
copy_native "$dxc" "$payload/Helpers/bin/dxc"
copy_native "$dxcompiler" "$payload/Helpers/lib/libdxcompiler.dylib"
copy_native "$spirv" "$payload/libspirv-cross-c-shared.dylib"
cp "$source/Licenses/"*.txt "$payload/Licenses/"
cp "$source/LICENSES.txt" "$payload/Licenses/Cosmoteer-LICENSES.txt"
mv "$payload/SDL2-LICENSE.txt" "$payload/Licenses/SDL2-LICENSE.txt"

# Silk's native package uses another basename for the same SDL image.
if [[ -e "$payload/libSDL2-2.0.dylib" || -L "$payload/libSDL2-2.0.dylib" ]]; then
    ln -sfn libSDL2.dylib "$payload/libSDL2-2.0.dylib"
fi
if ! nm -gU "$payload/libSDL2.dylib" | awk '
    $NF == "_SDL_CosmoteerRefreshCocoaDisplays" { refresh = 1 }
    $NF == "_SDL_CosmoteerGetCocoaDisplayModePixels" { pixels = 1 }
    END { exit !(refresh && pixels) }'; then
    printf 'SDL2 is missing the Cocoa display functions used by Cosmoteer.\n' >&2
    exit 1
fi
for file in libSDL2.dylib libsteam_api.dylib libFreeImage.dylib libnvtt.dylib; do
    lipo "$payload/$file" -verify_arch "$machine_arch"
done

packages=$(DOTNET_CLI_UI_LANGUAGE=en dotnet nuget locals global-packages --list)
package_root=${packages#global-packages: }
teximp_version=$(sed -nE 's/.*PackageVersion Include="TeximpNet" Version="([^"]+)".*/\1/p' \
    "$source/Source/Directory.Packages.props")
cp "$package_root/teximpnet/$teximp_version/License.txt" "$payload/Licenses/TeximpNet-LICENSE.txt"

if [[ -e $output || -L $output ]]; then
    printf 'Output already exists: %s\n' "$output" >&2
    exit 1
fi
mv "$payload" "$output"
printf '%s\n' "$output"
