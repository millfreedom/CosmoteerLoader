#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Halfling.Audio;
using Halfling.Audio.Mac;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Text;
using Halfling.Input;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Platforms.Mac;
using HarmonyLib;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private static readonly ConditionalWeakTable<WidgetTextEditController, CompositionPreview> Previews = new();

    internal static void Install(Harmony harmony, Assembly core)
    {
        if (core != typeof(Platform).Assembly)
            throw new InvalidOperationException("The macOS support and the game must share the same HalflingCore assembly.");

        Patch(harmony, Method(typeof(Platform), nameof(Platform.Create), typeof(OSPlatform)), prefix: nameof(CreateMacPlatform));
        Patch(harmony, Constructor(typeof(OTFile), typeof(string)), transpiler: nameof(ResolveRulesOpen));
        Patch(harmony, Constructor(typeof(OTFile), typeof(AbsolutePath), typeof(OTFile)), transpiler: nameof(ResolveRulesOpen));
        Patch(harmony, Method(typeof(OTFile), "GetReferencedFile", typeof(FilePath)), transpiler: nameof(ResolveRulesExists));
        Patch(harmony, Method(typeof(TextureData), nameof(TextureData.LoadFrom), typeof(string)), prefix: nameof(ResolveAssetPath));
        Patch(harmony, Method(typeof(TextureData), nameof(TextureData.LoadFrom), typeof(string), typeof(PostProcessParams)), prefix: nameof(ResolveAssetPath));
        Patch(harmony, Constructor(typeof(WavSoundStream), typeof(string)), prefix: nameof(ResolveAssetPath));
        Patch(harmony, Constructor(typeof(OggVorbisSoundStream), typeof(string)), prefix: nameof(ResolveAssetPath));
        Patch(harmony, Method(typeof(SoundStream), nameof(SoundStream.FromFile), typeof(string)), prefix: nameof(OpenMacMp3));
        Patch(harmony, Method(typeof(FileChangeWatcher), nameof(FileChangeWatcher.Subscribe), typeof(AbsolutePath), typeof(FileSystemEventHandler)), prefix: nameof(SubscribeToFile));
        Patch(harmony, Method(typeof(FileChangeWatcher), nameof(FileChangeWatcher.Unsubscribe), typeof(AbsolutePath), typeof(FileSystemEventHandler)), prefix: nameof(UnsubscribeFromFile));

        Type writer = typeof(Logger).GetNestedType("LogInputWriter", BindingFlags.NonPublic)
            ?? throw new MissingMemberException(typeof(Logger).FullName, "LogInputWriter");
        Patch(harmony, Method(writer, "Flush"), transpiler: nameof(OrderConsoleLocks));
        Patch(harmony, Method(writer, "Write", typeof(char)), transpiler: nameof(OrderConsoleLocks));

        Patch(harmony, Method(typeof(WidgetTextEditController), "HandleTypedInput", typeof(object), typeof(EventArgs)), transpiler: nameof(ReadImeComposition));
        Patch(harmony, Method(typeof(WidgetTextEditController), "OnComponentDeactivated"), postfix: nameof(ClearImeComposition));
        Patch(harmony, Method(typeof(GraphicsManager), "RefreshShaderConstants"), transpiler: nameof(UseSafeShaderConstants));

        InstallShaders(harmony);
        InstallVorbis(harmony);
        InstallNetworking(harmony);
        InstallCrashHandling(harmony);
        MacPlatform.PrepareGraphicsArray = elementType => InstallGraphicsArrayCopy(harmony, elementType);
    }

    private static void Patch(Harmony harmony, MethodBase target, string? prefix = null, string? postfix = null, string? transpiler = null)
    {
        HarmonyMethod? Hook(string? name) => name is null ? null : new HarmonyMethod(HookMethod(name));

        try
        {
            harmony.Patch(target, Hook(prefix), Hook(postfix), Hook(transpiler));
        }
        catch (Exception error)
        {
            throw new InvalidOperationException($"Could not install macOS support for {target.DeclaringType?.FullName}.{target.Name}.", error);
        }
    }

    private static MethodInfo Method(Type type, string name, params Type[] arguments) =>
        AccessTools.DeclaredMethod(type, name, arguments) ?? throw new MissingMethodException(type.FullName, name);

    private static MethodInfo HookMethod(string name) => typeof(MacCorePatches).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new MissingMethodException(typeof(MacCorePatches).FullName, name);

    private static ConstructorInfo Constructor(Type type, params Type[] arguments) =>
        AccessTools.DeclaredConstructor(type, arguments) ?? throw new MissingMethodException(type.FullName, ".ctor");

    private static bool CreateMacPlatform(OSPlatform __0, ref Platform __result)
    {
        if (__0 != OSPlatform.OSX)
            return true;

        __result = new MacPlatform();
        return false;
    }

    private static void ResolveAssetPath(ref string __0) => __0 = MacPlatform.ResolveAssetPath(__0);

    private static IEnumerable<CodeInstruction> ResolveRulesOpen(IEnumerable<CodeInstruction> instructions) =>
        ReplaceCall(instructions, Constructor(typeof(StreamReader), typeof(string)), HookMethod(nameof(OpenRulesReader)));

    private static StreamReader OpenRulesReader(string path) => new(MacPlatform.ResolveAssetPath(path));

    private static IEnumerable<CodeInstruction> ResolveRulesExists(IEnumerable<CodeInstruction> instructions) =>
        ReplaceCall(instructions, Method(typeof(File), nameof(File.Exists), typeof(string)), HookMethod(nameof(RulesFileExists)));

    private static bool RulesFileExists(string path) => File.Exists(MacPlatform.ResolveAssetPath(path));

    private static bool OpenMacMp3(string __0, ref SoundStream __result)
    {
        if (!__0.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            return true;

        __result = new MacMp3SoundStream(__0);
        return false;
    }

    private static bool SubscribeToFile(AbsolutePath __0, FileSystemEventHandler __1)
    {
        MacCoreFileWatching.Subscribe(__0, __1);
        return false;
    }

    private static bool UnsubscribeFromFile(AbsolutePath __0, FileSystemEventHandler __1)
    {
        MacCoreFileWatching.Unsubscribe(__0, __1);
        return false;
    }

    private static IEnumerable<CodeInstruction> OrderConsoleLocks(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        List<CodeInstruction> code = instructions.ToList();
        FieldInfo buffer = AccessTools.DeclaredField(original.DeclaringType, "_sb");
        int lockField = code.FindIndex(instruction => instruction.LoadsField(buffer));
        if (lockField < 1 || code[lockField - 1].opcode != OpCodes.Ldarg_0)
            throw new InvalidOperationException("Could not find the log writer's lock.");

        code[lockField - 1].opcode = OpCodes.Nop;
        code[lockField].opcode = OpCodes.Call;
        code[lockField].operand = AccessTools.PropertyGetter(typeof(Console), nameof(Console.Out));
        return code;
    }

    private static IEnumerable<CodeInstruction> ReadImeComposition(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        MethodInfo dequeue = Method(typeof(Keyboard), nameof(Keyboard.DequeueTypedChar));
        CodeInstruction call = code.Single(instruction => instruction.Calls(dequeue));
        int index = code.IndexOf(call);
        var loadController = new CodeInstruction(OpCodes.Ldarg_0);
        loadController.labels.AddRange(call.labels);
        call.labels.Clear();
        call.opcode = OpCodes.Call;
        call.operand = HookMethod(nameof(DequeueComposedChar));
        code.Insert(index, loadController);
        return code;
    }

    private static TypedChar DequeueComposedChar(Keyboard keyboard, WidgetTextEditController controller)
    {
        TypedChar typed = keyboard.DequeueTypedChar();
        if (MacPlatform.TryGetDequeuedImeComposition(keyboard, out string text, out int caretIndex))
            ShowImeComposition(controller, text, caretIndex);
        return typed;
    }

    private static void ShowImeComposition(WidgetTextEditController controller, string text, int caretIndex)
    {
        var markedText = new StringBuilder(text.Length);
        int caret = 0;
        for (int index = 0; index < text.Length; index++)
        {
            char character = controller.CharFilter?.Invoke(text[index]) ?? text[index];
            if (char.IsControl(character) && character != '\n')
                continue;
            markedText.Append(character);
            if (index < caretIndex)
                caret++;
        }

        if (markedText.Length == 0)
        {
            ClearImeComposition(controller);
            return;
        }

        TextSelectionProvider selection = controller.SelectionProvider;
        string currentText = selection.TextProvider.Text;
        if (!Previews.TryGetValue(controller, out CompositionPreview? preview) || currentText != preview.DisplayText)
        {
            preview = new CompositionPreview(currentText, selection.SelectionStart, selection.SelectionEnd);
            Previews.Remove(controller);
            Previews.Add(controller, preview);
        }

        int start = Math.Min(preview.Start.NextCharIndex, preview.End.NextCharIndex);
        int end = Math.Max(preview.Start.NextCharIndex, preview.End.NextCharIndex);
        preview.DisplayText = string.Concat(preview.OriginalText.AsSpan(0, start), markedText.ToString(), preview.OriginalText.AsSpan(end));
        selection.TextProvider.Text = preview.DisplayText;
        if (Previews.TryGetValue(controller, out CompositionPreview? active) && active == preview)
        {
            preview.DisplayText = selection.TextProvider.Text;
            selection.CaretLocation = new CaretLocation(start + caret, CaretLocation.CharSide.Left);
        }
    }

    private static void ClearImeComposition(WidgetTextEditController __instance)
    {
        if (!Previews.TryGetValue(__instance, out CompositionPreview? preview))
            return;

        Previews.Remove(__instance);
        TextSelectionProvider selection = __instance.SelectionProvider;
        if (selection.TextProvider.Text == preview.DisplayText)
        {
            selection.TextProvider.Text = preview.OriginalText;
            selection.SetSelectionRange(preview.Start, preview.End);
        }
    }

    private sealed record CompositionPreview(string OriginalText, CaretLocation Start, CaretLocation End)
    {
        public string? DisplayText { get; set; }
    }

    private static IEnumerable<CodeInstruction> UseSafeShaderConstants(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        CodeInstruction cast = code.Single(instruction => instruction.operand is MethodInfo { Name: nameof(Unsafe.As) } method &&
            method.DeclaringType == typeof(Unsafe) && method.ReturnType == typeof(List<ShaderConstant>));
        cast.operand = HookMethod(nameof(GetShaderConstants));
        return code;
    }

    private static List<ShaderConstant> GetShaderConstants(IReadOnlyList<ShaderConstant> constants) =>
        constants as List<ShaderConstant> ?? constants.ToList();

    private static IEnumerable<CodeInstruction> ReplaceCall(IEnumerable<CodeInstruction> instructions, MethodBase original, MethodInfo replacement)
    {
        CodeInstruction[] code = instructions.ToArray();
        CodeInstruction call = code.Single(instruction => Equals(instruction.operand, original) &&
            (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Newobj));
        call.opcode = OpCodes.Call;
        call.operand = replacement;
        return code;
    }
}
