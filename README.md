# CosmoteerLoader

CosmoteerLoader is a standalone launcher for an existing Cosmoteer installation. Its C# mod support builds on radistmorse’s [YAML (CosmoteerModLoader)](https://github.com/radistmorse/CosmoteerModLoader). Keep the launcher in its own folder and select your Cosmoteer installation when you start it.

## Download

Open the **Assets** section of the latest release and download the package for your system. The packages include .NET. [Latest release](https://github.com/millfreedom/CosmoteerLoader/releases/latest)

| System | Package | Open after extracting |
| --- | --- | --- |
| Windows, including ARM64 through x64 emulation | `CosmoteerLoader-win-x64.zip` | `CosmoteerLoader.exe` |
| macOS, Apple silicon | `CosmoteerLoader-osx-arm64.zip` | `CosmoteerLoader.app` |
| macOS, Intel | `CosmoteerLoader-osx-x64.zip` | `CosmoteerLoader.app` |
| Linux, x64 | `CosmoteerLoader-linux-x64.tar.gz` | `./CosmoteerLoader` from the extracted directory |
| Linux, ARM64 | `CosmoteerLoader-linux-arm64.tar.gz` | `./CosmoteerLoader` from the extracted directory |

The Windows game requires the x64 launcher. On Windows and Linux, keep the executable and its companion files together. The Linux launcher requires a graphical desktop and system libraries. [Linux desktop dependencies](https://docs.avaloniaui.net/docs/platform-specific-guides/linux/)

The macOS app is ad-hoc signed. If macOS reports that it can’t verify the developer, follow Apple’s instructions for opening an app you trust. [Apple’s instructions](https://support.apple.com/en-us/102445)

## Launch the game

1. Open CosmoteerLoader. It looks for Cosmoteer in your Steam libraries.
2. If needed, click **Browse…** and select the installation folder containing `Data` and `Standard Mods`. On macOS, select the Steam `0.30.5a` build with its original `Cosmoteer.dll` and `HalflingCore.dll`. The loader prepares patched copies in its cache on first launch.
3. Click **Launch**. On Windows, keep Steam running for Workshop and other Steam features. On Linux, enable Steam Play for Cosmoteer before launching through Proton.

The launcher’s C# mod support applies to hosted Windows and macOS sessions. Look for `· CosmoteerLoader` after the game version on the title screen. Linux Proton and the Windows Steam fallback start the game directly through Steam.

### Enable C# mods

Open **Mods** in the game, select a C# mod, and choose **Approve mod code…**. Enable the mod and restart the game. Approve it again after its managed DLLs or bundled native binaries change, and when switching from the original loader. Select **Launch with game mods disabled** in the launcher to start a mod-free session.

Most mods written for [YAML](https://github.com/radistmorse/CosmoteerModLoader) should work fully in hosted sessions. Mods that depend on a particular Harmony build, write persistent files next to their DLLs, or call platform-specific native code may need adjustments.

### Change mod settings

Open **Settings → Mod Settings** from the title screen or pause menu in a hosted game. Each mod has a collapsible section. Hover over a control to read its description when available. **Apply** and **OK** save choices to `mod-settings.json` in the current Cosmoteer profile and publish the changed values to active mods immediately. Choices stay saved when a mod is disabled. Options that change startup rules take effect after restarting Cosmoteer.

## Build from source

Install the .NET 10 SDK and Bash. On Windows, use Git Bash. Clone the repository and enter its directory.

```sh
git clone https://github.com/millfreedom/CosmoteerLoader.git
cd CosmoteerLoader
```

- Windows x64 builds use `bash BuildTools/build-windows.sh x64`.
- Linux x64 builds use `bash BuildTools/build-linux.sh x64`.

On macOS, also install the Xcode command-line tools, CMake, and ILSpy CLI `11.2.0.10050`. Set `COSMOTEER_GAME_BIN` to the Steam `0.30.5a` `Bin` directory with the original game and core DLLs and matching PDBs. The build also needs matching DXC and SPIRV-Cross binaries. Run the SDK installer once, then reuse its `macOS` directory when building.

```sh
dotnet tool install --global ilspycmd --version 11.2.0.10050
export COSMOTEER_GAME_BIN="/path/to/Cosmoteer/Bin"
sdk="$PWD/dist/vulkan-sdk"
bash BuildTools/install-macos-shader-tools.sh "$sdk"
COSMOTEER_MAC_NATIVE_PREFIX="$sdk/macOS" bash BuildTools/build-macos.sh arm64
```

Each script accepts `x64`, `arm64`, or `both`, with `both` as the default. For Intel macOS, use `x64`. Packages go to `dist/release` by default, with one folder per target. Pass a fresh output directory as the second argument to build another copy. Open the resulting launcher the same way as a downloaded copy.

## Develop C# mods

1. Create a C# class library targeting `net10.0`. Reference `Cosmoteer.dll` and `HalflingCore.dll` from the `Bin` directory of the game build you want to support.
2. Set **Copy Local** to false for game DLL references (`<Private>false</Private>` in your project file). If you use Harmony, compile against `Lib.Harmony` 2.4.3 and use the launcher’s bundled Harmony at runtime. Package your own DLL and mod-specific dependencies.
3. In the game’s **Mods** menu, choose **Show Folder → User Mods**. Make a subfolder for your mod and put `mod.rules`, your compiled DLL, and your mod’s files there. Use the game’s `Standard Mods/example_mod/mod.rules` as a template, give your mod a unique ID such as `yourname.example`, and set `CompatibleGameVersions` to the game versions you support.
4. Approve and enable your mod, then restart. Check the selected mod’s details in **Mods** for loaded DLLs and warnings. Check `_modloader.txt` in the game profile’s `Logs` folder for early startup messages.

Declare callbacks as parameterless static methods. The two [YAML](https://github.com/radistmorse/CosmoteerModLoader) initializers return `void`.

| Callback | When to use it |
| --- | --- |
| `AssemblyLoadInitializer()` | Install patches before `GameApp.Main`. The mod must be approved and available at startup. |
| `GameLoadInitializer()` | Register callbacks or access the game instance before it loads game data. |
| `InitializePatches()` | Use the same phase as `GameLoadInitializer()` for EML compatibility. Any return value is discarded. |

A minimal initializer writes a message to the game log.

```csharp
public static class ExampleMod
{
    public static void GameLoadInitializer()
    {
        Halfling.Logging.Logger.Log("Example mod loaded.");
    }
}
```

Put rules actions that reference your C# code under `CustomActions` in `mod.rules`. They run after `Actions`. Use the game profile for persistent settings or other files your mod writes. The launcher loads mod code and sibling files from a temporary copy.

### Register settings from C#

Reference the launcher's `ManagedGameHost.dll` with Copy Local disabled. Call the `CosmoteerLoader.ModSettings` methods from a loader initializer. Keys are scoped to the mod's manifest ID. Keep keys and choice values stable across updates to preserve saved preferences.

```csharp
using CosmoteerLoader;

public static class ExampleMod
{
    private static ModSetting<bool> showHints = null!;

    public static void GameLoadInitializer()
    {
        showHints = ModSettings.RegisterSection("show_hints", "Hints", true, () =>
        {
            ModSettings.RegisterSection("Display", () =>
                ModSettings.RegisterInteger("hint_limit", "Maximum hints", 5, minimum: 0));
        }, description: "Show this mod's hints in the game.");
    }

    public static bool ShouldShowHints() => showHints.Value;
}
```

Use `RegisterToggle`, `RegisterInteger`, `RegisterNumber`, `RegisterText`, or `RegisterChoice` to add individual options. Numeric settings accept minimum and maximum values. Choice settings accept a list of `ModSettingChoice` values and labels. Each method returns a handle whose `Value` starts with the saved choice or declared default. Subscribe to `Changed` to react on the game's UI thread after **Apply** or **OK** saves the changes. All changed handles have their new values before any callback runs.

Use `RegisterSection(string label, Action register)` to add a collapsible section without a checkbox. Both section overloads can contain options and nested sections. Unchecking a section disables editing inside it and preserves its values. Read the checkbox handle to gate your mod's behavior. Section labels and nesting can change while saved values continue to follow their option keys.

Set `requiresRestart: true` on a setting or section checkbox to show a timing indicator with its own tooltip. Applying a change to that setting offers a game restart by default. A mod with its own application timing can call `ModSettings.ConfigureRestartNotice(tooltip, promptToRestartGame: false)` once to set shared tooltip text and suppress that prompt for its C# settings.

To listen to a choice declared in the same mod's `mod.rules`, call `ModSettings.ObserveChoice("display_style")` from your initializer and subscribe to the returned handle's `Changed` event. Its `Value` contains the selected choice ID once the game loads the mod's rules. It is `null` while the choice is unavailable. Read `Value` when initializing the behavior that consumes the setting. `Changed` fires on player edits saved through **Apply** or **OK**.

### Register settings from mod.rules

Add `ModSettings` to your manifest. Each choice setting has a stable `ID`, a display `Name`, an optional `Description`, and a `Default` that matches one of its choice IDs. You can list choices directly or group them in a `Type = Section` entry. Its `Options` can contain choices or more sections. Add a `Toggle` with an `ID`, a boolean `Default`, and an optional `Description` to put a checkbox in the header.

Selected choice `Actions` run after the mod's `Actions` and `CustomActions` on startup, in declaration order. Turning off a section skips its child settings' actions on the next startup and preserves their values. A choice or section checkbox that controls startup actions shows a restart indicator.

```text
ModSettings
[
    {
        Type = Section
        Name = "Campaign setup"
        Toggle
        {
            ID = campaign_setup
            Default = true
        }
        Options
        [
            {
                ID = starting_funds
                Name = "Builder starting funds"
                Description = "Sets the starting credits for new games on Builder difficulty."
                Default = standard
                Choices
                [
                    {
                        ID = standard
                        Name = "Standard"
                    }
                    {
                        ID = increased
                        Name = "200,000 credits"
                        Actions
                        [
                            {
                                Action = Replace
                                Replace = "<modes/career/career.rules>/EconDifficultyLevels/1/StartingMoney"
                                With = 200000
                            }
                        ]
                    }
                ]
            }
        ]
    }
]
```

### Read settings from live rules expressions

Music and Codex visibility expressions can read a choice or a section checkbox using `ModSetting(modId, settingId, fallback)`. This works in music fields such as `DynamicCondition` and `DynamicVolume` and in Codex fields such as `TempShowCondition`. The expression reads the saved value each time the game evaluates it. Section checkboxes return the strings `'true'` and `'false'`. Read the checkbox alongside any child values when the expression should depend on the section being enabled.

```text
TempShowCondition = "? ModSetting('yourname.example', 'show_hints', 'false') == 'true'"
```
