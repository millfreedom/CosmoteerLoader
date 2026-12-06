using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Halfling.Graphics.Mac;

internal static unsafe partial class MetalDxcPreprocessor
{
    private const uint FieldDeclaration = 6;

    internal static IReadOnlyDictionary<int, int> ReadFieldArrayLengths(string path, string source) =>
        ReadShaderTree(path, Encoding.UTF8.GetBytes(source), ReadFieldArrayLengths);

    private static IReadOnlyDictionary<int, int> ReadFieldArrayLengths(nint root, byte[] source)
    {
        var lengths = new Dictionary<int, int>();
        var pending = new Stack<nint>();
        try
        {
            PushChildren(root);
            while (pending.TryPop(out nint cursor))
            {
                try
                {
                    if (CursorKind(cursor) == FieldDeclaration)
                    {
                        int offset = CursorOffset(cursor);
                        if ((uint)offset < (uint)source.Length && ReadFieldArrayLength(cursor) is int length)
                            lengths.TryAdd(Encoding.UTF8.GetCharCount(source.AsSpan(0, offset)), length);
                    }
                    else
                    {
                        PushChildren(cursor);
                    }
                }
                finally
                {
                    Release(cursor);
                }
            }
        }
        finally
        {
            while (pending.TryPop(out nint cursor))
                Release(cursor);
        }
        return lengths;

        void PushChildren(nint cursor)
        {
            nint* children = CursorChildren(cursor, out uint count);
            try
            {
                while (count != 0)
                    pending.Push(children[--count]);
            }
            finally
            {
                NativeMemory.Free(children);
            }
        }
    }

    private static int? ReadFieldArrayLength(nint cursor)
    {
        nint type = 0;
        byte* spelling = null;
        try
        {
            var getType = (delegate* unmanaged<nint, nint*, int>)Method(cursor, 9);
            Check(getType(cursor, &type), "read a shader interface field type");
            if (type == 0)
                return null;

            var getSpelling = (delegate* unmanaged<nint, byte**, int>)Method(type, 3);
            Check(getSpelling(type, &spelling), "read a shader interface array size");
            // DXC's type spelling contains an evaluated extent, for example "float4 [2]".
            ReadOnlySpan<char> name = Marshal.PtrToStringUTF8((nint)spelling).AsSpan().Trim();
            int bracket = name.IndexOf('[');
            return bracket >= 0 && name[^1] == ']' &&
                int.TryParse(name[(bracket + 1)..^1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int length)
                ? length : null;
        }
        finally
        {
            NativeMemory.Free(spelling);
            Release(type);
        }
    }
}
