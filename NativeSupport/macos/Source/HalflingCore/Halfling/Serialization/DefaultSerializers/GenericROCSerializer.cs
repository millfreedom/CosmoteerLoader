using System;
using System.Collections.ObjectModel;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes generic read-only collections.
/// </summary>
[DefaultSerializer]
public class GenericROCSerializer : IGenericSerializer, IGenericDeserializer
{
	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(ReadOnlyCollection<>);
		}
		return false;
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		Array a = Array.CreateInstance(parameterType, (int)type.InvokeMember("Count", BindingFlags.Instance | BindingFlags.Public | BindingFlags.GetProperty, null, obj, new object[0]));
		type.InvokeMember("CopyTo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, new object[2] { a, 0 });
		writer.Write(a, type, WriteFlags.None, progressTracker, member);
	}

	public bool CanRead(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(ReadOnlyCollection<>);
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type parameterType = type.GetGenericArguments()[0];
		MethodInfo mi = typeof(Array).GetMethod("AsReadOnly", BindingFlags.Static | BindingFlags.Public).MakeGenericMethod(parameterType);
		Array a = (Array)reader.Read(parameterType.MakeArrayType(), ReadFlags.None, progressTracker, member);
		return mi.Invoke(null, new object[1] { a });
	}
}
