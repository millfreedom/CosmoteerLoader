using System.Collections.Generic;
using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Controls the serialization and deserialization of objects to and from binary data sources.
/// </summary>
public class BinarySerializer : BaseSerializer<BinarySerializer, BinaryReader, BinaryWriter, BinaryWriter, IBinarySerializable, IBinarySerializer, IBinaryDeserializer, IBinaryContentDeserializable, IBinaryContentDeserializer, BinaryConstructorAttribute, object, object>
{
	/// <summary>
	/// Creates a new BinarySerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="registerDefaults">Whether the default custom serializers and deserializers should be automatically registered.</param>
	public BinarySerializer(bool registerDefaults = true)
		: base(registerDefaults)
	{
	}

	/// <summary>
	/// Creates a new BinarySerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="baseSerializer">The serializer from which this serializer will inherit registered custom serializers, deserializers, and content deserializers.</param>
	public BinarySerializer(BinarySerializer baseSerializer)
		: base(baseSerializer)
	{
	}

	/// <summary>
	/// Returns a string describing the specified source.
	/// </summary>
	protected override string GetSourceName(BinaryReader source)
	{
		return $"POSITION: {source.BaseStream.Position}";
	}

	/// <summary>
	/// Returns a string describing the specified destination.
	/// </summary>
	protected override string GetDestName(BinaryWriter dest)
	{
		return $"POSITION: {dest.BaseStream.Position}";
	}

	/// <summary>
	/// Returns whether the specified source object has data available at the specified path.
	/// </summary>
	protected override bool SourceHasPath(BinaryReader source, string path, object? context)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified source object has any data available at any of the specified paths.
	/// </summary>
	protected override bool SourceHasPaths(BinaryReader source, List<string> paths, object? context)
	{
		return true;
	}

	/// <summary>
	/// Returns the source object at the path relative to the specified source object.
	/// </summary>
	protected override BinaryReader GetSourceAtPath(BinaryReader source, string path, object? context, out object? newContext)
	{
		newContext = context;
		return source;
	}

	/// <summary>
	/// Returns the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override BinaryReader GetSourceAtPaths(BinaryReader source, List<string> paths, object? context, out object? newContext)
	{
		newContext = context;
		return source;
	}

	/// <summary>
	/// Attempts to get the source object at the path relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPath(BinaryReader source, string path, out BinaryReader found, object? context, out object? newContext)
	{
		found = source;
		newContext = context;
		return true;
	}

	/// <summary>
	/// Attempts to get the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPaths(BinaryReader source, List<string> paths, out BinaryReader found, object? context, out object? newContext)
	{
		found = source;
		newContext = context;
		return true;
	}

	/// <summary>
	/// Creates and returns a new detination object at the specified path relative to the specified destination object.
	/// The specified destination object may be modified while creating the path.
	/// </summary>
	protected override BinaryWriter MakeDestAtPath(ref BinaryWriter dest, string path, object? context, out object? newContext)
	{
		newContext = context;
		return dest;
	}

	/// <summary>
	/// Returns whether the specified source is "null" and should cause a null value to be deserialized.
	/// </summary>
	protected override bool SourceIsNull(BinaryReader source)
	{
		return false;
	}

	/// <summary>
	/// Puts "null" in the specified destination, or returns false if the destination doesn't support "null".
	/// </summary>
	protected override bool TryPutNullToDest(ref BinaryWriter dest)
	{
		return false;
	}

	/// <summary>
	/// Returns a tracking key used to remember objects read from the specified source.
	/// </summary>
	protected override object GetSourceTrackingKey(BinaryReader source, out bool keyIsLockable)
	{
		keyIsLockable = false;
		if (source.ReadBoolean())
		{
			return source.ReadInt64();
		}
		return source.BaseStream.Position;
	}

	/// <summary>
	/// Returns a tracking context used to disambiguate multiple tracked objects with the same source but different contexts.
	/// </summary>
	/// <param name="context">The current context. May be modified.</param>
	protected override ITrackingContext? GetSourceTrackingContext(BinaryReader source, ref object? context)
	{
		return null;
	}

	/// <summary>
	/// Returns a tracking key used to remember objects written to the specified source.
	/// </summary>
	protected override object GetDestTrackingKey(BinaryWriter dest)
	{
		dest.Write(value: false);
		return dest.BaseStream.Position;
	}

	/// <summary>
	/// Writes the specified tracking key to the specified destination.
	/// </summary>
	protected override void PutTrackingKeyToDest(ref BinaryWriter dest, object trackingKey)
	{
		dest.Write(value: true);
		dest.Write((long)trackingKey);
	}

	/// <summary>
	/// Returns an object that will be reported as the current deserialization source location.
	/// </summary>
	protected override object GetGenericSourceKey(BinaryReader source)
	{
		return source.BaseStream.Position;
	}

	/// <summary>
	/// Returns an object that will be reported as the current serialization destination location.
	/// </summary>
	protected override object GetGenericDestKey(BinaryWriter dest)
	{
		return dest.BaseStream.Position;
	}

	/// <summary>
	/// Returns a symlink that refers to the specified destination and will remain working even if the destination object itself is recreated.
	/// </summary>
	protected override BinaryWriter GetSymlinkForDest(BinaryWriter dest)
	{
		return dest;
	}

	/// <summary>
	/// Returns the destination object that corresponds with the specified destination symlink.
	/// </summary>
	protected override BinaryWriter GetDestFromSymlink(BinaryWriter symlink)
	{
		return symlink;
	}

	/// <summary>
	/// If the specified source object is a reference to another source, returns the final non-reference source object.
	/// Otherwise, returns the passed source object.
	/// </summary>
	protected override void DereferenceSource(BinaryReader source, object? context, out BinaryReader newSource, out object? newContext)
	{
		newSource = source;
		newContext = context;
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified source object.
	/// Returns null if object savers for the specified source aren't supported.
	/// </summary>
	protected override IObjectSaver? CreateObjectSaverForSource(BinaryReader source)
	{
		return null;
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified destination object.
	/// Returns null if object savers for the specified destination aren't supported.
	/// </summary>
	protected override IObjectSaver? CreateObjectSaverForDest(BinaryWriter dest)
	{
		return null;
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override BinarySerializer CreateNewSerializer(bool registerDefaults)
	{
		return new BinarySerializer(registerDefaults);
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override BinarySerializer CreateNewSerializer(BinarySerializer baseSerializer)
	{
		return new BinarySerializer(baseSerializer);
	}
}
