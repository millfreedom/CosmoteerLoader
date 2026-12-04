using System;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Input;

/// <summary>
/// Serializes and deserializes CharFilter delegates.
/// </summary>
[DefaultSerializer]
public class CharFilterSerializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	public bool CanWrite(Type type)
	{
		return type == typeof(CharFilter);
	}

	public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		CharFilter cf = (CharFilter)obj;
		MethodInfo[] methods = typeof(CharFilters).GetMethods(BindingFlags.Static | BindingFlags.Public);
		foreach (MethodInfo mi in methods)
		{
			if (cf.Method == mi)
			{
				s.Write(dest, mi.Name, WriteFlags.None, null, member);
				return;
			}
		}
		throw new SerializeException($"Could not serialize CharFilter \"{cf}\" because it is not a member of CharFilters.");
	}

	public bool CanRead(Type type)
	{
		return type == typeof(CharFilter);
	}

	public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string name = s.Read<string>(source, ReadFlags.None, null, member);
		MethodInfo mi = typeof(CharFilters).GetMethod(name, BindingFlags.Static | BindingFlags.Public);
		if (mi == null)
		{
			throw new DeserializeException("Could not deserialize CharFilter named \"" + name + "\" because that is not a member of CharFilters.");
		}
		return Delegate.CreateDelegate(typeof(CharFilter), mi);
	}
}
