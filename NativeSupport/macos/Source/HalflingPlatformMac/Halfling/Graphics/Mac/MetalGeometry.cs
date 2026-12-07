using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Halfling.Geometry;
using Halfling.Platforms.Mac;

namespace Halfling.Graphics.Mac;

internal sealed class MetalPrimitiveLayout
{
    // MTLVertexFormat values are shared by Metal.NET and the Objective-C bindings.
    internal enum VertexFormat
    {
        UChar2 = 1,
        UChar4 = 3,
        Char2 = 4,
        Char4 = 6,
        UShort2 = 13,
        UShort4 = 15,
        Short2 = 16,
        Short4 = 18,
        Half2 = 25,
        Half4 = 27,
        Float = 28,
        Float2 = 29,
        Float3 = 30,
        Float4 = 31,
        Int = 32,
        Int2 = 33,
        Int3 = 34,
        Int4 = 35,
        UInt = 36,
        UInt2 = 37,
        UInt3 = 38,
        UInt4 = 39,
        UChar4NormalizedBgra = 42,
        UChar = 45,
        Char = 46,
        UShort = 49,
        Short = 50,
        Half = 53,
    }

    private static readonly Dictionary<Type, VertexFormat> VertexFormats = new()
    {
        [typeof(float)] = VertexFormat.Float,
        [typeof(Vector2)] = VertexFormat.Float2,
        [typeof(System.Numerics.Vector2)] = VertexFormat.Float2,
        [typeof(TVector2<float>)] = VertexFormat.Float2,
        [typeof(Vector3)] = VertexFormat.Float3,
        [typeof(System.Numerics.Vector3)] = VertexFormat.Float3,
        [typeof(TVector3<float>)] = VertexFormat.Float3,
        [typeof(Vector4)] = VertexFormat.Float4,
        [typeof(System.Numerics.Vector4)] = VertexFormat.Float4,
        [typeof(TVector4<float>)] = VertexFormat.Float4,
        [typeof(Color)] = VertexFormat.Float4,
        [typeof(Half)] = VertexFormat.Half,
        [typeof(TVector2<Half>)] = VertexFormat.Half2,
        [typeof(TVector4<Half>)] = VertexFormat.Half4,
        [typeof(int)] = VertexFormat.Int,
        [typeof(IntVector2)] = VertexFormat.Int2,
        [typeof(TVector2<int>)] = VertexFormat.Int2,
        [typeof(IntVector3)] = VertexFormat.Int3,
        [typeof(TVector3<int>)] = VertexFormat.Int3,
        [typeof(IntVector4)] = VertexFormat.Int4,
        [typeof(TVector4<int>)] = VertexFormat.Int4,
        [typeof(uint)] = VertexFormat.UInt,
        [typeof(TVector2<uint>)] = VertexFormat.UInt2,
        [typeof(TVector3<uint>)] = VertexFormat.UInt3,
        [typeof(TVector4<uint>)] = VertexFormat.UInt4,
        [typeof(short)] = VertexFormat.Short,
        [typeof(TVector2<short>)] = VertexFormat.Short2,
        [typeof(TVector4<short>)] = VertexFormat.Short4,
        [typeof(ushort)] = VertexFormat.UShort,
        [typeof(TVector2<ushort>)] = VertexFormat.UShort2,
        [typeof(TVector4<ushort>)] = VertexFormat.UShort4,
        [typeof(sbyte)] = VertexFormat.Char,
        [typeof(TVector2<sbyte>)] = VertexFormat.Char2,
        [typeof(TVector4<sbyte>)] = VertexFormat.Char4,
        [typeof(byte)] = VertexFormat.UChar,
        [typeof(TVector2<byte>)] = VertexFormat.UChar2,
        [typeof(TVector4<byte>)] = VertexFormat.UChar4,
        [typeof(IntColor)] = VertexFormat.UChar4NormalizedBgra,
    };

    internal readonly record struct Attribute(string Semantic, int Offset, VertexFormat Format);

    internal static class For<T> where T : unmanaged
    {
        internal static readonly MetalPrimitiveLayout Value = new(typeof(T), Unsafe.SizeOf<T>());
    }

    internal int PrimitiveBytes { get; }
    internal int VertexBytes { get; }
    internal int VerticesPerPrimitive { get; }
    internal int VerticesPerElement { get; }
    internal nint Topology { get; }
    internal ushort[] Indices { get; }
    internal bool IndicesAreSequential { get; }
    internal int LastIndexedVertex { get; }
    internal Attribute[] Attributes { get; }
    private ushort[] _threeCornerIndices;

    private MetalPrimitiveLayout(Type type, int primitiveBytes)
    {
        var primitive = type.GetCustomAttribute<CustomPrimitiveAttribute>() ??
            throw new InvalidOperationException($"Primitive '{type}' needs a CustomPrimitive attribute.");
        PrimitiveBytes = primitiveBytes;
        VertexBytes = Marshal.SizeOf(primitive.VertexType);
        if (PrimitiveBytes % VertexBytes != 0)
            throw new InvalidOperationException($"Primitive '{type}' does not contain whole vertices.");
        VerticesPerPrimitive = PrimitiveBytes / VertexBytes;
        var (topology, verticesPerElement) = primitive.UnderlyingType switch
        {
            UnderlyingPrimitiveType.Points => (0, 1),
            UnderlyingPrimitiveType.Lines => (1, 2),
            UnderlyingPrimitiveType.Triangles => (3, 3),
            _ => throw new ArgumentOutOfRangeException(nameof(primitive.UnderlyingType)),
        };
        Topology = topology;
        VerticesPerElement = verticesPerElement;
        Indices = primitive.IndexPattern;
        if (Indices.Length != primitive.UnderlyingCount * verticesPerElement || Indices.Length == 0)
            throw new InvalidOperationException($"Primitive '{type}' has an invalid index count.");
        bool sequential = Indices.Length == VerticesPerPrimitive;
        int lastIndexedVertex = 0;
        for (int i = 0; i < Indices.Length; i++)
        {
            if (Indices[i] >= VerticesPerPrimitive)
                throw new InvalidOperationException($"Primitive '{type}' references a vertex outside its layout.");
            sequential &= Indices[i] == i;
            lastIndexedVertex = Math.Max(lastIndexedVertex, Indices[i]);
        }
        IndicesAreSequential = sequential;
        LastIndexedVertex = lastIndexedVertex;

        var attributes = new List<Attribute>();
        foreach (var field in primitive.VertexType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            var vertexField = field.GetCustomAttribute<VertexFieldAttribute>();
            if (vertexField == null)
                continue;
            string name = vertexField.Semantic switch
            {
                Semantic.Position => "POSITION",
                Semantic.Normal => "NORMAL",
                Semantic.TextureCoordinate => "TEXCOORD",
                Semantic.Tangent => "TANGENT",
                Semantic.PositionTransformed => "POSITIONT",
                Semantic.Color => "COLOR",
                Semantic.Fog => "FOG",
                _ => throw new ArgumentOutOfRangeException(nameof(vertexField.Semantic)),
            };
            if (!VertexFormats.TryGetValue(field.FieldType, out VertexFormat format))
                throw new NotSupportedException(
                    $"Vertex field '{primitive.VertexType.FullName}.{field.Name}' has unsupported type '{field.FieldType}'.");
            attributes.Add(new Attribute(name + vertexField.SemanticIndex,
                checked((int)Marshal.OffsetOf(primitive.VertexType, field.Name)), format));
        }
        Attributes = attributes.ToArray();
    }

    internal int GetIndexedVertexCount(int count) => checked((count - 1) * VerticesPerPrimitive + LastIndexedVertex + 1);

    internal ReadOnlySpan<ushort> GetPackedIndices(int packedCorners)
    {
        if (packedCorners == VerticesPerElement)
            return Indices;
        if (packedCorners != 3)
            throw new ArgumentException("Primitive expansion requires a triangle-sized input record.", nameof(packedCorners));

        ushort[] packed = Volatile.Read(ref _threeCornerIndices);
        if (packed != null)
            return packed;

        // Cull shaders fetch three corners for every primitive. Repeat the last corner for points and lines.
        packed = new ushort[checked(Indices.Length / VerticesPerElement * packedCorners)];
        for (int source = 0, destination = 0; source < Indices.Length; source += VerticesPerElement, destination += packedCorners)
        {
            Indices.AsSpan(source, VerticesPerElement).CopyTo(packed.AsSpan(destination));
            packed.AsSpan(destination + VerticesPerElement, packedCorners - VerticesPerElement)
                .Fill(Indices[source + VerticesPerElement - 1]);
        }
        return Interlocked.CompareExchange(ref _threeCornerIndices, packed, null) ?? packed;
    }
}

internal readonly record struct MetalVertexStream(
    MetalPrimitiveLayout Layout, nint Data, nint Buffer, int PrimitiveCount, object Owner = null)
{
    internal int GetByteOffset(int vertex) => checked(vertex * Layout.VertexBytes);

    internal nint GetDataAddress(int vertex) => (Buffer == 0 ? Data : MetalNative.BufferContents(Buffer)) + GetByteOffset(vertex);
}

internal interface IMetalMutableVertexBuffer
{
    void MarkInUse(MetalGraphicsManager graphics);
}

internal sealed unsafe class MetalGraphicsArray<T> : GraphicsArray<T>, IMetalMutableVertexBuffer where T : unmanaged
{
    static MetalGraphicsArray() => MacPlatform.PrepareGraphicsArray?.Invoke(typeof(T));

    private readonly MetalGraphicsManager _graphics;
    private T[] _data;
    private nint _buffer;
    private MetalGraphicsManager.ResourceUse _use;
    private nint _spareBuffer;
    private MetalGraphicsManager.ResourceUse _spareUse;
    private int _size;
    private bool _dirty;
    private bool _disposed;
    private string _debugName;

    internal MetalGraphicsArray(MetalGraphicsManager graphics, int size, T[] initial, PerformanceMode performanceMode)
        : base(performanceMode)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(size);
        _graphics = graphics;
        _size = size;
        if (PerformanceMode == PerformanceMode.Immutable)
        {
            if (initial == null)
                throw new ArgumentException("Immutable graphics arrays require initial data.", nameof(initial));
            if (initial.Length != 0)
                _buffer = Upload(initial);
        }
        else
        {
            _data = GC.AllocateArray<T>(size, pinned: true);
            initial?.CopyTo(_data, 0);
            _dirty = size != 0;
        }
        try
        {
            graphics.TrackResource(this);
        }
        catch
        {
            Dispose(disposing: true);
            throw;
        }
    }

    ~MetalGraphicsArray() => Dispose(disposing: false);
    public override int Size => _size;

    public override string DebugName
    {
        get => _debugName;
        set
        {
            if (_buffer != 0)
                MetalNative.SetBufferLabel(_buffer, value);
            if (_spareBuffer != 0)
                MetalNative.SetBufferLabel(_spareBuffer, value);
            _debugName = value;
        }
    }

    public override T this[int index]
    {
        get => GetRef(index, readOnly: true);
        set => GetRef(index) = value;
    }

    public override ref T GetRef(int index, bool readOnly = false)
    {
        RequireMutable();
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, (uint)_size, nameof(index));
        _dirty |= !readOnly;
        return ref _data[index];
    }

    public override T* GetUnsafeTempPointer(bool readOnly)
    {
        RequireMutable();
        _dirty |= !readOnly && _size != 0;
        return (T*)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_data));
    }

    public override void Resize(int size, bool keepData = true)
    {
        RequireMutable();
        ArgumentOutOfRangeException.ThrowIfNegative(size);
        if (size == _size && keepData)
            return;
        var replacement = GC.AllocateArray<T>(size, pinned: true);
        if (keepData)
            Array.Copy(_data, replacement, Math.Min(_size, size));
        _data = replacement;
        _size = size;
        _dirty = size != 0;
        ReleaseBuffers();
    }

    public override void UploadHint()
    {
        lock (_graphics.ContextLock)
        {
            RequireMutable();
            UploadPendingData();
        }
    }

    internal MetalVertexStream GetStream(MetalGraphicsManager graphics, int count)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (graphics != _graphics)
            throw new ArgumentException("The graphics array belongs to another graphics manager.");
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0) return new MetalVertexStream(null, 0, 0, _size);
        var layout = MetalPrimitiveLayout.For<T>.Value;
        UploadPendingData();
        return new MetalVertexStream(layout, 0, _buffer, _size, this);
    }

    void IMetalMutableVertexBuffer.MarkInUse(MetalGraphicsManager graphics)
    {
        if (_data != null)
            _use = graphics.TrackResourceUse();
    }

    private void UploadPendingData()
    {
        if (!_dirty)
            return;

        if (_buffer != 0 && _use?.Completed != false)
        {
            WriteSnapshot(_buffer);
        }
        else if (_spareBuffer != 0 && _spareUse?.Completed != false)
        {
            WriteSnapshot(_spareBuffer);
            (_buffer, _spareBuffer) = (_spareBuffer, _buffer);
            _spareUse = _use;
        }
        else
        {
            nint replacement = Upload(_data);
            // Keep one spare. An in-flight command still retains any older snapshot on its own.
            MetalNative.Release(_spareBuffer);
            _spareBuffer = _buffer;
            _spareUse = _use;
            _buffer = replacement;
        }
        _use = null;
        _dirty = false;
    }

    private void WriteSnapshot(nint buffer)
    {
        nint destination = MetalNative.Require(MetalNative.BufferContents(buffer), "map vertex data");
        int bytes = checked(_data.Length * sizeof(T));
        fixed (T* source = _data)
            Buffer.MemoryCopy(source, (void*)destination, bytes, bytes);
    }

    private void ReleaseBuffers()
    {
        MetalNative.Release(_buffer);
        MetalNative.Release(_spareBuffer);
        _buffer = _spareBuffer = 0;
        _use = _spareUse = null;
    }

    private nint Upload(T[] data)
    {
        fixed (T* pointer = data)
        {
            int length = checked(data.Length * sizeof(T));
            nint buffer = MetalNative.Require(PerformanceMode == PerformanceMode.Immutable
                ? MetalNative.MakeImmutableBuffer(_graphics.Device, (nint)pointer, length)
                : MetalNative.MakeSharedBuffer(_graphics.Device, (nint)pointer, length), "allocate vertex data");
            if (_debugName == null)
                return buffer;
            try
            {
                MetalNative.SetBufferLabel(buffer, _debugName);
                return buffer;
            }
            catch
            {
                MetalNative.Release(buffer);
                throw;
            }
        }
    }

    private void RequireMutable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (PerformanceMode == PerformanceMode.Immutable)
            throw new InvalidOperationException("Cannot access the data of immutable graphics arrays.");
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;
        _disposed = true;
        ReleaseBuffers();
        _data = null;
        base.Dispose(disposing);
        if (disposing)
            GC.SuppressFinalize(this);
    }
}
