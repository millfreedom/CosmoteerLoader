# Build a macOS patch inventory

Inventory compares the original Cosmoteer assemblies with a macOS oracle build from the corresponding tracked port source. It maps changed source lines through the oracle's portable PDBs to method definitions. It compares IL by opcode, operand identity, and exception region to omit unchanged methods. It then traces referenced methods, fields, properties, types, and generated helpers needed by the selected code. Neither assembly is executed or modified.

Generate a zero-context diff with paths under the actual project names. For the original native baseline, export the original decompile and the exact tracked source used to compile the oracle. Use a work directory outside either source tree.

```sh
set -eu
work=$(mktemp -d)
mkdir "$work/raw" "$work/native"
git -C "$UPSTREAM" archive 551fb6a:Bin/src Cosmoteer HalflingCore | tar -x -C "$work/raw"
while IFS= read -r path; do
    git -C "$UPSTREAM" show "cf9b2f8:Bin/src/$path" > "$work/raw/$path"
done < NativeSupport/macos/Patching/Inventory/decompiler-files.txt
git archive "${PORT_SOURCE_REVISION}:NativeSupport/macos/Source" Cosmoteer HalflingCore | tar -x -C "$work/native"
diff_status=0
git diff --no-index --no-renames --unified=0 -- "$work/raw" "$work/native" > "$work/source.diff" || diff_status=$?
test "$diff_status" -le 1

dotnet run --project NativeSupport/macos/Patching/Inventory -- \
    "$STOCK_BIN" "$NATIVE_BIN" "$work/source.diff" "$work/inventory.json" "$work/specs"
```

The original decompile at `5650a18` anchors the source history to the stock binaries. Use `551fb6a` as the starting tree because it restores compound assignments that the decompiler had expanded. The listed files take additional compile-only corrections from `cf9b2f8`. The comparison still sees every later edit to those files. Inventory also excludes individual mechanical hunks such as decompiled placeholder base calls.

The tracked source at the time of the oracle build combines the pinned macOS base `66c13e1`, the isolated Steam Auto-Cloud changes from `911b724`, and loader adjustments. Set `PORT_SOURCE_REVISION` to the commit of the oracle build you are inspecting, such as `5e34b5e` for the original loader source snapshot. Use its matching portable PDBs.

The overall inventory records input assembly hashes, selected Cecil identities, differences in metadata, and unresolved in-module references. The optional specs directory receives `Cosmoteer.json` and `HalflingCore.json` with donor tokens for the patch packer. These tokens are specific to the matching oracle binaries.

Review generated identity collisions and changed declaration shapes before packing. Compiler-generated methods can share a name with a different stock implementation, and an existing generated type can have a different layout. Verify behavior of the rewritten assemblies with the actual game. The original stock libraries also retain any declarations a transplant does not explicitly change.
