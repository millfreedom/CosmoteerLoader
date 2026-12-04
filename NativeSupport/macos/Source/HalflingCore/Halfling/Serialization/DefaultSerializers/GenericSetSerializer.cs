using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes generic sets.
/// </summary>
[DefaultSerializer]
public class GenericSetSerializer : IGenericSerializer, IGenericDeserializer, IGenericContentDeserializer
{
	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(HashSet<>)) && !(type.GetGenericTypeDefinition() == typeof(TempHashSet<>)) && !(type.GetGenericTypeDefinition() == typeof(SortedSet<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(ISet<>);
			}
			return true;
		}
		return false;
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Array a = Array.CreateInstance(type.GetGenericArguments()[0], (int)type.GetProperty("Count").GetValue(obj));
		type.InvokeMember("CopyTo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, new object[2] { a, 0 });
		writer.Write(a, a.GetType(), WriteFlags.None, progressTracker, member);
	}

	public bool CanRead(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(HashSet<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(ISet<>);
			}
			return true;
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (type.GetGenericTypeDefinition() == typeof(ISet<>))
		{
			type = typeof(HashSet<>).MakeGenericType(type.GetGenericArguments());
		}
		Type parameterType = type.GetGenericArguments()[0];
		Type enumerableType = typeof(IEnumerable<>).MakeGenericType(parameterType);
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		ConstructorInfo constructor = type.GetConstructor(new Type[1] { enumerableType });
		if (constructor == null)
		{
			throw new Exception("Unable to find constructor for generic HashSet.");
		}
		return constructor.Invoke(new object[1] { a });
	}

	public bool CanReadContent(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(HashSet<>)) && !(type.GetGenericTypeDefinition() == typeof(TempHashSet<>)) && !(type.GetGenericTypeDefinition() == typeof(SortedSet<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(ISet<>);
			}
			return true;
		}
		return false;
	}

	public void ReadContent(GenericSerialReader reader, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		MethodInfo addMethod = type.GetMethod("Add", new Type[1] { parameterType });
		type.InvokeMember("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, null);
		for (int i = 0; i < a.Length; i++)
		{
			addMethod.Invoke(obj, new object[1] { a.GetValue(i) });
		}
	}
}
