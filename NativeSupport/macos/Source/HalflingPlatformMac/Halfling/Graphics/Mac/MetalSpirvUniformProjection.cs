using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Halfling.Graphics.Mac;

internal static class MetalSpirvUniformProjection
{
    private const uint Magic = 0x07230203;
    private const int HeaderSize = 5;
    private const uint UniformStorage = 2;
    private const uint BlockDecoration = 2;
    private const uint RowMajorDecoration = 4;
    private const uint ColumnMajorDecoration = 5;
    private const uint ArrayStrideDecoration = 6;
    private const uint MatrixStrideDecoration = 7;
    private const uint OffsetDecoration = 35;

    private enum Opcode : ushort
    {
        Name = 5,
        MemberName = 6,
        TypeInt = 21,
        TypeFloat = 22,
        TypeVector = 23,
        TypeMatrix = 24,
        TypeArray = 28,
        TypeStruct = 30,
        TypePointer = 32,
        Constant = 43,
        Variable = 59,
        Decorate = 71,
        MemberDecorate = 72,
    }

    internal static Module Read(byte[] spirv) => new(spirv);

    internal static (MetalUniformProjection Projection, IReadOnlyList<int> LogicalMemberOffsets, IReadOnlyList<bool> LoweredMatrixMembers) Match(
        Module logical, Module native, string logicalBufferName, string nativeBufferName) =>
        logical.Match(native, logicalBufferName, nativeBufferName);

    internal sealed class Module
    {
        private readonly record struct Type(Opcode Kind, uint[] Operands);
        private readonly record struct Member(uint Structure, int Index);
        private readonly record struct Layout(uint Type, int Offset, Member? Member);
        private readonly record struct UniformPointer(uint Variable, uint PointerType);

        private readonly Dictionary<uint, Type> _types = new();
        private readonly Dictionary<uint, uint[]> _constants = new();
        private readonly Dictionary<uint, string> _names = new();
        private readonly Dictionary<Member, string> _memberNames = new();
        private readonly Dictionary<(uint Target, uint Decoration), uint> _decorations = new();
        private readonly Dictionary<(Member Target, uint Decoration), uint> _memberDecorations = new();
        private readonly List<UniformPointer> _uniformPointers = new();

        internal Module(byte[] source)
        {
            if (source.Length < HeaderSize * sizeof(uint) || source.Length % sizeof(uint) != 0 ||
                BinaryPrimitives.ReadUInt32LittleEndian(source) != Magic)
                throw Error("invalid shader module header");
            var words = MemoryMarshal.Cast<byte, uint>(source.AsSpan());
            for (int offset = HeaderSize; offset < words.Length;)
            {
                uint instruction = words[offset];
                int length = (int)(instruction >> 16);
                if (length == 0 || length > words.Length - offset)
                    throw Error("incomplete shader instruction");
                ReadInstruction((Opcode)(instruction & ushort.MaxValue), words.Slice(offset + 1, length - 1));
                offset += length;
            }
        }

        private void ReadInstruction(Opcode opcode, ReadOnlySpan<uint> words)
        {
            int minimum = opcode switch
            {
                Opcode.TypeStruct => 1,
                Opcode.Name or Opcode.TypeFloat or Opcode.Decorate => 2,
                Opcode.MemberName or Opcode.TypeInt or Opcode.TypeVector or Opcode.TypeMatrix or Opcode.TypeArray or
                    Opcode.TypePointer or Opcode.Constant or Opcode.Variable or Opcode.MemberDecorate => 3,
                _ => 0,
            };
            if (words.Length < minimum)
                throw Error($"incomplete {opcode} instruction");
            switch (opcode)
            {
                case Opcode.Name:
                    _names[words[0]] = ReadName(words[1..]);
                    break;
                case Opcode.MemberName:
                    _memberNames[new Member(words[0], checked((int)words[1]))] = ReadName(words[2..]);
                    break;
                case Opcode.TypeInt:
                case Opcode.TypeFloat:
                case Opcode.TypeVector:
                case Opcode.TypeMatrix:
                case Opcode.TypeArray:
                case Opcode.TypeStruct:
                case Opcode.TypePointer:
                    _types.Add(words[0], new Type(opcode, words[1..].ToArray()));
                    break;
                case Opcode.Constant:
                    _constants.Add(words[1], words[2..].ToArray());
                    break;
                case Opcode.Variable when words[2] == UniformStorage:
                    _uniformPointers.Add(new UniformPointer(words[1], words[0]));
                    break;
                case Opcode.Decorate when words[1] == BlockDecoration:
                    _decorations.Add((words[0], BlockDecoration), 0);
                    break;
                case Opcode.Decorate when words[1] == ArrayStrideDecoration:
                    if (words.Length < 3)
                        throw Error("missing array stride");
                    _decorations.Add((words[0], ArrayStrideDecoration), words[2]);
                    break;
                case Opcode.MemberDecorate when words[2] is RowMajorDecoration or ColumnMajorDecoration:
                    _memberDecorations.Add((new Member(words[0], checked((int)words[1])), words[2]), 0);
                    break;
                case Opcode.MemberDecorate when words[2] is OffsetDecoration or MatrixStrideDecoration:
                    if (words.Length < 4)
                        throw Error("missing member offset or matrix stride");
                    _memberDecorations.Add((new Member(words[0], checked((int)words[1])), words[2]), words[3]);
                    break;
            }
        }

        internal bool ContainsBuffer(string name) => FindBuffer(name).HasValue;

        private uint? FindBuffer(string name)
        {
            uint? namedVariable = null, namedType = null;
            foreach (var uniform in _uniformPointers)
            {
                var pointer = GetType(uniform.PointerType);
                if (pointer.Kind != Opcode.TypePointer || pointer.Operands[0] != UniformStorage)
                    throw Error("unexpected uniform pointer type");
                uint type = pointer.Operands[1];
                if (!_decorations.ContainsKey((type, BlockDecoration)))
                    continue;

                if (NamesMatch(_names.GetValueOrDefault(uniform.Variable), name))
                    namedVariable = Select(namedVariable, type);
                if (NamesMatch(_names.GetValueOrDefault(type), name))
                    namedType = Select(namedType, type);
            }
            return namedVariable ?? namedType;

            uint Select(uint? previous, uint type)
            {
                if (previous.HasValue && previous.Value != type)
                    throw Error($"buffer name '{name}' is ambiguous");
                return type;
            }
        }

        internal (MetalUniformProjection Projection, IReadOnlyList<int> LogicalMemberOffsets, IReadOnlyList<bool> LoweredMatrixMembers) Match(
            Module native, string logicalName, string nativeName)
        {
            uint logicalType = FindBuffer(logicalName) ?? throw Error($"Direct3D buffer '{logicalName}' was not reflected");
            uint nativeType = native.FindBuffer(nativeName) ?? throw Error($"Metal buffer '{nativeName}' was not reflected");
            var logicalStructure = GetType(logicalType);
            var nativeStructure = native.GetType(nativeType);
            if (logicalStructure.Kind != Opcode.TypeStruct || nativeStructure.Kind != Opcode.TypeStruct)
                throw Error($"'{logicalName}' and '{nativeName}' are not constant buffer structures");

            var ranges = new List<MetalUniformCopyRange>();
            MatchType(native, new Layout(logicalType, 0, null), new Layout(nativeType, 0, null), ranges);
            var projection = MakeProjection(ranges);

            // The recursive match already checked that both structures use the same declaration order.
            // DXC may emit the same leaf name for members declared in different HLSL namespaces.
            var offsets = new int[nativeStructure.Operands.Length];
            var loweredMatrices = new bool[offsets.Length];
            for (int index = 0; index < offsets.Length; index++)
            {
                var member = new Member(logicalType, index);
                offsets[index] = GetMemberValue(member, OffsetDecoration);
                loweredMatrices[index] = IsLoweredMatrix(native, logicalStructure.Operands[index], nativeStructure.Operands[index]);
            }
            return (projection, offsets, loweredMatrices);
        }

        private bool IsLoweredMatrix(Module native, uint logicalId, uint nativeId)
        {
            var logical = GetType(logicalId);
            var physical = native.GetType(nativeId);
            while (logical.Kind == Opcode.TypeArray && physical.Kind == Opcode.TypeArray)
            {
                logical = GetType(logical.Operands[0]);
                physical = native.GetType(physical.Operands[0]);
            }
            return logical.Kind != physical.Kind &&
                logical.Kind is Opcode.TypeArray or Opcode.TypeVector &&
                physical.Kind is Opcode.TypeArray or Opcode.TypeVector;
        }

        private void MatchType(Module native, Layout source, Layout destination, List<MetalUniformCopyRange> ranges)
        {
            var logicalType = GetType(source.Type);
            var nativeType = native.GetType(destination.Type);
            if (logicalType.Kind != nativeType.Kind)
            {
                // DXC can keep a one-row or one-column matrix as strided scalars in the
                // Direct3D layout and lower the same lanes to a packed vector for Metal.
                if (!(logicalType.Kind is Opcode.TypeArray or Opcode.TypeVector &&
                      nativeType.Kind is Opcode.TypeArray or Opcode.TypeVector))
                    throw Error("constant buffer member types differ between Direct3D and Metal");
                MatchScalarSequence(native, source, destination, logicalType, nativeType, ranges);
                return;
            }

            var logical = logicalType.Operands;
            var physical = nativeType.Operands;
            switch (logicalType.Kind)
            {
                case Opcode.TypeStruct:
                    MatchStruct(native, source, destination, logical, physical, ranges);
                    return;
                case Opcode.TypeArray:
                    int length = ReadArrayLength(logical[1]);
                    if (length != native.ReadArrayLength(physical[1]))
                        throw Error("constant buffer array lengths differ between Direct3D and Metal");
                    int logicalStride = GetArrayStride(source.Type);
                    int nativeStride = native.GetArrayStride(destination.Type);
                    for (int index = 0; index < length; index++)
                    {
                        MatchType(native,
                            new Layout(logical[0], checked(source.Offset + index * logicalStride), source.Member),
                            new Layout(physical[0], checked(destination.Offset + index * nativeStride), destination.Member), ranges);
                    }
                    return;
                case Opcode.TypeMatrix:
                    MatchMatrix(native, source, destination, logical, physical, ranges);
                    return;
                case Opcode.TypeVector:
                    if (logical[1] != physical[1] || logical[1] is < 2 or > 4)
                        throw Error("constant buffer vector lengths differ between Direct3D and Metal");
                    int componentBytes = MatchScalar(native, logical[0], physical[0]);
                    ranges.Add(new MetalUniformCopyRange(source.Offset, destination.Offset, checked(componentBytes * (int)logical[1])));
                    return;
                case Opcode.TypeInt:
                case Opcode.TypeFloat:
                    ranges.Add(new MetalUniformCopyRange(source.Offset, destination.Offset,
                        MatchScalar(native, source.Type, destination.Type)));
                    return;
                default:
                    throw Error($"unsupported constant buffer member type {logicalType.Kind}");
            }
        }

        private void MatchScalarSequence(Module native, Layout source, Layout destination, Type logical,
            Type physical, List<MetalUniformCopyRange> ranges)
        {
            int size = MatchScalar(native, logical.Operands[0], physical.Operands[0]);
            int sourceLength = GetSequenceLength(logical);
            int destinationLength = native.GetSequenceLength(physical);
            if (sourceLength != destinationLength || sourceLength is < 2 or > 4)
                throw Error("constant buffer matrix lanes differ between Direct3D and Metal");
            int sourceStride = logical.Kind == Opcode.TypeArray ? GetArrayStride(source.Type) : size;
            int destinationStride = physical.Kind == Opcode.TypeArray ? native.GetArrayStride(destination.Type) : size;
            for (int index = 0; index < sourceLength; index++)
                ranges.Add(new MetalUniformCopyRange(checked(source.Offset + index * sourceStride),
                    checked(destination.Offset + index * destinationStride), size));
        }

        private int GetSequenceLength(Type type) =>
            type.Kind == Opcode.TypeArray ? ReadArrayLength(type.Operands[1]) : checked((int)type.Operands[1]);

        private void MatchStruct(Module native, Layout source, Layout destination, uint[] logicalFields,
            uint[] nativeFields, List<MetalUniformCopyRange> ranges)
        {
            if (logicalFields.Length != nativeFields.Length)
                throw Error("constant buffer structures have different member counts");
            for (int index = 0; index < logicalFields.Length; index++)
            {
                var logicalMember = new Member(source.Type, index);
                var nativeMember = new Member(destination.Type, index);
                if (GetMemberName(logicalMember) != native.GetMemberName(nativeMember))
                    throw Error("constant buffer structures have different member declarations");
                MatchType(native,
                    new Layout(logicalFields[index], checked(source.Offset + GetMemberValue(logicalMember, OffsetDecoration)), logicalMember),
                    new Layout(nativeFields[index], checked(destination.Offset + native.GetMemberValue(nativeMember, OffsetDecoration)), nativeMember),
                    ranges);
            }
        }

        private void MatchMatrix(Module native, Layout source, Layout destination, uint[] logicalMatrix,
            uint[] nativeMatrix, List<MetalUniformCopyRange> ranges)
        {
            var logicalColumn = GetType(logicalMatrix[0]);
            var nativeColumn = native.GetType(nativeMatrix[0]);
            if (logicalColumn.Kind != Opcode.TypeVector || nativeColumn.Kind != Opcode.TypeVector ||
                logicalMatrix[1] != nativeMatrix[1] || logicalColumn.Operands[1] != nativeColumn.Operands[1] ||
                logicalMatrix[1] is < 2 or > 4 || logicalColumn.Operands[1] is < 2 or > 4)
                throw Error("constant buffer matrix shapes differ between Direct3D and Metal");
            if (source.Member is not { } sourceMember || destination.Member is not { } destinationMember)
                throw Error("missing owning matrix member");

            int size = MatchScalar(native, logicalColumn.Operands[0], nativeColumn.Operands[0]);
            int sourceStride = GetMemberValue(sourceMember, MatrixStrideDecoration);
            int destinationStride = native.GetMemberValue(destinationMember, MatrixStrideDecoration);
            if (sourceStride <= 0 || destinationStride <= 0)
                throw Error("invalid matrix stride");
            bool sourceRowMajor = IsRowMajor(sourceMember);
            bool destinationRowMajor = native.IsRowMajor(destinationMember);

            for (int column = 0; column < logicalMatrix[1]; column++)
            {
                for (int row = 0; row < logicalColumn.Operands[1]; row++)
                {
                    int from = MatrixElementOffset(source, sourceStride, sourceRowMajor, size, row, column);
                    int to = MatrixElementOffset(destination, destinationStride, destinationRowMajor, size, row, column);
                    ranges.Add(new MetalUniformCopyRange(from, to, size));
                }
            }
        }

        private static int MatrixElementOffset(Layout layout, int stride, bool rowMajor, int size, int row, int column)
        {
            int major = rowMajor ? row : column;
            int minor = rowMajor ? column : row;
            return checked(layout.Offset + major * stride + minor * size);
        }

        private int MatchScalar(Module native, uint logicalId, uint nativeId)
        {
            var logical = GetType(logicalId);
            var physical = native.GetType(nativeId);
            if (logical.Kind is not (Opcode.TypeInt or Opcode.TypeFloat) || logical.Kind != physical.Kind ||
                !logical.Operands.AsSpan().SequenceEqual(physical.Operands) || logical.Operands[0] is not (8 or 16 or 32 or 64))
                throw Error("constant buffer scalar types differ or have an unsupported component size");
            return (int)logical.Operands[0] / 8;
        }

        private int ReadArrayLength(uint id)
        {
            if (!_constants.TryGetValue(id, out uint[] value) || value.Length == 0 || value[0] is 0 or > int.MaxValue ||
                (value.Length != 1 && (value.Length != 2 || value[1] != 0)))
                throw Error("invalid or unsupported constant buffer array length");
            return (int)value[0];
        }

        private int GetArrayStride(uint type) =>
            _decorations.TryGetValue((type, ArrayStrideDecoration), out uint stride) && stride is > 0 and <= int.MaxValue
                ? (int)stride : throw Error("missing or invalid array stride");

        private Type GetType(uint id) => _types.TryGetValue(id, out var type)
            ? type : throw Error($"missing or unsupported constant buffer type %{id}");

        private string GetMemberName(Member member) => _memberNames.TryGetValue(member, out string name)
            ? name : throw Error($"unnamed member {member.Index} of type %{member.Structure}");

        private int GetMemberValue(Member member, uint decoration) => _memberDecorations.TryGetValue((member, decoration), out uint value)
            ? checked((int)value) : throw Error($"missing layout decoration {decoration} for '{GetMemberName(member)}'");

        private bool IsRowMajor(Member member)
        {
            bool rowMajor = _memberDecorations.ContainsKey((member, RowMajorDecoration));
            if (rowMajor == _memberDecorations.ContainsKey((member, ColumnMajorDecoration)))
                throw Error($"ambiguous matrix packing for '{GetMemberName(member)}'");
            return rowMajor;
        }
    }

    private static MetalUniformProjection MakeProjection(List<MetalUniformCopyRange> ranges)
    {
        // Direct3D packs live fields into trailing alignment padding in some arrays,
        // structures and matrices. Copy member bytes and leave Metal's padding alone.
        int nativeSize = ValidateRanges(ranges.OrderBy(range => range.NativeOffset), useNativeOffset: true);
        ranges.Sort((left, right) => left.LogicalOffset.CompareTo(right.LogicalOffset));
        int logicalSize = checked((ValidateRanges(ranges, useNativeOffset: false) + 15) & ~15);
        if (logicalSize <= checked((nativeSize + 15) & ~15) && ranges.All(range => range.LogicalOffset == range.NativeOffset))
            return new MetalUniformProjection(logicalSize, null);

        var compact = new List<MetalUniformCopyRange>();
        foreach (var range in ranges)
        {
            if (compact.Count > 0)
            {
                var previous = compact[^1];
                if (previous.LogicalOffset + previous.Length == range.LogicalOffset &&
                    previous.NativeOffset + previous.Length == range.NativeOffset)
                {
                    compact[^1] = previous with { Length = checked(previous.Length + range.Length) };
                    continue;
                }
            }
            compact.Add(range);
        }
        return new MetalUniformProjection(logicalSize, compact.ToArray());
    }

    private static int ValidateRanges(IEnumerable<MetalUniformCopyRange> ranges, bool useNativeOffset)
    {
        int end = 0;
        foreach (var range in ranges)
        {
            int start = useNativeOffset ? range.NativeOffset : range.LogicalOffset;
            if (start < end || range.Length <= 0)
                throw Error($"overlapping or invalid {(useNativeOffset ? "Metal" : "Direct3D")} constant buffer ranges");
            end = checked(start + range.Length);
        }
        return end;
    }

    private static bool NamesMatch(string candidate, string name)
    {
        ReadOnlySpan<char> full = candidate.AsSpan();
        return full.SequenceEqual(name) ||
            (full.StartsWith("type.", StringComparison.Ordinal) && full[5..].SequenceEqual(name));
    }

    private static string ReadName(ReadOnlySpan<uint> words)
    {
        var bytes = MemoryMarshal.AsBytes(words);
        int end = bytes.IndexOf((byte)0);
        if (end < 0)
            throw Error("unterminated shader name");
        return Encoding.UTF8.GetString(bytes[..end]);
    }

    private static InvalidDataException Error(string detail) => new($"Could not match Metal constant buffer layout. {detail}.");
}
