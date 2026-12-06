using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Halfling.Graphics.Mac;

internal static unsafe partial class MetalDxcPreprocessor
{
    private const uint UseCallerThread = 0x800;
    private const uint BufferDeclaration = 1; // DxcCursor_UnexposedDecl, with cbuffer at the start of its extent.
    private const uint VariableDeclaration = 9;
    private const uint NamespaceDeclaration = 22;
    private const uint DeclarationReference = 101;
    private static readonly Guid IntelliSenseClass = new("3047833c-d1c0-4b8e-9d40-102878605985");
    private static readonly Guid IntelliSenseInterface = new("b1f99513-46d6-4112-8169-dd0d6053f17d");

    internal readonly record struct BufferSymbol(string Name, int Offset, bool IsBuffer, bool IsGlobal);
    internal readonly record struct VariableReference(int Offset, int DeclarationOffset);

    // DXC's cbuffer members can leak out of namespace scopes. Use compiler-resolved
    // references to rename those members without changing locals, fields or semantics.
    internal static (List<BufferSymbol> Declarations, List<VariableReference> References) ReadBufferSymbols(
        string filePath, byte[] source) =>
        ReadShaderTree(filePath, source, ReadBufferSymbols);

    private static T ReadShaderTree<T>(string filePath, byte[] source, Func<nint, byte[], T> read)
    {
        byte[] path = Encoding.UTF8.GetBytes(filePath + "\0");
        nint intelliSense = 0, index = 0, unsaved = 0, unit = 0, root = 0;
        try
        {
            intelliSense = Create(IntelliSenseClass, IntelliSenseInterface);
            var createIndex = (delegate* unmanaged<nint, nint*, int>)Method(intelliSense, 3);
            Check(createIndex(intelliSense, &index), "create a shader index");
            fixed (byte* input = source, name = path, languageFlag = "-HV\0"u8, language = "2016\0"u8)
            {
                var createSource = (delegate* unmanaged<nint, byte*, byte*, uint, nint*, int>)Method(intelliSense, 9);
                Check(createSource(intelliSense, name, input, (uint)source.Length, &unsaved), "prepare indexed shader source");
                byte** arguments = stackalloc byte*[2] { languageFlag, language };
                var parse = (delegate* unmanaged<nint, byte*, byte**, int, nint*, uint, uint, nint*, int>)Method(index, 5);
                Check(parse(index, name, arguments, 2, &unsaved, 1, UseCallerThread, &unit), "index the shader");
            }
            var getCursor = (delegate* unmanaged<nint, nint*, int>)Method(unit, 3);
            Check(getCursor(unit, &root), "read the shader syntax tree");
            return read(root, source);
        }
        finally
        {
            Release(root);
            Release(unit);
            Release(unsaved);
            Release(index);
            Release(intelliSense);
        }
    }

    private static (List<BufferSymbol>, List<VariableReference>) ReadBufferSymbols(nint root, byte[] source)
    {
        var declarations = new List<BufferSymbol>();
        var references = new List<VariableReference>();
        var pending = new Stack<(nint Cursor, bool InBuffer, bool InGlobalScope)>();
        try
        {
            PushChildren(root, false, true, pending);
            while (pending.TryPop(out var child))
            {
                nint cursor = child.Cursor;
                try
                {
                    uint kind = CursorKind(cursor);
                    bool buffer = kind == BufferDeclaration && IsConstantBuffer(cursor, source);
                    bool global = child.InGlobalScope && kind == VariableDeclaration;
                    if (buffer || global || child.InBuffer && kind == VariableDeclaration)
                        declarations.Add(new BufferSymbol(CursorName(cursor), CursorOffset(cursor), buffer, global));
                    if (kind == DeclarationReference)
                    {
                        nint reference = ReferencedCursor(cursor);
                        try
                        {
                            if (reference != 0)
                                references.Add(new VariableReference(CursorOffset(cursor), CursorOffset(reference)));
                        }
                        finally
                        {
                            Release(reference);
                        }
                    }
                    PushChildren(cursor, buffer, child.InGlobalScope && kind == NamespaceDeclaration, pending);
                }
                finally
                {
                    Release(cursor);
                }
            }
        }
        finally
        {
            while (pending.TryPop(out var child))
                Release(child.Cursor);
        }
        return (declarations, references);
    }

    private static bool IsConstantBuffer(nint cursor, byte[] source)
    {
        var (start, _) = CursorExtent(cursor);
        return start <= source.Length && source.AsSpan(start).StartsWith("cbuffer"u8);
    }

    private static (int Start, int End) CursorExtent(nint cursor)
    {
        nint extent = 0;
        var getExtent = (delegate* unmanaged<nint, nint*, int>)Method(cursor, 3);
        Check(getExtent(cursor, &extent), "read a shader declaration extent");
        try
        {
            uint start = 0, end = 0;
            var getOffsets = (delegate* unmanaged<nint, uint*, uint*, int>)Method(extent, 6);
            Check(getOffsets(extent, &start, &end), "locate a shader declaration extent");
            return (checked((int)start), checked((int)end));
        }
        finally
        {
            Release(extent);
        }
    }

    private static uint CursorKind(nint cursor)
    {
        uint kind = 0;
        var getKind = (delegate* unmanaged<nint, uint*, int>)Method(cursor, 5);
        Check(getKind(cursor, &kind), "read a shader declaration kind");
        return kind;
    }

    private static nint ReferencedCursor(nint cursor)
    {
        nint reference = 0;
        var getReference = (delegate* unmanaged<nint, nint*, int>)Method(cursor, 12);
        Check(getReference(cursor, &reference), "resolve a shader declaration reference");
        return reference;
    }

    private static string CursorName(nint cursor)
    {
        byte* spelling = null;
        var getSpelling = (delegate* unmanaged<nint, byte**, int>)Method(cursor, 15);
        Check(getSpelling(cursor, &spelling), "read a shader declaration name");
        try
        {
            return Marshal.PtrToStringUTF8((nint)spelling);
        }
        finally
        {
            NativeMemory.Free(spelling);
        }
    }

    private static int CursorOffset(nint cursor)
    {
        nint location = 0;
        var getLocation = (delegate* unmanaged<nint, nint*, int>)Method(cursor, 4);
        Check(getLocation(cursor, &location), "locate a shader identifier");
        try
        {
            uint offset = 0;
            var getOffset = (delegate* unmanaged<nint, nint, nint, nint, uint*, int>)Method(location, 4);
            Check(getOffset(location, 0, 0, 0, &offset), "read a shader identifier offset");
            return checked((int)offset);
        }
        finally
        {
            Release(location);
        }
    }

    private static void PushChildren(nint cursor, bool inBuffer, bool inGlobalScope,
        Stack<(nint Cursor, bool InBuffer, bool InGlobalScope)> pending)
    {
        nint* children = CursorChildren(cursor, out uint count);
        try
        {
            while (count != 0)
                pending.Push((children[--count], inBuffer, inGlobalScope));
        }
        finally
        {
            NativeMemory.Free(children);
        }
    }

    private static nint* CursorChildren(nint cursor, out uint count)
    {
        uint result = 0;
        nint* children = null;
        var getChildren = (delegate* unmanaged<nint, uint, uint, uint*, nint**, int>)Method(cursor, 22);
        Check(getChildren(cursor, 0, uint.MaxValue, &result, &children), "enumerate shader declarations");
        count = result;
        return children;
    }
}
