#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using HarmonyLib;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private static void InstallShaders(Harmony harmony)
    {
        Type factory = typeof(ShaderFactory);
        Type key = factory.GetNestedType("ShaderKey", BindingFlags.NonPublic) ??
            throw new MissingMemberException(factory.FullName, "ShaderKey");
        Patch(harmony, Method(factory, nameof(ShaderFactory.Load), typeof(string), typeof(string), typeof(string), typeof(string), typeof(bool?), typeof(bool?)),
            transpiler: nameof(AddGeometryToLoadKey));
        Patch(harmony, Constructor(key, typeof(Shader)), transpiler: nameof(AddGeometryToCreatedKey));
        Patch(harmony, Method(typeof(Shader.CreationParameters), nameof(Shader.CreationParameters.Equals), typeof(Shader.CreationParameters)),
            postfix: nameof(CompareGeometryEntryPoint));
        Patch(harmony, Method(typeof(Shader.CreationParameters), nameof(Shader.CreationParameters.GetHashCode)),
            postfix: nameof(HashGeometryEntryPoint));

        var readers = factory.GetInterfaceMap(typeof(IBaseDeserializer<ObjectTextSerializer, IOTNode>));
        int read = Array.FindIndex(readers.InterfaceMethods, method => method.Name == "Read");
        if (read < 0)
            throw new MissingMethodException(factory.FullName, "IBaseDeserializer.Read");
        Patch(harmony, readers.TargetMethods[read], transpiler: nameof(ReadGeometryEntryPoint));

        var writers = factory.GetInterfaceMap(typeof(IBaseSerializer<ObjectTextSerializer, IOTNode>));
        int write = Array.FindIndex(writers.InterfaceMethods, method => method.Name == "Write");
        if (write < 0)
            throw new MissingMethodException(factory.FullName, "IBaseSerializer.Write");
        Patch(harmony, writers.TargetMethods[write], prefix: nameof(UseShaderGroup), postfix: nameof(WriteGeometryEntryPoint));
    }

    private static IEnumerable<CodeInstruction> AddGeometryToLoadKey(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        CodeInstruction key = code.Single(instruction => instruction.operand is ConstructorInfo { DeclaringType.Name: "ShaderKey" });
        InsertBefore(code, key, [new CodeInstruction(OpCodes.Ldarg_S, (byte)4), CodeInstruction.Call(typeof(MacCorePatches), nameof(ShaderEntryPointKey))]);
        return code;
    }

    private static IEnumerable<CodeInstruction> AddGeometryToCreatedKey(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        MethodInfo pixel = AccessTools.PropertyGetter(typeof(Shader.CreationParameters), nameof(Shader.CreationParameters.PixelEntryPoint));
        CodeInstruction call = code.Single(instruction => instruction.Calls(pixel));
        code.InsertRange(code.IndexOf(call) + 1,
        [
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Shader), nameof(Shader.CreateParams))),
            new CodeInstruction(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Shader.CreationParameters), nameof(Shader.CreationParameters.GeometryEntryPoint))),
            new CodeInstruction(OpCodes.Call, HookMethod(nameof(ShaderEntryPointKey))),
        ]);
        return code;
    }

    // The stock key already stores two entry points. Encode geometry into the pixel entry only at key construction.
    private static string ShaderEntryPointKey(string pixel, string? geometry) => string.Concat(pixel, "\0", geometry);

    private static void CompareGeometryEntryPoint(Shader.CreationParameters __instance, Shader.CreationParameters? __0, ref bool __result) =>
        __result = __result && (__instance.GeometryEntryPoint ?? string.Empty) == (__0?.GeometryEntryPoint ?? string.Empty);

    private static void HashGeometryEntryPoint(Shader.CreationParameters __instance, ref int __result) =>
        __result = HashCode.Combine(__result, __instance.GeometryEntryPoint ?? string.Empty);

    private static IEnumerable<CodeInstruction> ReadGeometryEntryPoint(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        CodeInstruction geometry = code.Single(instruction => instruction.opcode == OpCodes.Ldstr &&
            (string?)instruction.operand == Shader.DefaultGeometryEntryPoint);
        InsertBefore(code, geometry, [new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldarg_2)]);
        geometry.opcode = OpCodes.Call;
        geometry.operand = HookMethod(nameof(GeometryEntryPointForNode));
        return code;
    }

    private static string GeometryEntryPointForNode(ObjectTextSerializer serializer, IOTNode node) =>
        node is OTGroupNode group && serializer.TryReadFromPath<string>(group, "GeometryEntryPoint", out string? geometry)
            ? geometry ?? string.Empty
            : Shader.DefaultGeometryEntryPoint;

    private static void UseShaderGroup(ref IOTNode __1, object? __2)
    {
        if (__1 is OTFieldNode && __2 is Shader shader &&
            (shader.CreateParams.VertexEntryPoint != Shader.DefaultVertexEntryPoint ||
             shader.CreateParams.PixelEntryPoint != Shader.DefaultPixelEntryPoint ||
             shader.CreateParams.GeometryEntryPoint != Shader.DefaultGeometryEntryPoint))
            __1 = OTGroupNode.Replace(__1, Array.Empty<string>(), Array.Empty<string>());
    }

    private static void WriteGeometryEntryPoint(ObjectTextSerializer __0, IOTNode __1, object? __2)
    {
        if (__1 is not OTGroupNode group || __2 is not Shader shader)
            return;

        var parameters = shader.CreateParams;
        if (parameters.GeometryEntryPoint != Shader.DefaultGeometryEntryPoint || __0.HasPath(group, "GeometryEntryPoint"))
            __0.WriteToPath(group, "GeometryEntryPoint", parameters.GeometryEntryPoint ?? string.Empty);
        if (parameters.PixelEntryPoint != Shader.DefaultPixelEntryPoint)
            __0.WriteToPath(group, "PixelEntryPoint", parameters.PixelEntryPoint);
    }

    private static void InsertBefore(List<CodeInstruction> code, CodeInstruction anchor, CodeInstruction[] inserted)
    {
        inserted[0].labels.AddRange(anchor.labels);
        anchor.labels.Clear();
        code.InsertRange(code.IndexOf(anchor), inserted);
    }
}
