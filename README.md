# CosmoteerLoader

CosmoteerLoader is a standalone launcher for an existing Cosmoteer installation. Its C# mod-loading design builds on [YAML (CosmoteerModLoader)](https://github.com/radistmorse/CosmoteerModLoader) by radistmorse.

The original loader is installed in the game's `Bin` directory. CosmoteerLoader runs as a separate app. For hosted launches on Windows and macOS, it loads `Cosmoteer.dll`, installs the shared mod hooks, and then calls `GameApp.Main`. The hosted game's title screen shows `· CosmoteerLoader` after the version.

## Play

Start CosmoteerLoader. It checks the usual Steam libraries for the game. To choose a different installation, click **Browse…** and select the installation folder containing `Data` and `Standard Mods`. Click **Launch** to start the game.

The launcher follows your system’s light or dark appearance and uses its accent color where available.

| Launch method | How it starts the game |
| --- | --- |
| **Cosmoteer for Windows** | The x64 launcher hosts the installed x64 Windows game. Keep Steam running for Workshop and other Steam features. The Steam fallback starts the game directly when the launcher cannot find its executable. |
| **Cosmoteer for macOS** | The Intel or Apple silicon launcher includes the matching native game support. The selected installation supplies the game data and embedded graphics resources from `HalflingCore.dll`. |
| **Cosmoteer with Proton** | The Linux launcher starts the game directly through Steam Play, outside the shared mod host. Enable Steam Play for Cosmoteer. |

The macOS launcher ships as one app bundle. Keep the original game installation at its selected location. The bundled game uses the launcher's .NET runtime and Harmony.

By default, **Launch** is disabled until the game closes. Select **Allow multiple instances** to keep launching while another game is running. **Hide launcher after start** minimizes the launcher during play and restores it when the game closes. The hide option is disabled while **Allow multiple instances** is selected.

## Managed code mods

Most mods written for [YAML](https://github.com/radistmorse/CosmoteerModLoader) are expected to work fully in hosted games. Some mods may need changes, especially if they depend on a specific Harmony build, write persistent files beside their loaded DLLs, or ship native libraries for a different OS or CPU architecture.

In the hosted game, open **Mods**, select a C# mod, and choose **Approve mod code…**. Enable the mod and restart Cosmoteer. Mods you trusted in the original loader need approval here as well. Approval covers the exact managed DLLs and bundled native binaries listed in the confirmation. If a Workshop update changes those files, approve the new files and restart again. Use **Launch with game mods disabled** in the launcher for a mod-free hosted session.

The Mods dialog lists the managed DLLs that loaded and any code-loading warnings for the selected mod. Early startup messages also go to a `_modloader.txt` file in the game's Logs folder.

The shared host uses its bundled Harmony for all mods. Declare callbacks as parameterless static methods. The two [YAML](https://github.com/radistmorse/CosmoteerModLoader) initializers return `void`. EML's `InitializePatches` may return a value, which the host discards.

| Callback | When it runs |
| --- | --- |
| `AssemblyLoadInitializer()` | Before `GameApp.Main` for approved mods available at launch. |
| `GameLoadInitializer()` | After the game instance is available and before it loads game data. |
| `InitializePatches()` | In the same phase as `GameLoadInitializer()`, in discovery order. |

If a Workshop mod first becomes available during the game's download wait, its callbacks run before mod rules are applied. Restart the game to give that mod access to the pre-`Main` phase.

Use `CustomActions` for actions that depend on mod code. The shared host appends them after the mod's `Actions`.

The host stages a verified copy of the mod's code and sibling files. Use the game profile for persistent mod data. The staged directory is temporary.

## Source layout

- [CosmoteerLoader](CosmoteerLoader) contains the desktop launcher, installation discovery, and launch options.
- [ManagedGameHost](ManagedGameHost) loads the game and handles mod discovery, DLL approval, Harmony hooks, and mod callbacks.
- The solution groups the [NativeSupport build project](NativeSupport/NativeSupport.proj) and the [macos project](NativeSupport/macos/Source/Cosmoteer/macos.csproj) under **Native support**. The port sources and native startup entry live under [NativeSupport/macos](NativeSupport/macos).
- [BuildTools](BuildTools) contains the platform release scripts. [Packaging](Packaging) provides the shared publisher and launcher bundle metadata.

## Build the launcher

Use the .NET 10 SDK to build the desktop launcher and shared managed host. On macOS, this also builds the native support project and prepares its game bundle.

```sh
dotnet build CosmoteerLoader.sln -c Release
```

Use the platform scripts to create self-contained Release packages. Windows and Linux can be cross-published from a .NET 10 build machine. Run the scripts with Bash, using Git Bash on Windows. The macOS script must run on macOS.

```sh
bash BuildTools/build-windows.sh both
bash BuildTools/build-linux.sh arm64
bash BuildTools/build-macos.sh x64
```

Each script accepts `x64`, `arm64`, or `both` and defaults to `both`. An optional second argument selects the output root. Packages go into separate directories such as `dist/release/CosmoteerLoader-linux-arm64`. Choose a fresh output root to rebuild an existing package.

Each macOS package contains an ad-hoc signed `CosmoteerLoader.app` with the matching native game bundle in `Contents/Helpers`. The Windows game requires an x64 process. Use the `win-x64` launcher for it, including on Windows ARM64 through x64 emulation. Linux desktop builds require system libraries and a display server. [Avalonia Linux guide](https://docs.avaloniaui.net/docs/platform-specific-guides/linux/)

## GitHub Actions release builds

Run **Release builds** from the repository’s **Actions** tab or push a tag that begins with `v`. The workflow runs all six platform and architecture combinations. Download the ZIP packages for Windows and macOS and the tar.gz packages for Linux from the run’s **Artifacts** section. [Release builds workflow](.github/workflows/release-builds.yml)

## macOS build requirements

Build on macOS with the .NET 10 SDK, Xcode command-line tools, CMake, and architecture-matched DXC and SPIRV-Cross. The build uses the port sources in this repository. The [source notes](NativeSupport/macos/SOURCE.md) record the port and Steam Auto-Cloud revisions.

Shader tools are taken from `/usr/local` for Intel or `/opt/homebrew` for Apple silicon. Set `COSMOTEER_MAC_NATIVE_PREFIX` to use another prefix containing `bin/dxc`, `lib/libdxcompiler.dylib`, and `lib/libspirv-cross-c-shared.dylib`. If you set a single prefix for a `both` build, all three files must contain both architectures. The GitHub workflow installs the pinned LunarG SDK and uses its `macOS` directory as the prefix. [Shader tools installer](BuildTools/install-macos-shader-tools.sh)

The build uses pinned SDL2 and ARM64 codec dependencies. It supports an existing patched SDL2 build via `CosmoteerMacSdl2Directory` and existing ARM64 codecs via `CosmoteerMacArm64CodecDirectory`.

The native subproject publishes framework-dependent game assemblies and libraries. The native entry starts `ManagedGameHost` on the game process's main thread using the launcher's .NET runtime. To build the embedded game bundle by itself, run `dotnet msbuild NativeSupport/NativeSupport.proj -t:Build -p:NativeSupportRid=osx-x64` or use `osx-arm64` for Apple silicon.
