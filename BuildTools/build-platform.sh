#!/bin/bash
set -euo pipefail

case ${1:-} in
    win) platform=windows ;;
    linux) platform=linux ;;
    osx) platform=macos ;;
    *) echo 'Run build-windows.sh, build-linux.sh, or build-macos.sh.' >&2; exit 2 ;;
esac
rid_platform=$1
shift

usage()
{
    printf 'Usage: bash BuildTools/build-%s.sh [x64|arm64|both] [output-root]\n' "$platform"
    printf 'Defaults to both architectures under dist/release in the repository.\n'
}

if [[ $# == 1 && ( $1 == --help || $1 == -h ) ]]; then
    usage
    exit
fi
if [[ $# -gt 2 ]]; then
    usage >&2
    exit 2
fi

case ${1-both} in
    x64) architectures=(x64) ;;
    arm64|arm) architectures=(arm64) ;;
    both) architectures=(x64 arm64) ;;
    *) usage >&2; exit 2 ;;
esac

if [[ $rid_platform == osx && $(uname -s) != Darwin ]]; then
    echo 'Run the macOS release build on macOS with Xcode command-line tools.' >&2
    exit 2
fi

repo=$(cd -- "$(dirname -- "$0")/.." && pwd -P)
output_root=${2-"$repo/dist/release"}
if [[ -z $output_root ]]; then
    usage >&2
    exit 2
fi

for architecture in "${architectures[@]}"; do
    output="$output_root/CosmoteerLoader-$rid_platform-$architecture"
    if [[ -e $output || -L $output ]]; then
        printf 'Output already exists: %s\n' "$output" >&2
        exit 1
    fi
done

for architecture in "${architectures[@]}"; do
    rid="$rid_platform-$architecture"
    bash "$repo/Packaging/publish-loader.sh" "$rid" "$output_root/CosmoteerLoader-$rid"
done
