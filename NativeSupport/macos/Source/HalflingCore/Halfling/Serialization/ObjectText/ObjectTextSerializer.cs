using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Controls the serialization and deserialization of objects to and from ObjectText nodes.
/// </summary>
public class ObjectTextSerializer : BasePathSerializer<ObjectTextSerializer, IOTNode, IOTNode, OTSymLink, IObjectTextSerializable, IObjectTextSerializer, IObjectTextDeserializer, IObjectTextContentDeserializable, IObjectTextContentDeserializer, ObjectTextConstructorAttribute, OTContext, OTContext>
{
	/// <summary>
	/// Creates a new ObjectTextSerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="registerDefaults">Whether the default custom serializers and deserializers should be automatically registered.</param>
	public ObjectTextSerializer(bool registerDefaults = true)
		: base(registerDefaults)
	{
	}

	/// <summary>
	/// Creates a new ObjectTextSerializer and automatically registers the default serializers and deserializers
	/// </summary>
	/// <param name="baseSerializer">The serializer from which this serializer will inherit registered custom serializers, deserializers, and content deserializers.</param>
	public ObjectTextSerializer(ObjectTextSerializer baseSerializer)
		: base(baseSerializer)
	{
	}

	/// <summary>
	/// Returns a string describing the specified source.
	/// </summary>
	protected override string GetSourceName(IOTNode source)
	{
		return source.PathAndPosWithFile;
	}

	/// <summary>
	/// Returns a string describing the specified destination.
	/// </summary>
	protected override string GetDestName(IOTNode dest)
	{
		return dest.PathAndPosWithFile;
	}

	/// <summary>
	/// Returns whether the specified source object has data available at the specified path.
	/// </summary>
	protected override bool SourceHasPath(IOTNode source, string path, OTContext? context)
	{
		return source.ExistsAtPath(path, context, dereferenceFinalNode: false);
	}

	/// <summary>
	/// Returns whether the specified source object has any data available at any of the specified paths.
	/// </summary>
	protected override bool SourceHasPaths(IOTNode source, List<string> paths, OTContext? context)
	{
		return paths.Any((string p) => source.ExistsAtPath(p, context, dereferenceFinalNode: false));
	}

	/// <summary>
	/// Returns the source object at the path relative to the specified source object.
	/// </summary>
	protected override IOTNode GetSourceAtPath(IOTNode source, string path, OTContext? context, out OTContext? newContext)
	{
		if (source.TryFindAtPath(path, out IOTNode ret, context, out newContext))
		{
			return ret;
		}
		throw new DeserializeException($"Unable to find node at path \"{path}\" relative to {source.PathAndPosWithFile}.");
	}

	/// <summary>
	/// Returns the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override IOTNode GetSourceAtPaths(IOTNode source, List<string> paths, OTContext? context, out OTContext? newContext)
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
			if (source.TryFindAtPath(path, out IOTNode ret, context, out newContext))
			{
				return ret;
			}
		}
		throw new DeserializeException($"Unable to find node at path \"{paths[0]}\" or any of its aliases relative to {source.PathAndPosWithFile}.");
	}

	/// <summary>
	/// Attempts to get the source object at the path relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPath(IOTNode source, string path, [MaybeNullWhen(false)] out IOTNode found, OTContext? context, out OTContext? newContext)
	{
		return source.TryFindAtPath(path, out found, context, out newContext);
	}

	/// <summary>
	/// Attempts to get the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected override bool TryGetSourceAtPaths(IOTNode source, List<string> paths, [MaybeNullWhen(false)] out IOTNode found, OTContext? context, out OTContext? newContext)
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
			if (source.TryFindAtPath(path, out found, context, out newContext))
			{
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
	protected override IOTNode MakeDestAtPath(ref IOTNode dest, string path, OTContext? context, out OTContext? newContext)
	{
		try
		{
			return OTNode.MakeAtPath(ref dest, path, context, out newContext);
		}
		catch (ThreadAbortException)
		{
			throw;
		}
		catch (SerializeException)
		{
			throw;
		}
		catch (Exception innerException)
		{
			throw new SerializeException($"Serialization to path \"{path}\" relative to node at path {dest.PathAndPosWithFile} failed.", innerException);
		}
	}

	/// <summary>
	/// Returns the current implicit write context, if any.
	/// </summary>
	protected override OTContext? GetImplicitWriteContext(SerialState? state, IOTNode dest)
	{
		return state?.GetOTContext();
	}

	/// <summary>
	/// Sets the current implicit write context, if any.
	/// </summary>
	protected override void SetImplicitWriteContext(SerialState state, IOTNode dest, OTContext? context)
	{
		state.SetOTContext(context);
	}

	/// <summary>
	/// Returns the current implicit read context, if any.
	/// </summary>
	protected override OTContext? GetImplicitReadContext(SerialState? state, IOTNode source)
	{
		return state?.GetOTContext();
	}

	/// <summary>
	/// Sets the current implicit read context, if any.
	/// </summary>
	protected override void SetImplicitReadContext(SerialState state, IOTNode source, OTContext? context)
	{
		state.SetOTContext(context);
	}

	/// <summary>
	/// Returns whether the specified source is "null" and should cause a null value to be deserialized.
	/// </summary>
	protected override bool SourceIsNull(IOTNode source)
	{
		return source is OTVoidNode;
	}

	/// <summary>
	/// Puts "null" in the specified destination, or returns false if the destination doesn't support "null".
	/// </summary>
	protected override bool TryPutNullToDest(ref IOTNode dest)
	{
		dest = OTVoidNode.Replace(dest);
		return true;
	}

	/// <summary>
	/// Returns a tracking key used to remember objects read from the specified source.
	/// </summary>
	protected override object GetSourceTrackingKey(IOTNode source, out bool keyIsLockable)
	{
		keyIsLockable = true;
		return source;
	}

	/// <summary>
	/// Returns a tracking context used to disambiguate multiple tracked objects with the same source but different contexts.
	/// </summary>
	/// <param name="context">The current context. May be modified.</param>
	protected override ITrackingContext? GetSourceTrackingContext(IOTNode source, ref OTContext? context)
	{
		context = ((context != null) ? new OTContext(context) : new OTContext());
		return new OTTrackingContext(context);
	}

	/// <summary>
	/// Returns a tracking key used to remember objects written to the specified source.
	/// </summary>
	protected override object GetDestTrackingKey(IOTNode dest)
	{
		return new OTSymLink(dest);
	}

	/// <summary>
	/// Writes the specified tracking key to the specified destination.
	/// </summary>
	protected override void PutTrackingKeyToDest(ref IOTNode dest, object trackingKey)
	{
		IOTNode trackedNode = ((trackingKey is OTSymLink otsl) ? otsl.GetNode() : ((IOTNode)trackingKey));
		dest = OTReferenceNode.Replace(dest, trackedNode);
	}

	/// <summary>
	/// Returns an object that will be reported as the current deserialization source location.
	/// </summary>
	protected override object GetGenericSourceKey(IOTNode source)
	{
		return source;
	}

	/// <summary>
	/// Returns an object that will be reported as the current serialization destination location.
	/// </summary>
	protected override object GetGenericDestKey(IOTNode dest)
	{
		return new OTSymLink(dest);
	}

	/// <summary>
	/// Returns a symlink that refers to the specified destination and will remain working even if the destination object itself is recreated.
	/// </summary>
	protected override OTSymLink GetSymlinkForDest(IOTNode dest)
	{
		return new OTSymLink(dest);
	}

	/// <summary>
	/// Returns the destination object that corresponds with the specified destination symlink.
	/// </summary>
	protected override IOTNode GetDestFromSymlink(OTSymLink symlink)
	{
		return symlink.GetNode();
	}

	/// <summary>
	/// If the specified source object is a reference to another source, outputs the final non-reference source object.
	/// </summary>
	/// <returns>Whether the source was dereferenced.</returns>
	protected override void DereferenceSource(IOTNode source, OTContext? context, out IOTNode newSource, out OTContext? newContext)
	{
		if (source is OTReferenceNode refNode)
		{
			newSource = refNode.FindFinalTarget(context, out newContext);
			return;
		}
		newSource = source;
		newContext = context;
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified source object.
	/// Returns null if object savers for the specified source aren't supported.
	/// </summary>
	protected override IObjectSaver CreateObjectSaverForSource(IOTNode source)
	{
		return new ObjectTextObjectSaver(source, this);
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified destination object.
	/// Returns null if object savers for the specified destination aren't supported.
	/// </summary>
	protected override IObjectSaver CreateObjectSaverForDest(IOTNode dest)
	{
		return new ObjectTextObjectSaver(dest, this);
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override ObjectTextSerializer CreateNewSerializer(bool registerDefaults)
	{
		return new ObjectTextSerializer(registerDefaults);
	}

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected override ObjectTextSerializer CreateNewSerializer(ObjectTextSerializer baseSerializer)
	{
		return new ObjectTextSerializer(baseSerializer);
	}
}
