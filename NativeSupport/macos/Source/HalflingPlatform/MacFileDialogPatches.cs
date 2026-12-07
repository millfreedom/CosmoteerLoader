#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using Halfling.Platforms.Mac;
using HarmonyLib;
using Microsoft.VisualBasic.FileIO;

namespace Halfling.Platforms;

internal static class MacFileDialogPatches
{
    private const string OpenFileDialog = "System.Windows.Forms.OpenFileDialog";
    private const string SaveFileDialog = "System.Windows.Forms.SaveFileDialog";
    private const string FileDialog = "System.Windows.Forms.FileDialog";
    private const string CommonDialog = "System.Windows.Forms.CommonDialog";

    private static readonly (string Type, string Method)[] DialogTargets =
    [
        ("Cosmoteer.DotTraceRunner", "GetDotTracePath"),
        ("Cosmoteer.Editors.ParticleEffectEditor", "LoadLayerFromFile"),
        ("Cosmoteer.Editors.ParticleEffectEditor", "OnSaveAs"),
        ("Cosmoteer.Editors.PlanetGeneratorEditor", "OnLoadFromFile"),
        ("Cosmoteer.Editors.PlanetGeneratorEditor", "OnSaveAs"),
        ("Cosmoteer.Game.Gui.Build.BuildToolbox+<OnImportPngClicked>d__140", "MoveNext"),
        ("Cosmoteer.Game.Gui.Crew.RosterWindow+<OnImportNamesClicked>d__43", "MoveNext"),
        ("Cosmoteer.GameApp", "LoadSaveFromRec"),
        ("Cosmoteer.Generators.Textures.TextureGeneratorEditor", "OnLoadFromFile"),
        ("Cosmoteer.Generators.Textures.TextureGeneratorEditor", "OnQuickGui"),
        ("Cosmoteer.Generators.Textures.TextureGeneratorEditor", "OnSaveAs"),
        ("Cosmoteer.Gui.LoadSaveGameDialog", "OnLoadFromFileClicked"),
        ("Cosmoteer.Gui.ModsDialog+<>c__DisplayClass16_0", "<PopulateModsList>b__3"),
        ("Cosmoteer.Gui.ModsDialog+<OnInstallModClicked>d__22", "MoveNext"),
        ("Cosmoteer.Gui.Multiplayer.GameSetupScreen+<OnLoadReplayClicked>d__98", "MoveNext"),
        ("Cosmoteer.Gui.SaveMediaDialog", "OnSaveAsClicked"),
        ("Cosmoteer.Gui.ShipLibraryDialog", "<.ctor>b__43_0"),
        ("Cosmoteer.Gui.ShipLibraryDialog", "<.ctor>b__43_1"),
        ("Cosmoteer.Steamworks.WorkshopUploaderDialog", "OnSelectPreviewFileClicked"),
        ("Halfling.Particles.Updaters.ParticleValueCurve", "Halfling.Developer.Editing.IEditable.OnEditorGui"),
    ];

    private static readonly string[] TrashTargets =
    [
        "Cosmoteer.Gui.LoadSaveGameDialog+<>c__DisplayClass27_0+<<OnFolderSelected>b__0>d",
        "Cosmoteer.Gui.ShipLibraryDialog+<>c__DisplayClass51_0+<<OnShipAdded>b__3>d",
        "Cosmoteer.Modes.Creative.Gui.ShipsToolbox+<>c__DisplayClass16_0+<<OnShipAdded>b__6>d",
    ];

    private static int openDialogs;

    internal static bool IsOpen => Volatile.Read(ref openDialogs) != 0;

    internal static void Install(Harmony harmony, Assembly game)
    {
        foreach (var (type, method) in DialogTargets)
            InstallPatch(type, method, nameof(UseNativeFileDialog));

        foreach (string type in TrashTargets)
            InstallPatch(type, "MoveNext", nameof(UseMacTrash));

        void InstallPatch(string typeName, string methodName, string transpiler)
        {
            try
            {
                Type type = game.GetType(typeName, throwOnError: true)!;
                MethodInfo method = AccessTools.DeclaredMethod(type, methodName)
                    ?? throw new MissingMethodException(typeName, methodName);
                harmony.Patch(method, transpiler: new HarmonyMethod(typeof(MacFileDialogPatches), transpiler));
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Could not install macOS file support for {typeName}.{methodName}.", error);
            }
        }
    }

    private static IEnumerable<CodeInstruction> UseNativeFileDialog(IEnumerable<CodeInstruction> instructions, ILGenerator generator,
        MethodBase original)
    {
        var dialogLocals = original.GetMethodBody()!.LocalVariables
            .Where(local => local.LocalType.FullName is OpenFileDialog or SaveFileDialog or FileDialog)
            .ToDictionary(local => local.LocalIndex, _ => generator.DeclareLocal(typeof(MacFileDialog)));
        CodeInstruction[] code = instructions.ToArray();
        int constructors = 0;
        int modalCalls = 0;

        foreach (CodeInstruction instruction in code)
        {
            bool loadsLocal = instruction.IsLdloc();
            bool storesLocal = instruction.IsStloc();
            if ((loadsLocal || storesLocal) && dialogLocals.TryGetValue(instruction.LocalIndex(), out LocalBuilder? local))
            {
                instruction.opcode = loadsLocal ? OpCodes.Ldloc : OpCodes.Stloc;
                instruction.operand = local;
            }

            if (instruction.operand is ConstructorInfo constructor && constructor.DeclaringType?.FullName is OpenFileDialog or SaveFileDialog)
            {
                if (instruction.opcode != OpCodes.Newobj || constructor.GetParameters().Length != 0)
                    throw new InvalidOperationException($"Unexpected file dialog constructor in {original}.");

                string factory = constructor.DeclaringType.FullName == OpenFileDialog ? nameof(CreateOpenDialog) : nameof(CreateSaveDialog);
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.DeclaredMethod(typeof(MacFileDialogPatches), factory);
                constructors++;
            }
            else if (instruction.operand is MethodInfo method && method.DeclaringType?.FullName is FileDialog or CommonDialog)
            {
                Type[] parameters = method.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
                instruction.operand = AccessTools.DeclaredMethod(typeof(MacFileDialog), method.Name, parameters)
                    ?? throw new MissingMethodException(typeof(MacFileDialog).Name, method.Name);
                if (method.Name == nameof(MacFileDialog.ShowDialog))
                    modalCalls++;
            }
        }

        if (constructors == 0 || constructors != modalCalls)
            throw new InvalidOperationException($"Could not match file dialog creation and display in {original}.");

        return code;
    }

    private static IEnumerable<CodeInstruction> UseMacTrash(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        MethodInfo delete = AccessTools.DeclaredMethod(typeof(FileSystem), nameof(FileSystem.DeleteFile),
            [typeof(string), typeof(UIOption), typeof(RecycleOption)]);
        CodeInstruction replacement = code.Single(instruction => instruction.Calls(delete));
        replacement.operand = AccessTools.DeclaredMethod(typeof(MacFileDialogPatches), nameof(DeleteFile));
        return code;
    }

    private static void DeleteFile(string filename, UIOption ui, RecycleOption recycle)
    {
        if (recycle == RecycleOption.SendToRecycleBin)
            MacPlatform.MoveFileToTrash(filename);
        else
            FileSystem.DeleteFile(filename);
    }

    private static MacFileDialog CreateOpenDialog() => new(save: false);

    private static MacFileDialog CreateSaveDialog() => new(save: true);

    private sealed class MacFileDialog(bool save)
    {
        public string? Filter { get; set; }
        public string? InitialDirectory { get; set; }
        public string? FileName { get; set; }
        public int FilterIndex { get; set; } = 1;
        public bool RestoreDirectory { get; set; }

        public int ShowDialog()
        {
            Interlocked.Increment(ref openDialogs);
            try
            {
                var dialogs = ((MacPlatform)App.Platform).DesktopDialogs;
                if (dialogs.ChooseFile(save, Filter, InitialDirectory, FileName, FilterIndex, RestoreDirectory) is not { } selected)
                    return 2; // DialogResult.Cancel

                (FileName, FilterIndex) = selected;
                return 1; // DialogResult.OK
            }
            finally
            {
                Interlocked.Decrement(ref openDialogs);
            }
        }
    }
}
