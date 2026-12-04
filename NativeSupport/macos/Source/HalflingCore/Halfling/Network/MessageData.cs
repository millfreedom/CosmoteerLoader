using System;
using System.IO;
using System.Reflection;
using Halfling.IO;
using Halfling.ObjectBits;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;

namespace Halfling.Network;

/// <summary>
/// Contains a pre-allocated MemoryStream and associated BinaryReader and BinaryWriter.
/// </summary>
public class MessageData : ReferenceCounted, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	private readonly MemoryStream _stream;

	private BinaryReader? _reader;

	private BinaryWriter? _writer;

	/// <summary>
	/// Gets the current length of the data.
	/// </summary>
	public int Length => (int)_stream.Length;

	/// <summary>
	/// Static constructor.
	/// </summary>
	static MessageData()
	{
		ObjectPool<MessageData>.Allocator = () => new MessageData();
		ObjectPool<MessageData>.NewBatchCount = 32;
	}

	/// <summary>
	/// Private constructor to enfore recycle pattern.
	/// </summary>
	private MessageData()
	{
		_stream = new MemoryStream();
	}

	/// <summary>
	/// Returns the MemoryStream containing the message data.
	/// </summary>
	/// <param name="resetPosition">If true, the stream's position will be reset to 0.</param>
	public MemoryStream GetStream(bool resetPosition = true)
	{
		if (resetPosition)
		{
			_stream.Position = 0L;
		}
		return _stream;
	}

	/// <summary>
	/// Returns the BinaryReader used to read values from the message data.
	/// </summary>
	/// <param name="resetPosition">If true, the base stream's position will be reset to 0.</param>
	public BinaryReader GetReader(bool resetPosition = true)
	{
		if (resetPosition)
		{
			_stream.Position = 0L;
		}
		if (_reader == null)
		{
			_reader = new BinaryReader(_stream);
		}
		return _reader;
	}

	/// <summary>
	/// Returns the BinaryWriter used to write values to the message data.
	/// </summary>
	/// <param name="resetPosition">If true, the base stream's position will be reset to 0.</param>
	public BinaryWriter GetWriter(bool resetPosition = true)
	{
		if (resetPosition)
		{
			_stream.Position = 0L;
		}
		if (_writer == null)
		{
			_writer = new BinaryWriter(_stream);
		}
		return _writer;
	}

	/// <summary>
	/// Returns the data as an array of bytes.
	/// </summary>
	public byte[] ToBytes()
	{
		byte[] dest = new byte[_stream.Length];
		Array.Copy(_stream.GetBuffer(), dest, _stream.Length);
		return dest;
	}

	/// <summary>
	/// Converts the bytes of this MessageData object to a string.
	/// </summary>
	public override string ToString()
	{
		int l = Length;
		byte[] buf = _stream.GetBuffer();
		char[] chars = new char[l];
		for (int i = 0; i < l; i++)
		{
			chars[i] = (char)buf[i];
		}
		return new string(chars);
	}

	/// <summary>
	/// Writes the contents and optionally the length of this MessageData to the specified BinaryWriter.
	/// </summary>
	public void WriteTo(BinaryWriter writer, bool writeLength)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		int length = (int)_stream.Length;
		if (writeLength)
		{
			writer.WriteVariableLength((uint)length);
		}
		writer.Write(_stream.GetBuffer(), 0, length);
	}

	/// <summary>
	/// Writes this MessageData to the specified BinaryWriter.
	/// </summary>
	void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer, writeLength: true);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		WriteTo(writer, writeLength: false);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		int bytes = (int)source.ReadVariableLengthUInt32();
		_stream.SetLength(bytes);
		_stream.Position = 0L;
		source.Read(_stream.GetBuffer(), 0, bytes);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		_stream.SetLength(source.Data.Length);
		_stream.Position = 0L;
		Array.Copy(source.Data, _stream.GetBuffer(), source.Data.Length);
	}

	/// <summary>
	/// Returns an existing recycled MessageData object, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(int minCapacity = 0)
	{
		MessageData md = ObjectPool<MessageData>.Alloc();
		md._refCount = 1;
		md._stream.Capacity = Mathx.Max(md._stream.Capacity, minCapacity);
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object containing the specified bytes, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(byte[] bytes)
	{
		MessageData md = Alloc(bytes.Length);
		md._stream.Write(bytes, 0, bytes.Length);
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object containing the specified bytes, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(byte[] bytes, int offset, int length)
	{
		MessageData md = Alloc(length);
		md._stream.Write(bytes, offset, length);
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object containing the specified bytes, or creates a new one if there are none available.
	/// </summary>
	public unsafe static MessageData Alloc(byte* bytes, int length)
	{
		MessageData md = Alloc(length);
		md._stream.Write(new Span<byte>(bytes, length));
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object with bytes copied from the specified MessageData object, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(MessageData copyFrom)
	{
		MessageData md = Alloc(copyFrom.Length);
		md._stream.Write(copyFrom._stream.GetBuffer(), 0, (int)copyFrom._stream.Length);
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object with bytes copied from the specified MessageData object, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(MessageData copyFrom, int offset, int length)
	{
		MessageData md = Alloc(length);
		md._stream.Write(copyFrom._stream.GetBuffer(), offset, length);
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object with bytes read from the specified stream, or creates a new one if there are none available.
	/// </summary>
	public static MessageData Alloc(Stream stream, int bytes)
	{
		MessageData md = Alloc(bytes);
		md._stream.SetLength(bytes);
		int read = stream.Read(md._stream.GetBuffer(), 0, bytes);
		if (read != bytes)
		{
			throw new EndOfStreamException($"Expected to read {bytes} bytes but actually read {read} bytes.");
		}
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object with bytes read from the specified BinaryReader, or creates a new one if there is none available.
	/// </summary>
	public static MessageData Alloc(BinaryReader reader, int bytes)
	{
		MessageData md = Alloc(bytes);
		md._stream.SetLength(bytes);
		int read = reader.Read(md._stream.GetBuffer(), 0, bytes);
		if (read != bytes)
		{
			throw new EndOfStreamException($"Expected to read {bytes} bytes but actually read {read} bytes.");
		}
		md._stream.Position = 0L;
		return md;
	}

	/// <summary>
	/// Returns an existing recycled MessageData object with length and bytes read from the specified BinaryReader, or creates a new one if there is none available.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	public static MessageData Alloc(BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		int bytes = (int)reader.ReadVariableLengthUInt32();
		return Alloc(reader, bytes);
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		_stream.Position = 0L;
		_stream.SetLength(0L);
		ObjectPool<MessageData>.Recycle(this);
	}
}
