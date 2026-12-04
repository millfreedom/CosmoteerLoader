using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes generic stacks.
/// </summary>
[DefaultSerializer]
public class GenericStackSerializer : IGenericSerializer, IGenericContentDeserializer
{
	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(Stack<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(TempStack<>);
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

	public bool CanReadContent(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(Stack<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(TempStack<>);
			}
			return true;
		}
		return false;
	}

	public void ReadContent(GenericSerialReader reader, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		MethodInfo pushMethod = type.GetMethod("Push", new Type[1] { parameterType });
		type.InvokeMember("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, null);
		for (int i = a.Length - 1; i >= 0; i--)
		{
			pushMethod.Invoke(obj, new object[1] { a.GetValue(i) });
		}
	}
}
