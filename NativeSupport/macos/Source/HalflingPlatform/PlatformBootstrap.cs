#nullable enable

using System;
using System.Reflection;
using HarmonyLib;

namespace Halfling.Platforms;

public static class PlatformBootstrap
{
    public static void Install(Assembly game, Assembly core)
    {
        var harmony = new Harmony("CosmoteerLoader.MacOS");
        try
        {
            MacCorePatches.Install(harmony, core);
            MacGamePatches.Install(harmony, game, core);
            MacFileDialogPatches.Install(harmony, game);
            MacGameTexturePatches.Install(harmony, game);
            MacWorkshopPatches.Install(harmony, game);
        }
        catch (Exception error)
        {
            throw new InvalidOperationException("Could not install the required macOS game hooks.", error);
        }
    }
}
