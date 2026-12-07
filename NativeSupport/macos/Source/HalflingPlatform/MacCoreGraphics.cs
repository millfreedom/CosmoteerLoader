#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Halfling.Graphics;
using HarmonyLib;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private static void InstallGraphicsArrayCopy(Harmony harmony, Type elementType)
    {
        Type array = typeof(GraphicsArray<>).MakeGenericType(elementType);
        Patch(harmony, Method(array, nameof(GraphicsArray<int>.CopyFrom), typeof(int), elementType.MakeArrayType(), typeof(int), typeof(int)),
            transpiler: nameof(RemoveDuplicateGraphicsOffset));
    }

    private static IEnumerable<CodeInstruction> RemoveDuplicateGraphicsOffset(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        int loadPointer = Array.FindIndex(code, instruction => instruction.opcode == OpCodes.Callvirt &&
            instruction.operand is MethodInfo { Name: nameof(GraphicsArray<int>.GetUnsafeTempPointer) });
        OpCode[] duplicateOffset = [OpCodes.Ldarg_1, OpCodes.Conv_I, OpCodes.Sizeof, OpCodes.Mul, OpCodes.Add];
        if (loadPointer < 0 || !code.Skip(loadPointer + 1).Take(duplicateOffset.Length).Select(instruction => instruction.opcode).SequenceEqual(duplicateOffset))
            throw new InvalidOperationException("Could not find the duplicate destination offset in the graphics array copy.");

        for (int index = loadPointer + 1; index <= loadPointer + duplicateOffset.Length; index++)
        {
            code[index].opcode = OpCodes.Nop;
            code[index].operand = null;
        }
        return code;
    }
}
