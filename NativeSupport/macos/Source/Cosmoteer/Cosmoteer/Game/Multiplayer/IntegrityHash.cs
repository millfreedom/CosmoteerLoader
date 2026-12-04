using System;
using System.IO;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// The base class for integrity hashes of the game state.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class IntegrityHash : ReferenceCounted, IEquatable<IntegrityHash>
{
	private readonly MemoryStream _ms = new MemoryStream();

	private readonly BinaryWriter _writer;

	private bool _recordHashes;

	private IntegrityHashValidator? _validator;

	/// <summary>
	/// Gets the physics tick on which this IntegrityHash was computed.
	/// </summary>
	[Serialize]
	public int Tick { get; private set; }

	/// <summary>
	/// Gets the network input tick on which this IntegrityHash was computed.
	/// </summary>
	[Serialize]
	public int InputTick { get; private set; }

	/// <summary>
	/// Gets the phase on which this IntegrityHash was computed.
	/// </summary>
	[Serialize]
	public IntegrityHashPhase Phase { get; private set; }

	/// <summary>
	/// Gets the bucket after which this IntegrityHash was computed.
	/// </summary>
	[Serialize]
	public int Bucket { get; private set; }

	/// <summary>
	/// Gets the compounded hash value.
	/// </summary>
	[Serialize]
	public int Hash { get; private set; } = 17;

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static IntegrityHash()
	{
		ObjectPool<IntegrityHash>.Allocator = () => new IntegrityHash();
	}

	/// <summary>
	/// Protected constructor to enforce recycle pattern.
	/// </summary>
	protected IntegrityHash()
	{
		_writer = new BinaryWriter(_ms);
	}

	/// <summary>
	/// Returns a new IntegrityHash, allocating it if necessary.
	/// </summary>
	public static IntegrityHash Alloc()
	{
		IntegrityHash ret = ObjectPool<IntegrityHash>.Alloc();
		ret._refCount = 1;
		return ret;
	}

	/// <summary>
	/// Returns a new IntegrityHash, allocating it if necessary and initializing its values.
	/// </summary>
	public static IntegrityHash Alloc(int tick, int inputTick, IntegrityHashPhase phase, int bucket, bool recordHashes, IntegrityHashValidator? validator)
	{
		IntegrityHash ret = Alloc();
		ret.Initialize(tick, inputTick, phase, bucket, recordHashes, validator);
		return ret;
	}

	/// <summary>
	/// Reads an IntegrityHash from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private static IntegrityHash ReadFrom(GenericSerialReader reader)
	{
		IntegrityHash ret = Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	/// <summary>
	/// Adds a value hash to this IntegrityHash.
	/// </summary>
	public void AddHash(int hash)
	{
		Hash = Hash * 23 + hash;
		if (_recordHashes)
		{
			_writer.Write(hash);
		}
	}

	/// <summary>
	/// Returns the string representation of this IntegrityHash.
	/// </summary>
	public override string ToString()
	{
		string bucketName = ((Phase == IntegrityHashPhase.FixedUpdate) ? FixedUpdateBuckets.GetBucketName(Bucket) : "");
		return $"{GetType().Name}\n\tTick: {Tick}\n\tInput Tick: {InputTick}\n\tPhase: {Phase}\n\tBucket: {bucketName} ({Bucket})\n\tHash: {Hash}";
	}

	/// <summary>
	/// Returns whether this IntegrityHash is equal to the specified other IntegrityHash.
	/// </summary>
	public bool Equals(IntegrityHash? other)
	{
		if (other == null)
		{
			return false;
		}
		if (this == other)
		{
			return true;
		}
		if (Tick == other.Tick && InputTick == other.InputTick && Phase == other.Phase && Bucket == other.Bucket)
		{
			return Hash == other.Hash;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntegrityHash is equal to the specified other object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is IntegrityHash ih)
		{
			return Equals(ih);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this IntegrityHash.
	/// </summary>
	public override int GetHashCode()
	{
		int hashCode = Tick;
		hashCode = (hashCode * 397) ^ InputTick;
		hashCode = (hashCode * 397) ^ (int)Phase;
		hashCode = (hashCode * 397) ^ Bucket;
		return (hashCode * 397) ^ Hash;
	}

	/// <summary>
	/// Returns the byte array for the hash recording.
	/// </summary>
	public byte[] GetHashRecordingBytes()
	{
		return _ms.ToArray();
	}

	/// <summary>
	/// Initializes the base state of this IntegrityHash.
	/// </summary>
	protected void Initialize(int tick, int inputTick, IntegrityHashPhase phase, int bucket, bool recordHashes, IntegrityHashValidator? validator)
	{
		Tick = tick;
		InputTick = inputTick;
		Phase = phase;
		Bucket = bucket;
		Hash = 0;
		_recordHashes = recordHashes;
		_ms.Position = 0L;
		_ms.SetLength(0L);
		_validator = validator;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Tick = 0;
		InputTick = 0;
		Phase = IntegrityHashPhase.None;
		Bucket = 0;
		Hash = 0;
		_recordHashes = false;
		_ms.Position = 0L;
		_ms.SetLength(0L);
		_validator = null;
	}
}
