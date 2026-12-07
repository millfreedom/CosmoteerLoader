# macOS runtime source

`Source/` contains the macOS backend and Harmony patches. The backend originated in the local Cosmoteer macOS port at `66c13e1f23680296c2b668dc19c1c8f498d5b176`. Its macOS Steam Auto-Cloud support is from `911b7245b37fb451c92944ba2d5e3bf2a5ae1efb`. [License notices](LICENSES.txt)

The build needs the .NET 10 SDK, Xcode command-line tools, CMake, DXC and SPIRV-Cross. Set `COSMOTEER_MAC_NATIVE_PREFIX` if the architecture-matched shader tools live outside `/usr/local` for Intel or `/opt/homebrew` for Apple silicon.

The selected game installation supplies `Data`, `Standard Mods`, and the built-in graphics from its original `Bin/HalflingCore.dll`. The launcher passes that installation path through `COSMOTEER_LOADER_GAME_INSTALLATION`.

## Build the macOS runtime

Use the original `Bin` directory from a Steam `0.30.5a` installation. The backend compiles against `HalflingCore.dll` with Copy Local disabled. The bootstrap resolves its `Cosmoteer.dll` patch targets when the game starts.

```sh
COSMOTEER_GAME_BIN=/path/to/Cosmoteer/Bin bash BuildTools/build-macos.sh x64
```

On launch the managed host loads the installed game assemblies and applies the macOS Harmony patches before user mod initializers. Intel uses the installed assemblies directly with ReadyToRun disabled. Apple silicon loads the platform-neutral IL in memory for images that require it. The installation stays read-only.

The macOS release jobs use trusted self-hosted runners labeled `cosmoteer-build`. Configure the runner service environment with `COSMOTEER_GAME_BIN` pointing to the authorized installation.
