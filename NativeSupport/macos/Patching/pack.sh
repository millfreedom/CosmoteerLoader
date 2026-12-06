#!/bin/bash
set -euo pipefail

if [[ $# != 5 ]]; then
    printf 'Usage: bash %s stock-bin reference-mac-bin source.diff ManagedGameHost.dll output-directory\n' "$0" >&2
    exit 2
fi

source_directory=$(cd -- "$(dirname -- "$0")" && pwd -P)
stock_bin=$1
reference_bin=$2
source_diff=$3
host=$4
mkdir -p -- "$(dirname -- "$5")"
output="$(cd -- "$(dirname -- "$5")" && pwd -P)/$(basename -- "$5")"
if [[ -e $output || -L $output ]]; then
    printf 'Patch output already exists: %s\n' "$output" >&2
    exit 1
fi

stage=$(mktemp -d "$(dirname -- "$output")/.cosmoteer-patches.XXXXXXXX")
trap 'rm -rf -- "$stage"' EXIT
mkdir "$stage/payload"

dotnet run --project "$source_directory/Inventory/Inventory.csproj" -c Release -- \
    "$stock_bin" "$reference_bin" "$source_diff" "$stage/inventory.json" "$stage/specs"
for assembly in HalflingCore Cosmoteer; do
    dotnet "$host" --pack-macos-patch "$reference_bin/$assembly.dll" "$stage/specs/$assembly.json" \
        "$stage/payload/$assembly.patch.dll"
done

mv "$stage/payload" "$output"
