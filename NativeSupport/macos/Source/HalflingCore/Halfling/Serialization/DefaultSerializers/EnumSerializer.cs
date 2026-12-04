using System;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization.Base;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes enumerations.
/// </summary>
[DefaultSerializer]
public class EnumSerializer : IGenericSerializer, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IGenericDeserializer, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		if (type.IsSubclassOf(typeof(Enum)))
		{
			return !Attribute.IsDefined(type, typeof(FlagsAttribute));
		}
		return false;
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		object underlying = Convert.ChangeType(obj, Enum.GetUnderlyingType(type));
		writer.Write(underlying, WriteFlags.None, null, member);
	}

	public void Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Enum e = (Enum)obj;
		OTFieldNode.Replace(node, e.ToString());
	}

	public bool CanRead(Type type)
	{
		if (type.IsSubclassOf(typeof(Enum)))
		{
			return !Attribute.IsDefined(type, typeof(FlagsAttribute));
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return Enum.ToObject(type, reader.Read(Enum.GetUnderlyingType(type), ReadFlags.None, null, member));
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return Enum.Parse(type, (string)s.Read(node, typeof(string), ReadFlags.None, null, member));
	}
}
