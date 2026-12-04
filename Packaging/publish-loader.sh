#!/bin/bash
set -euo pipefail

if [[ $# != 2 || ! $1 =~ ^(win|linux|osx)-(x64|arm64)$ ]]; then
    echo 'Usage: Packaging/publish-loader.sh <win-x64|win-arm64|linux-x64|linux-arm64|osx-x64|osx-arm64> <output directory>' >&2
    exit 2
fi

rid=$1
project=$(cd -- "$(dirname -- "$0")/../CosmoteerLoader" && pwd -P)
mkdir -p "$(dirname -- "$2")"
output="$(cd -- "$(dirname -- "$2")" && pwd -P)/$(basename -- "$2")"
if [[ -e $output || -L $output ]]; then
    printf 'Output already exists: %s\n' "$output" >&2
    exit 1
fi
if [[ $rid == osx-* && $(uname -s) != Darwin ]]; then
    echo 'Publish the macOS app bundle on macOS to sign it.' >&2
    exit 2
fi

stage=$(mktemp -d "$(dirname -- "$output")/.cosmoteer-loader.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
package="$stage/package"
publish="$package"
if [[ $rid == osx-* ]]; then
    publish="$stage/publish"
fi

dotnet publish "$project/CosmoteerLoader.csproj" -c Release -r "$rid" --self-contained true -o "$publish"
if [[ $rid == osx-* ]]; then
    mkdir "$package"
    mv "$publish/CosmoteerLoader.app" "$package/"
fi

mv "$package" "$output"
printf 'CosmoteerLoader (%s): %s\n' "$rid" "$output"
