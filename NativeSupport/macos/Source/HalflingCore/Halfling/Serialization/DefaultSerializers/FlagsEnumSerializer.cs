using System;
using System.Collections.Generic;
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
public class FlagsEnumSerializer : IGenericSerializer, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IGenericDeserializer, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		if (type.IsSubclassOf(typeof(Enum)))
		{
			return Attribute.IsDefined(type, typeof(FlagsAttribute));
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
		long eLongVal = Convert.ToInt64(obj);
		List<string> names = new List<string>();
		foreach (object val in Enum.GetValues(type))
		{
			long longVal = Convert.ToInt64(val);
			if (longVal != 0L && (eLongVal & longVal) == longVal)
			{
				names.Add(Enum.GetName(type, val));
			}
		}
		if (names.Count != 1)
		{
			s.Write(node, names, WriteFlags.None, null, member);
		}
		else
		{
			s.Write(node, names[0], WriteFlags.None, null, member);
		}
	}

	public bool CanRead(Type type)
	{
		if (type.IsSubclassOf(typeof(Enum)))
		{
			return Attribute.IsDefined(type, typeof(FlagsAttribute));
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		return Enum.ToObject(type, reader.Read(Enum.GetUnderlyingType(type), ReadFlags.None, null, member));
	}

	public object? Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode)
		{
			string name = s.Read<string>(node, ReadFlags.None, null, member);
			return Enum.Parse(type, name);
		}
		string[] names = s.Read<string[]>(node, ReadFlags.None, null, member);
		long eLongVal = 0L;
		string[] array = names;
		foreach (string name2 in array)
		{
			object val = Enum.Parse(type, name2);
			long longVal = Convert.ToInt64(val);
			eLongVal |= longVal;
		}
		return Enum.ToObject(type, eLongVal);
	}
}
