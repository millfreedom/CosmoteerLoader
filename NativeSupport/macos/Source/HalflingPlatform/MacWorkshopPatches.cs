#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Platforms.Mac;
using HarmonyLib;

namespace Halfling.Platforms;

internal static class MacWorkshopPatches
{
    internal static void Install(Harmony harmony, Assembly game)
    {
        Type dialog = game.GetType("Cosmoteer.Steamworks.WorkshopUploaderDialog", throwOnError: true)!;
        MethodInfo preview = AccessTools.DeclaredMethod(dialog, "SetPreviewFile", [typeof(AbsolutePath)])
            ?? throw new MissingMethodException(dialog.FullName, "SetPreviewFile");
        var transpiler = new HarmonyMethod(typeof(MacWorkshopPatches), nameof(ReplacePreviewEncoder));
        harmony.Patch(preview, transpiler: transpiler);
    }

    private static IEnumerable<CodeInstruction> ReplacePreviewEncoder(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        int load = Array.FindIndex(code, instruction => CallsDrawingImage(instruction, "FromFile"));
        int save = Array.FindIndex(code, instruction => CallsDrawingImage(instruction, "Save"));
        int dispose = Array.FindIndex(code, instruction => CallsDrawingImage(instruction, "Dispose"));
        if (load < 0 || save <= load + 1 || dispose <= save ||
            !code.Skip(load + 1).Take(save - load - 1).Any(instruction => instruction.opcode == OpCodes.Stloc_1))
            throw new InvalidOperationException("Could not find the Workshop preview conversion block.");

        code[load].opcode = OpCodes.Call;
        code[load].operand = AccessTools.DeclaredMethod(typeof(MacWorkshopPatches), nameof(EncodePreview));
        code[load + 1].opcode = OpCodes.Stloc_1;
        code[load + 1].operand = null;
        for (int index = load + 2; index <= dispose; index++)
        {
            code[index].opcode = OpCodes.Nop;
            code[index].operand = null;
        }
        return code;
    }

    private static bool CallsDrawingImage(CodeInstruction instruction, string methodName) =>
        instruction.operand is MethodInfo method && method.DeclaringType?.FullName == "System.Drawing.Image" &&
        method.Name == methodName;

    private static string EncodePreview(string path)
    {
        using TextureData preview = TextureData.LoadFrom(MacPlatform.ResolveAssetPath(path));
        string destination = Path.Combine(Path.GetTempPath(), $"CosmoteerWorkshop-{Guid.NewGuid():N}.jpg");
        using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            preview.SaveTo(output, ImageFileFormat.Jpeg);
        }
        catch
        {
            output.Dispose();
            File.Delete(destination);
            throw;
        }
        return destination;
    }
}
