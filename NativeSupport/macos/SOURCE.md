# macOS runtime source

The source under `Source/` is derived from the local Cosmoteer macOS port at `66c13e1f23680296c2b668dc19c1c8f498d5b176`. Its macOS Steam Auto-Cloud patch is from `911b7245b37fb451c92944ba2d5e3bf2a5ae1efb`. The upstream notices and applicable terms are in [LICENSES.txt](LICENSES.txt). The loader changes the port's build and resource paths so its game assemblies can run under the launcher's .NET runtime.

`bash NativeSupport/macos/build.sh x64 <output-directory>` builds a framework-dependent Release payload on macOS. Use `arm64` for Apple silicon. The build needs the .NET 10 SDK, Xcode command-line tools, CMake, DXC and SPIRV-Cross. Set `COSMOTEER_MAC_NATIVE_PREFIX` if the architecture-matched shader tools live outside `/usr/local` for Intel or `/opt/homebrew` for Apple silicon.

The selected game installation supplies `Data`, `Standard Mods`, and the built-in graphics from its original `Bin/HalflingCore.dll`. The launcher passes that installation path through `COSMOTEER_LOADER_GAME_INSTALLATION`.
