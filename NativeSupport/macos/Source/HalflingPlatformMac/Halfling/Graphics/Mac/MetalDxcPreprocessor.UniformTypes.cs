using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Halfling.Graphics.Mac;

internal static unsafe partial class MetalDxcPreprocessor
{
    private const uint TypedefDeclaration = 20;
    private const uint TypeAliasDeclaration = 36;
    private const uint TypeReference = 43;
    private static readonly Regex LiteralMatrixDimensions = new(
        @"^<\s*\w+\s*,\s*([1-4])\s*,\s*([1-4])\s*>", RegexOptions.CultureInvariant);

    internal enum AuthoredUniformKind { Other, Bool, Matrix, Vector }
    internal enum AuthoredMatrixMajor { Default, Row, Column }

    internal readonly record struct AuthoredUniformType(string Buffer, string Name, int BufferOffset, int DeclarationOffset,
        AuthoredUniformKind Kind, int MatrixRows, int MatrixColumns, AuthoredMatrixMajor MatrixMajor);

    private readonly record struct TypeShape(
        AuthoredUniformKind Kind, AuthoredMatrixMajor MatrixMajor, int Rows = 0, int Columns = 0, bool Resource = false);

    private readonly record struct TypeHead(TypeShape Shape, bool LocalStorage, int ReferenceStart = -1, int ReferenceEnd = -1);

    internal static IReadOnlyList<AuthoredUniformType> ReadUniformTypes(string filePath, byte[] source) =>
        ReadShaderTree(filePath, source, ReadUniformTypes);

    private static IReadOnlyList<AuthoredUniformType> ReadUniformTypes(nint root, byte[] source)
    {
        var reader = new UniformTypeReader(source);
        reader.ReadScope(root, "$Globals", -1);
        reader.Uniforms.Sort((left, right) => left.DeclarationOffset.CompareTo(right.DeclarationOffset));
        return reader.Uniforms;
    }

    private sealed class UniformTypeReader(byte[] source)
    {
        private readonly Dictionary<int, TypeShape> _aliases = new();
        private readonly HashSet<int> _activeAliases = new();
        internal List<AuthoredUniformType> Uniforms { get; } = new();

        internal void ReadScope(nint cursor, string buffer, int bufferOffset)
        {
            nint* children = CursorChildren(cursor, out uint count);
            try
            {
                for (uint index = 0; index < count; index++)
                {
                    nint child = children[index];
                    uint kind = CursorKind(child);
                    if (kind == NamespaceDeclaration && bufferOffset < 0)
                        ReadScope(child, buffer, bufferOffset);
                    else if (kind == BufferDeclaration && IsConstantBuffer(child, source))
                        ReadScope(child, CursorName(child), CursorOffset(child));
                    else if (kind == VariableDeclaration)
                    {
                        int offset = CursorOffset(child);
                        string name = CursorName(child);
                        if (!TryReadHead(child, kind, name, offset, out var head))
                            continue;
                        var shape = Resolve(head, child);
                        if (bufferOffset < 0 && (head.LocalStorage || shape.Resource))
                            continue;
                        Uniforms.Add(new AuthoredUniformType(buffer, name, bufferOffset, offset,
                            shape.Kind, shape.Rows, shape.Columns, shape.MatrixMajor));
                    }
                }
            }
            finally
            {
                ReleaseChildren(children, count);
            }
        }

        private TypeShape Resolve(TypeHead head, nint cursor)
        {
            if (head.ReferenceStart < 0)
                return head.Shape;

            // A TypeRef inside a template argument or initializer describes that
            // expression's type, not the type of the declared uniform.
            nint* children = CursorChildren(cursor, out uint count);
            try
            {
                for (uint index = 0; index < count; index++)
                {
                    nint child = children[index];
                    if (CursorKind(child) != TypeReference)
                        continue;
                    int position = CursorOffset(child);
                    if (position < head.ReferenceStart || position >= head.ReferenceEnd)
                        continue;
                    nint reference = ReferencedCursor(child);
                    try
                    {
                        if (reference == 0 || !TryResolveAlias(reference, out var alias))
                            continue;
                        return alias.Kind == AuthoredUniformKind.Matrix && head.Shape.MatrixMajor != AuthoredMatrixMajor.Default
                            ? alias with { MatrixMajor = head.Shape.MatrixMajor } : alias;
                    }
                    finally
                    {
                        Release(reference);
                    }
                }
                return head.Shape;
            }
            finally
            {
                ReleaseChildren(children, count);
            }
        }

        private bool TryResolveAlias(nint cursor, out TypeShape shape)
        {
            shape = default;
            uint kind = CursorKind(cursor);
            if (kind is not (TypedefDeclaration or TypeAliasDeclaration))
                return false;
            int offset = CursorOffset(cursor);
            // DXC also invents typedef cursors for built-in types. They have no
            // declaration in the unsaved input buffer.
            if (offset == 0)
                return false;
            if (_aliases.TryGetValue(offset, out shape))
                return true;
            if (!_activeAliases.Add(offset))
                return false;
            try
            {
                if (!TryReadHead(cursor, kind, CursorName(cursor), offset, out var head))
                    return false;
                shape = Resolve(head, cursor);
                _aliases.Add(offset, shape);
                return true;
            }
            finally
            {
                _activeAliases.Remove(offset);
            }
        }

        private bool TryReadHead(nint cursor, uint kind, string name, int offset, out TypeHead head)
        {
            head = default;
            if (string.IsNullOrEmpty(name) || offset >= source.Length ||
                !source.AsSpan(offset).StartsWith(Encoding.UTF8.GetBytes(name)))
                return false;
            var (start, end) = CursorExtent(cursor);
            if (kind == TypeAliasDeclaration)
            {
                // 'using Alias = Type' puts the type after the declared name.
                int nameEnd = offset + Encoding.UTF8.GetByteCount(name);
                if (nameEnd >= end || end > source.Length)
                    return false;
                ReadOnlySpan<byte> tail = SkipTrivia(source.AsSpan(nameEnd, end - nameEnd));
                if (!tail.StartsWith("="u8))
                    return false;
                start = end - tail.Length + 1;
            }
            else
            {
                end = offset;
            }
            if (start >= end || end > source.Length)
                return false;

            head = ReadTypeHead(source.AsSpan(start, end - start), start);
            return true;
        }
    }

    private static void ReleaseChildren(nint* children, uint count)
    {
        for (uint index = 0; index < count; index++)
            Release(children[index]);
        NativeMemory.Free(children);
    }

    private static TypeHead ReadTypeHead(ReadOnlySpan<byte> source, int offset)
    {
        ReadOnlySpan<byte> remaining = source;
        bool local = false;
        AuthoredMatrixMajor major = AuthoredMatrixMajor.Default;
        while (true)
        {
            remaining = SkipTrivia(remaining);
            int referenceStart = offset + source.Length - remaining.Length;
            string token = ReadIdentifier(ref remaining);
            switch (token)
            {
                case "static":
                case "groupshared":
                    local = true;
                    continue;
                case "row_major":
                    major = AuthoredMatrixMajor.Row;
                    continue;
                case "column_major":
                    major = AuthoredMatrixMajor.Column;
                    continue;
                case "typedef":
                case "const":
                case "volatile":
                case "uniform":
                case "extern":
                case "precise":
                case "snorm":
                case "unorm":
                    continue;
            }

            bool namespaced = false;
            var arguments = SkipTrivia(remaining);
            while (arguments.StartsWith("::"u8))
            {
                namespaced |= token.Length > 0;
                remaining = SkipTrivia(arguments[2..]);
                token = ReadIdentifier(ref remaining);
                if (token.Length == 0)
                    return new TypeHead(default, local);
                arguments = SkipTrivia(remaining);
            }
            int referenceEnd = offset + source.Length - remaining.Length;
            var shape = namespaced ? new TypeShape(AuthoredUniformKind.Other, major) : ClassifyType(token, arguments, major);
            return token.Length == 0 || token is "bool" or "struct" or "class" || arguments.StartsWith("<"u8)
                ? new TypeHead(shape, local)
                : new TypeHead(shape, local, referenceStart, referenceEnd);
        }
    }

    private static TypeShape ClassifyType(string token, ReadOnlySpan<byte> arguments, AuthoredMatrixMajor major)
    {
        if (token == "bool")
            return new TypeShape(AuthoredUniformKind.Bool, major);
        if (token == "vector")
            return new TypeShape(AuthoredUniformKind.Vector, major);
        if (token == "matrix")
        {
            if (!arguments.StartsWith("<"u8))
                return new TypeShape(AuthoredUniformKind.Matrix, major, 4, 4);
            var dimensions = LiteralMatrixDimensions.Match(Encoding.UTF8.GetString(arguments));
            return dimensions.Success
                ? new TypeShape(AuthoredUniformKind.Matrix, major,
                    dimensions.Groups[1].ValueSpan[0] - '0', dimensions.Groups[2].ValueSpan[0] - '0')
                : new TypeShape(AuthoredUniformKind.Matrix, major);
        }

        if (token.Length > 3 && token[^3] is >= '1' and <= '4' && token[^2] == 'x' &&
            token[^1] is >= '1' and <= '4' && IsScalarName(token[..^3]))
            return new TypeShape(AuthoredUniformKind.Matrix, major, token[^3] - '0', token[^1] - '0');
        if (token.Length > 1 && token[^1] is >= '1' and <= '4' && IsScalarName(token[..^1]))
            return new TypeShape(AuthoredUniformKind.Vector, major);
        return new TypeShape(AuthoredUniformKind.Other, major, Resource: IsResourceName(token));
    }

    private static bool IsScalarName(string name) => name is "bool" or "int" or "uint" or "dword" or "float" or "half" or
        "double" or "min16float" or "min10float" or "min16int" or "min12int" or "min16uint" or "float16_t" or
        "float32_t" or "float64_t" or "int16_t" or "int32_t" or "int64_t" or "uint16_t" or "uint32_t" or "uint64_t";

    private static bool IsResourceName(string name) => name is "Buffer" or "RWBuffer" or "ConstantBuffer" or
        "StructuredBuffer" or "RWStructuredBuffer" or "AppendStructuredBuffer" or "ConsumeStructuredBuffer" or
        "ByteAddressBuffer" or "RWByteAddressBuffer" or "Texture1D" or "Texture1DArray" or "Texture2D" or
        "Texture2DArray" or "Texture2DMS" or "Texture2DMSArray" or "Texture3D" or "TextureCube" or "TextureCubeArray" or
        "RWTexture1D" or "RWTexture1DArray" or "RWTexture2D" or "RWTexture2DArray" or "RWTexture3D" or
        "SamplerState" or "SamplerComparisonState" or "sampler" or "sampler1D" or "sampler2D" or "sampler3D" or "samplerCUBE";

    private static string ReadIdentifier(ref ReadOnlySpan<byte> text)
    {
        int length = 0;
        while (length < text.Length &&
            (text[length] is >= (byte)'a' and <= (byte)'z' or >= (byte)'A' and <= (byte)'Z' or
                >= (byte)'0' and <= (byte)'9' or (byte)'_' or >= 0x80))
            length++;
        string value = Encoding.UTF8.GetString(text[..length]);
        text = text[length..];
        return value;
    }

    private static ReadOnlySpan<byte> SkipTrivia(ReadOnlySpan<byte> text)
    {
        while (!text.IsEmpty)
        {
            if (text[0] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' or (byte)'\f' or (byte)'\v')
                text = text[1..];
            else if (text.StartsWith("/*"u8))
            {
                int end = text[2..].IndexOf("*/"u8);
                text = end < 0 ? [] : text[(end + 4)..];
            }
            else if (text.StartsWith("//"u8))
            {
                int end = text.IndexOf((byte)'\n');
                text = end < 0 ? [] : text[(end + 1)..];
            }
            else
                break;
        }
        return text;
    }
}
