# macOS runtime source

The source under `Source/` contains the native backend and files changed from the original game. It is derived from the local Cosmoteer macOS port at `66c13e1f23680296c2b668dc19c1c8f498d5b176`. Its macOS Steam Auto-Cloud patch is from `911b7245b37fb451c92944ba2d5e3bf2a5ae1efb`. The upstream notices and applicable terms are in [LICENSES.txt](LICENSES.txt).

The build needs the .NET 10 SDK, Xcode command-line tools, CMake, DXC and SPIRV-Cross. Set `COSMOTEER_MAC_NATIVE_PREFIX` if the architecture-matched shader tools live outside `/usr/local` for Intel or `/opt/homebrew` for Apple silicon.

The selected game installation supplies `Data`, `Standard Mods`, and the built-in graphics from its original `Bin/HalflingCore.dll`. The launcher passes that installation path through `COSMOTEER_LOADER_GAME_INSTALLATION`.

## Build the patch-based macOS runtime

Use the Steam `0.30.5a` installation's original `Bin` directory and the matching game and core PDBs. Install the pinned build tool with `dotnet tool install --global ilspycmd --version 11.2.0.10050`. If the executable is outside `PATH`, set `COSMOTEER_ILSPY` to its absolute path.

```sh
COSMOTEER_GAME_BIN=/path/to/Cosmoteer/Bin bash BuildTools/build-macos.sh x64
```

The build regenerates a temporary reference tree from the installed DLLs, applies the port source files, then packs the selected IL and metadata changes. The two game assemblies in that temporary build are used to produce the patch payload. The packaged backend is linked against a core reference derived from the original DLL. On launch the managed host applies the patch files to cache copies of the original DLLs before loading them.

The [patch inventory](Patching/Inventory/README.md) documents how source changes map to members, including the decompiler corrections that are excluded from the runtime patch set.

The macOS release jobs use trusted self-hosted runners labeled `cosmoteer-build`. Configure the runner service environment with `COSMOTEER_GAME_BIN` pointing to the authorized installation. To cross-build locally, `COSMOTEER_PATCH_HOST` can point to a current `ManagedGameHost.dll` built for the build machine's architecture.
