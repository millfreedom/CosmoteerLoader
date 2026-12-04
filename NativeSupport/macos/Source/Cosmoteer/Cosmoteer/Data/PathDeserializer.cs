using System;
using System.Reflection;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Data;

/// <summary>
/// Deserializes FilePath and AbsolutePath objects.
/// </summary>
internal class PathDeserializer : IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// Returns whether this object can read an object of the specified type.
	/// </summary>
	public bool CanRead(Type type)
	{
		if (!(type == typeof(FilePath)))
		{
			return type == typeof(AbsolutePath);
		}
		return true;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified ObjectBits node.
	/// </summary>
	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		FilePath ret = (FilePath)s.Read(source, type, ReadFlags.SkipCustomDeserializer, progressTracker, member);
		DataCleaner.MarkFileUsed(ret);
		return ret;
	}
}
