using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Controls the serialization and deserialization of objects to and from ObjectBits nodes.
/// </summary>
public class ObjectBitsSerializer : BasePathSerializer<ObjectBitsSerializer, OBNode, OBNode, OBNode, IObjectBitsSerializable, IObjectBitsSerializer, IObjectBitsDeserializer, IObjectBitsContentDeserializable, IObjectBitsContentDeserializer, ObjectBitsConstructorAttribute, object, object>
{
	/// <summary>
	/// Creates a new ObjectBitsSerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="registerDefaults">Whether the default custom serializers and deserializers should be automatically registered.</param>
	public ObjectBitsSerializer(bool registerDefaults = true)
		: base(registerDefaults)
	{
	}

	/// <summary>
	/// Creates a new ObjectBitsSerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="baseSerializer">The serializer from which this serializer will inherit registered custom serializers, deserializers, and content deserializers.</param>
	public ObjectBitsSerializer(ObjectBitsSerializer baseSerializer)
		: base(baseSerializer)
	{
	}

	/// <summary>
	/// Returns a string describing the specified source.
	/// </summary>
	protected override string GetSourceName(OBNode source)
	{
		return source.NodeType.ToString();
	}

	/// <summary>
	/// Returns a string describing the specified destination.
	/// </summary>
	protected override string GetDestName(OBNode dest)
	{
		return dest.NodeType.ToString();
	}

	/// <summary>
	/// Returns whether the specified source object has data available at the specified path.
	/// </summary>
	protected override bool SourceHasPath(OBNode source, string path, object? context)
	{
		return source.ExistsAtPath(path);
	}

	/// <summary>
	/// Returns whether the specified source object has any data available at any of the specified paths.
	/// </summary>
	protected override bool SourceHasPaths(OBNode source, List<string> paths, object? context)
	{
		return paths.Any(source.ExistsAtPath);
	}

	/// <summary>
	/// Returns the source object at the path relative to the specified source object.
	/// </summary>
	protected override OBNode GetSourceAtPath(OBNode source, string path, object? context, out object? newContext)
	{
		newContext = context;
		if (source.TryGetAtPath(path, out OBNode ret))
		{
			return ret;
		}
		throw new DeserializeException("Unable to find child node \"" + path + "\".");
	}

	/// <summary>
	/// Returns the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override OBNode GetSourceAtPaths(OBNode source, List<string> paths, object? context, out object? newContext)
	{
		if (paths.Count == 0)
		{
			throw new ArgumentException("Must specify at least one path.");
		}
		if (paths.Count == 1)
		{
			return GetSourceAtPath(source, paths[0], context, out newContext);
		}
		foreach (string path in paths)
		{
			if (source.TryGetAtPath(path, out OBNode ret))
			{
				newContext = context;
				return ret;
			}
		}
		throw new DeserializeException("Unable to find child node \"" + paths[0] + "\" or any of its aliases.");
	}

	/// <summary>
	/// Attempts to get the source object at the path relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPath(OBNode source, string path, [MaybeNullWhen(false)] out OBNode found, object? context, out object? newContext)
	{
		newContext = context;
		return source.TryGetAtPath(path, out found);
	}

	/// <summary>
	/// Attempts to get the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPaths(OBNode source, List<string> paths, [MaybeNullWhen(false)] out OBNode found, object? context, out object? newContext)
	{
		if (paths.Count == 0)
		{
			throw new ArgumentException("Must specify at least one path.");
		}
		if (paths.Count == 1)
		{
			return TryGetSourceAtPath(source, paths[0], out found, context, out newContext);
		}
		foreach (string path in paths)
		{
			if (source.TryGetAtPath(path, out found))
			{
				newContext = context;
				return true;
			}
		}
		found = null;
		newContext = null;
		return false;
	}

	/// <summary>
	/// Creates and returns a new detination object at the specified path relative to the specified destination object.
	/// The specified destination object may be modified while creating the path.
	/// </summary>
	protected override OBNode MakeDestAtPath(ref OBNode dest, string path, object? context, out object? newContext)
	{
		newContext = context;
		return dest.MakeAtPath(path);
	}

	/// <summary>
	/// Returns whether the specified source is "null" and should cause a null value to be deserialized.
	/// </summary>
	protected override bool SourceIsNull(OBNode source)
	{
		return source.NodeType == OBNodeType.Null;
	}

	/// <summary>
	/// Puts "null" in the specified destination, or returns false if the destination doesn't support "null".
	/// </summary>
	protected override bool TryPutNullToDest(ref OBNode dest)
	{
		dest.ChangeToNull();
		return true;
	}

	/// <summary>
	/// Returns a tracking key used to remember objects read from the specified source.
	/// </summary>
	protected override object GetSourceTrackingKey(OBNode source, out bool keyIsLockable)
	{
		keyIsLockable = true;
		return source;
	}

	/// <summary>
	/// Returns a tracking context used to disambiguate multiple tracked objects with the same source but different contexts.
	/// </summary>
	/// <param name="context">The current context. May be modified.</param>
	protected override ITrackingContext? GetSourceTrackingContext(OBNode source, ref object? context)
	{
		return null;
	}

	/// <summary>
	/// Returns a tracking key used to remember objects written to the specified source.
	/// </summary>
	protected override object GetDestTrackingKey(OBNode dest)
	{
		return dest;
	}

	/// <summary>
	/// Writes the specified tracking key to the specified destination.
	/// </summary>
	protected override void PutTrackingKeyToDest(ref OBNode dest, object trackingKey)
	{
		dest.ChangeToLink((OBNode)trackingKey);
	}

	/// <summary>
	/// Returns an object that will be reported as the current deserialization source location.
	/// </summary>
	protected override object GetGenericSourceKey(OBNode source)
	{
		return source;
	}

	/// <summary>
	/// Returns an object that will be reported as the current serialization destination location.
	/// </summary>
	protected override object GetGenericDestKey(OBNode dest)
	{
		return dest;
	}

	/// <summary>
	/// Returns a symlink that refers to the specified destination and will remain working even if the destination object itself is recreated.
	/// </summary>
	protected override OBNode GetSymlinkForDest(OBNode dest)
	{
		return dest;
	}

	/// <summary>
	/// Returns the destination object that corresponds with the specified destination symlink.
	/// </summary>
	protected override OBNode GetDestFromSymlink(OBNode symlink)
	{
		return symlink;
	}

	/// <summary>
	/// If the specified source object is a reference to another source, returns the final non-reference source object.
	/// Otherwise, returns the passed source object.
	/// </summary>
	protected override void DereferenceSource(OBNode source, object? context, out OBNode newSource, out object? newContext)
	{
		newSource = source.FinalLinkTarget ?? throw new DeserializeException("Unable to dereference source OBNode.");
		newContext = context;
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified source object.
	/// Returns null if object savers for the specified source aren't supported.
	/// </summary>
	protected override IObjectSaver? CreateObjectSaverForSource(OBNode source)
	{
		return null;
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified destination object.
	/// Returns null if object savers for the specified destination aren't supported.
	/// </summary>
	protected override IObjectSaver? CreateObjectSaverForDest(OBNode dest)
	{
		return null;
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override ObjectBitsSerializer CreateNewSerializer(bool registerDefaults)
	{
		return new ObjectBitsSerializer(registerDefaults);
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override ObjectBitsSerializer CreateNewSerializer(ObjectBitsSerializer baseSerializer)
	{
		return new ObjectBitsSerializer(baseSerializer);
	}

	/// <summary>
	/// Returns whether a deserialization constructor can accept the specified parameter type.
	/// </summary>
	protected override bool AllowsConstructorParameterType(Type argType)
	{
		if (!base.AllowsConstructorParameterType(argType) && !(argType == typeof(MemoryStream)))
		{
			return argType == typeof(BinaryReader);
		}
		return true;
	}

	/// <summary>
	/// Returns an object that should be passed to a deserialization constructor's argument of a particular type.
	/// </summary>
	protected override bool TryGetConstructorArgument(Type argType, OBNode source, ProgressTracker? pt, MemberInfo? member, out object? arg)
	{
		if (argType == typeof(MemoryStream))
		{
			arg = new MemoryStream(source.Data);
			return true;
		}
		if (argType == typeof(BinaryReader))
		{
			arg = new BinaryReader(new MemoryStream(source.Data));
			return true;
		}
		return base.TryGetConstructorArgument(argType, source, pt, member, out arg);
	}
}
