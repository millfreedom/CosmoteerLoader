#!/bin/bash
set -euo pipefail

if [[ $# != 4 || ( $1 != x64 && $1 != arm64 ) ]]; then
    printf 'Usage: bash %s x64|arm64 stock-bin ManagedGameHost.dll output-directory\n' "$0" >&2
    exit 2
fi

rid="osx-$1"
stock_bin=$(cd -- "$2" && pwd -P)
host=$3
output=$4
patching=$(cd -- "$(dirname -- "$0")" && pwd -P)
source_directory="$patching/../Source"
decompiler=${COSMOTEER_ILSPY:-ilspycmd}
dotnet "$host" --verify-macos-game-bin "$stock_bin" --with-symbols
if ! version=$("$decompiler" --version 2>/dev/null) || [[ $version != 'ilspycmd: 11.2.0.10050'* ]]; then
    printf 'Install ilspycmd 11.2.0.10050 or set COSMOTEER_ILSPY to its executable.\n' >&2
    exit 2
fi

stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
raw="$stage/raw"
port="$stage/port"
mkdir "$raw" "$port"

for name in HalflingCore Cosmoteer; do
    "$decompiler" --project --nested-directories --languageversion CSharp14_0 --use-varnames-from-pdb \
        --referencepath "$stock_bin" --disable-updatecheck --outputdir "$raw/$name" "$stock_bin/$name.dll"
done

# A temporary reference build gives the patch packer the port's signatures and sequence points.
# The shipped payload takes implementation IL only from the selected members.
cp -R "$raw/." "$port/"
(
    cd "$raw"
    git apply --unidiff-zero --whitespace=nowarn -p2 "$patching/decompiler-repairs.patch"
)
rm -f "$port/Cosmoteer/Cosmoteer.csproj" "$port/Cosmoteer/app.ico" "$port/Cosmoteer/app.manifest" \
    "$port/Cosmoteer/Cosmoteer/Gui/ErrorBox.cs" "$port/HalflingCore/HalflingCore.Properties.Resources.resx"
rsync -a --exclude=bin/ --exclude=obj/ --exclude=.DS_Store "$source_directory/" "$port/"

result=0
git -c core.autocrlf=false diff --no-index --no-renames --unified=0 -- "$raw/Cosmoteer" "$port/Cosmoteer" > "$stage/source.diff" || result=$?
test "$result" -le 1
result=0
git -c core.autocrlf=false diff --no-index --no-renames --unified=0 -- "$raw/HalflingCore" "$port/HalflingCore" >> "$stage/source.diff" || result=$?
test "$result" -le 1

dotnet publish "$port/Cosmoteer/macos.csproj" -c Release -r "$rid" -p:Platform="$rid" \
    -p:CosmoteerMacSdl2Directory= -p:CosmoteerMacArm64CodecDirectory= \
    -p:BuildCosmoteerMacSdl2=false -p:BuildCosmoteerMacArm64Codecs=false \
    --self-contained false -p:UseAppHost=false -p:PublishReadyToRun=false -p:PublishTrimmed=false \
    --disable-build-servers -p:UseSharedCompilation=false -m:1 -clp:ErrorsOnly -o "$stage/reference"

bash "$patching/pack.sh" "$stock_bin" "$stage/reference" "$stage/source.diff" "$host" "$output"
