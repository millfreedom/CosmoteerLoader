using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes generic queues.
/// </summary>
[DefaultSerializer]
public class GenericQueueSerializer : IGenericSerializer, IGenericDeserializer, IGenericContentDeserializer
{
	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(Queue<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(TempQueue<>);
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
			return type.GetGenericTypeDefinition() == typeof(Queue<>);
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		Type enumerableType = typeof(IEnumerable<>).MakeGenericType(parameterType);
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		ConstructorInfo constructor = type.GetConstructor(new Type[1] { enumerableType });
		if (constructor == null)
		{
			throw new Exception("Unable to find constructor for generic Queue.");
		}
		return constructor.Invoke(new object[1] { a });
	}

	public bool CanReadContent(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(Queue<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(TempQueue<>);
			}
			return true;
		}
		return false;
	}

	public void ReadContent(GenericSerialReader reader, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		MethodInfo enqueueMethod = type.GetMethod("Enqueue", new Type[1] { parameterType });
		type.InvokeMember("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, null);
		for (int i = 0; i < a.Length; i++)
		{
			enqueueMethod.Invoke(obj, new object[1] { a.GetValue(i) });
		}
	}
}
