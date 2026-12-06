using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Halfling.Graphics.Mac;

// DXC places all external globals in one Uniform block, even across namespaces.
// Split the folded vertex module into the same blocks as the standalone stages.
internal static class MetalSpirvGlobals
{
    internal const string PublicName = "$Globals";
    internal const string GeometryName = "$HalflingGeometryGlobals";
    private const uint Magic = 0x07230203;
    private const int HeaderSize = 5;
    private const uint UniformStorage = 2;
    private const uint BlockDecoration = 2;
    private const uint BindingDecoration = 33;

    private enum Opcode : ushort
    {
        Name = 5,
        MemberName = 6,
        EntryPoint = 15,
        TypeInt = 21,
        TypeStruct = 30,
        TypePointer = 32,
        Constant = 43,
        ConstantNull = 46,
        FunctionCall = 57,
        Variable = 59,
        Load = 61,
        Store = 62,
        CopyMemory = 63,
        CopyMemorySized = 64,
        AccessChain = 65,
        InBoundsAccessChain = 66,
        PtrAccessChain = 67,
        ArrayLength = 68,
        InBoundsPtrAccessChain = 70,
        Decorate = 71,
        MemberDecorate = 72,
        GroupDecorate = 74,
        GroupMemberDecorate = 75,
        CopyObject = 83,
        Select = 169,
        Phi = 245,
        DecorateId = 332,
        DecorateString = 5632,
        MemberDecorateString = 5633,
    }

    private sealed record Instruction(Opcode Code, uint[] Operands)
    {
        internal uint this[int index] => Operands[index];
    }

    private sealed record Module(uint[] Header, List<Instruction> Instructions)
    {
        internal uint AllocateId() => Header[3]++;

        internal static Module Read(byte[] source)
        {
            if (source.Length < HeaderSize * sizeof(uint) || source.Length % sizeof(uint) != 0 ||
                BinaryPrimitives.ReadUInt32LittleEndian(source) != Magic)
                throw Error("invalid shader module header");
            var words = MemoryMarshal.Cast<byte, uint>(source.AsSpan());
            var instructions = new List<Instruction>();
            for (int offset = HeaderSize; offset < words.Length;)
            {
                uint instruction = words[offset];
                int length = (int)(instruction >> 16);
                if (length == 0 || length > words.Length - offset)
                    throw Error("incomplete shader instruction");
                instructions.Add(new Instruction((Opcode)(instruction & ushort.MaxValue), words.Slice(offset + 1, length - 1).ToArray()));
                offset += length;
            }
            return new Module(words[..HeaderSize].ToArray(), instructions);
        }

        internal byte[] Write(List<Instruction> instructions)
        {
            var source = new byte[checked((HeaderSize + instructions.Sum(instruction => instruction.Operands.Length + 1)) * sizeof(uint))];
            var words = MemoryMarshal.Cast<byte, uint>(source.AsSpan());
            Header.AsSpan().CopyTo(words);
            int offset = HeaderSize;
            foreach (var instruction in instructions)
            {
                words[offset++] = checked((uint)(instruction.Operands.Length + 1)) << 16 | (ushort)instruction.Code;
                instruction.Operands.AsSpan().CopyTo(words[offset..]);
                offset += instruction.Operands.Length;
            }
            return source;
        }
    }

    private sealed record Field(string Name, uint Type, IReadOnlyList<uint[]> Decorations);
    private sealed record Block(uint Variable, uint Pointer, uint Structure, Field[] Fields);
    private sealed record Binding(Block Block, string Name, IReadOnlyList<int> FoldedFields);
    private readonly record struct FoldedField(int Ordinal, string OriginalName);

    internal static byte[] Split(byte[] foldedSource, byte[] vertexSource, byte[] geometrySource,
        IReadOnlyDictionary<string, string> geometryAliases)
    {
        var module = Module.Read(foldedSource);
        Block folded = ReadBlock(module);
        if (folded == null)
            return foldedSource;

        Block vertex = ReadBlock(Module.Read(vertexSource));
        Block geometry = ReadBlock(Module.Read(geometrySource));
        var bindings = new List<Binding>(2);
        var fields = new Dictionary<uint, (Binding Binding, uint Index)>();
        var vertexFields = new List<FoldedField>();
        var geometryFields = new List<FoldedField>();
        for (int ordinal = 0; ordinal < folded.Fields.Length; ordinal++)
        {
            string name = folded.Fields[ordinal].Name;
            if (geometryAliases.TryGetValue(name, out string originalName))
                geometryFields.Add(new FoldedField(ordinal, originalName));
            else
                vertexFields.Add(new FoldedField(ordinal, name));
        }
        MatchFields(vertex, PublicName, vertexFields);
        MatchFields(geometry, GeometryName, geometryFields);

        var scalarTypes = module.Instructions.Where(instruction => instruction.Code == Opcode.TypeInt && instruction[1] == 32)
            .Select(instruction => instruction[0]).ToHashSet();
        var constants = module.Instructions.Where(instruction =>
                instruction.Code is Opcode.Constant or Opcode.ConstantNull && scalarTypes.Contains(instruction[0]))
            .ToDictionary(instruction => instruction[1], instruction =>
                (Type: instruction[0], Value: instruction.Code == Opcode.ConstantNull ? 0 : instruction[2]));
        var constantIds = new Dictionary<(uint Type, uint Value), uint>();
        foreach (var (id, constant) in constants)
            constantIds.TryAdd(constant, id);
        var extraConstants = new List<Instruction>();
        var rewritten = new List<Instruction>(module.Instructions.Count);
        int variableOffset = -1;
        uint geometryBinding = checked(module.Instructions.Where(instruction => instruction.Code == Opcode.Decorate && instruction[1] == BindingDecoration)
            .Select(instruction => instruction[2]).DefaultIfEmpty().Max() + 1);
        foreach (var instruction in module.Instructions)
        {
            var op = instruction.Operands;
            if (instruction.Code == Opcode.Name && (op[0] == folded.Variable || op[0] == folded.Structure))
            {
                foreach (var binding in bindings)
                    rewritten.Add(Name(op[0] == folded.Variable ? binding.Block.Variable : binding.Block.Structure,
                        op[0] == folded.Variable ? binding.Name : "type." + binding.Name));
            }
            else if (instruction.Code == Opcode.MemberName && op[0] == folded.Structure)
            {
                if (fields.TryGetValue(op[1], out var target))
                    rewritten.Add(MemberName(target.Binding.Block.Structure, target.Index, target.Binding.Block.Fields[target.Index].Name));
            }
            else if (instruction.Code == Opcode.MemberDecorate && op[0] == folded.Structure)
            {
                // Use the standalone placement, including offsets, strides and matrix packing.
            }
            else if (instruction.Code == Opcode.Decorate && (op[0] == folded.Variable || op[0] == folded.Structure))
            {
                bool variable = op[0] == folded.Variable;
                foreach (var binding in bindings)
                {
                    uint[] operands = (uint[])op.Clone();
                    operands[0] = variable ? binding.Block.Variable : binding.Block.Structure;
                    if (variable && op[1] == BindingDecoration && binding.Name == GeometryName && bindings.Count > 1)
                        operands[2] = geometryBinding;
                    rewritten.Add(new Instruction(Opcode.Decorate, operands));
                    if (!variable && op[1] == BlockDecoration)
                        AddFieldDecorations(rewritten, binding.Block);
                }
            }
            else if (instruction.Code == Opcode.TypeStruct && op[0] == folded.Structure)
            {
                foreach (var binding in bindings)
                    rewritten.Add(new Instruction(Opcode.TypeStruct,
                        [binding.Block.Structure, .. binding.FoldedFields.Select(index => folded.Fields[index].Type)]));
            }
            else if (instruction.Code == Opcode.TypePointer && op[0] == folded.Pointer)
            {
                foreach (var binding in bindings)
                    rewritten.Add(new Instruction(Opcode.TypePointer, [binding.Block.Pointer, UniformStorage, binding.Block.Structure]));
            }
            else if (instruction.Code == Opcode.Variable && op[1] == folded.Variable)
            {
                variableOffset = rewritten.Count;
                foreach (var binding in bindings)
                    rewritten.Add(new Instruction(Opcode.Variable, [binding.Block.Pointer, binding.Block.Variable, UniformStorage]));
            }
            else if (instruction.Code is Opcode.AccessChain or Opcode.InBoundsAccessChain && op[2] == folded.Variable)
            {
                if (op.Length < 4 || !constants.TryGetValue(op[3], out var index) || !fields.TryGetValue(index.Value, out var target))
                    throw Error("a folded uniform access has no standalone field");
                var replacement = (index.Type, target.Index);
                if (!constantIds.TryGetValue(replacement, out uint memberIndex))
                {
                    memberIndex = module.AllocateId();
                    constantIds.Add(replacement, memberIndex);
                    extraConstants.Add(new Instruction(Opcode.Constant, [index.Type, memberIndex, target.Index]));
                }
                uint[] operands = (uint[])op.Clone();
                operands[2] = target.Binding.Block.Variable;
                operands[3] = memberIndex;
                rewritten.Add(new Instruction(instruction.Code, operands));
            }
            else
            {
                RejectUnsupportedUse(instruction, folded);
                rewritten.Add(instruction);
            }
        }
        if (extraConstants.Count != 0)
            rewritten.InsertRange(variableOffset, extraConstants);
        return module.Write(rewritten);

        void MatchFields(Block stage, string name, IReadOnlyList<FoldedField> candidates)
        {
            if (stage == null || candidates.Count == 0)
                return;
            var indices = new int[stage.Fields.Length];
            for (int index = 0; index < indices.Length; index++)
            {
                // Keep each occurrence in declaration order, including duplicate names from separate namespaces.
                string member = stage.Fields[index].Name;
                if (index >= candidates.Count || candidates[index].OriginalName != member)
                    throw Error($"the folded module is missing member {index} ('{member}') from {name}");
                indices[index] = candidates[index].Ordinal;
            }
            var block = bindings.Count == 0 ? folded with { Fields = stage.Fields } :
                new Block(module.AllocateId(), module.AllocateId(), module.AllocateId(), stage.Fields);
            var binding = new Binding(block, name, indices);
            bindings.Add(binding);
            for (uint index = 0; index < indices.Length; index++)
                fields.Add((uint)indices[index], (binding, index));
        }
    }

    private static Block ReadBlock(Module module)
    {
        var name = module.Instructions.FirstOrDefault(instruction => instruction.Code == Opcode.Name && Decode(instruction.Operands.AsSpan(1)) == PublicName);
        if (name == null)
            return null;
        var variable = Require(module, Opcode.Variable, instruction => instruction[1] == name[0] && instruction[2] == UniformStorage);
        var pointer = Require(module, Opcode.TypePointer, instruction => instruction[0] == variable[0] && instruction[1] == UniformStorage);
        var structure = Require(module, Opcode.TypeStruct, instruction => instruction[0] == pointer[2]);
        _ = Require(module, Opcode.Decorate, instruction => instruction[0] == structure[0] && instruction[1] == BlockDecoration);
        var members = module.Instructions.Where(instruction => instruction.Code == Opcode.MemberName && instruction[0] == structure[0])
            .ToDictionary(instruction => instruction[1], instruction => Decode(instruction.Operands.AsSpan(2)));
        var decorations = module.Instructions.Where(instruction => instruction.Code == Opcode.MemberDecorate && instruction[0] == structure[0])
            .ToLookup(instruction => instruction[1], instruction => instruction.Operands[2..]);
        var fields = new Field[structure.Operands.Length - 1];
        for (uint index = 0; index < fields.Length; index++)
        {
            if (!members.TryGetValue(index, out string memberName))
                throw Error("an implicit constant-buffer member has no reflected name");
            fields[index] = new Field(memberName, structure.Operands[index + 1], decorations[index].ToArray());
        }
        return new Block(variable[1], pointer[0], structure[0], fields);
    }

    private static Instruction Require(Module module, Opcode opcode, Func<Instruction, bool> match) =>
        module.Instructions.FirstOrDefault(instruction => instruction.Code == opcode && match(instruction)) ??
            throw Error($"missing {opcode} for the implicit constant buffer");

    private static void AddFieldDecorations(List<Instruction> target, Block block)
    {
        for (uint index = 0; index < block.Fields.Length; index++)
            foreach (uint[] decoration in block.Fields[index].Decorations)
                target.Add(new Instruction(Opcode.MemberDecorate, [block.Structure, index, .. decoration]));
    }

    private static void RejectUnsupportedUse(Instruction instruction, Block block)
    {
        uint[] operands = instruction.Operands;
        bool unsupported = instruction.Code switch
        {
            Opcode.EntryPoint => operands.AsSpan(2 + LiteralWordCount(operands.AsSpan(2))).Contains(block.Variable),
            Opcode.Load or Opcode.ArrayLength or Opcode.PtrAccessChain or Opcode.InBoundsPtrAccessChain or Opcode.CopyObject => operands[2] == block.Variable,
            Opcode.Store or Opcode.CopyMemory or Opcode.CopyMemorySized => operands[0] == block.Variable || operands[1] == block.Variable,
            Opcode.FunctionCall => operands.AsSpan(3).Contains(block.Variable),
            Opcode.Select => operands[3] == block.Variable || operands[4] == block.Variable,
            Opcode.Phi => operands.AsSpan(2).Contains(block.Variable),
            Opcode.DecorateId or Opcode.DecorateString or Opcode.MemberDecorateString => operands[0] == block.Variable || operands[0] == block.Structure,
            Opcode.GroupDecorate or Opcode.GroupMemberDecorate => operands.AsSpan(1).Contains(block.Variable) || operands.AsSpan(1).Contains(block.Structure),
            _ => false,
        };
        if (unsupported)
            throw Error($"unsupported {instruction.Code} use of the implicit constant buffer");
    }

    private static Instruction Name(uint id, string name) => new(Opcode.Name, [id, .. Encode(name)]);
    private static Instruction MemberName(uint id, uint member, string name) => new(Opcode.MemberName, [id, member, .. Encode(name)]);

    private static uint[] Encode(string name)
    {
        var words = new uint[Encoding.UTF8.GetByteCount(name) / sizeof(uint) + 1];
        Encoding.UTF8.GetBytes(name, MemoryMarshal.AsBytes(words.AsSpan()));
        return words;
    }

    private static string Decode(ReadOnlySpan<uint> words)
    {
        var text = MemoryMarshal.AsBytes(words);
        int length = text.IndexOf((byte)0);
        if (length < 0)
            throw Error("unterminated shader string");
        return Encoding.UTF8.GetString(text[..length]);
    }

    private static int LiteralWordCount(ReadOnlySpan<uint> words)
    {
        int end = MemoryMarshal.AsBytes(words).IndexOf((byte)0);
        if (end < 0)
            throw Error("unterminated shader string");
        return end / sizeof(uint) + 1;
    }

    private static InvalidDataException Error(string details) => new($"Cannot split folded HLSL globals: {details}.");
}
