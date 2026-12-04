using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Collections;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes generic dictionaries.
/// </summary>
[DefaultSerializer]
public class GenericDictionarySerializer : IGenericSerializer, IGenericDeserializer, IGenericContentDeserializer
{
	public bool CanWrite(Type type)
	{
		if (!type.IsGenericType || type.ContainsGenericParameters || type.IsGenericTypeDefinition)
		{
			return false;
		}
		Type gtd = type.GetGenericTypeDefinition();
		if (!(gtd == typeof(Dictionary<, >)) && !(gtd == typeof(SortedDictionary<, >)) && !(gtd == typeof(TempDictionary<, >)) && !(gtd == typeof(ReversibleDictionary<, >)))
		{
			return gtd == typeof(IDictionary<, >);
		}
		return true;
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type[] genArgs = type.GetGenericArguments();
		Type kvpType = typeof(KeyValuePair<, >).MakeGenericType(genArgs);
		int count = (int)type.GetProperty("Count").GetValue(obj, null);
		Array array = Array.CreateInstance(kvpType, count);
		IEnumerable enumerable = (IEnumerable)obj;
		int i = 0;
		foreach (object kvp in enumerable)
		{
			array.SetValue(kvp, i);
			i++;
		}
		writer.Write(array, WriteFlags.None, progressTracker, member);
	}

	public bool CanRead(Type type)
	{
		if (!type.IsGenericType || type.ContainsGenericParameters || type.IsGenericTypeDefinition)
		{
			return false;
		}
		Type gtd = type.GetGenericTypeDefinition();
		if (!(gtd == typeof(Dictionary<, >)) && !(gtd == typeof(SortedDictionary<, >)) && !(gtd == typeof(ReversibleDictionary<, >)))
		{
			return gtd == typeof(IDictionary<, >);
		}
		return true;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type[] genArgs = type.GetGenericArguments();
		if (type.GetGenericTypeDefinition() == typeof(IDictionary<, >))
		{
			type = typeof(Dictionary<, >).MakeGenericType(genArgs);
		}
		Type keyType = genArgs[0];
		Type valueType = genArgs[1];
		Type kvpType = typeof(KeyValuePair<, >).MakeGenericType(genArgs);
		PropertyInfo keyProp = kvpType.GetProperty("Key");
		PropertyInfo valueProp = kvpType.GetProperty("Value");
		Type arrayType = kvpType.MakeArrayType();
		Array array = (Array)reader.Read(arrayType, ReadFlags.None, progressTracker, member);
		ConstructorInfo constructor = type.GetConstructor(Type.EmptyTypes);
		object ret = constructor.Invoke(Array.Empty<object>());
		MethodInfo addMethod = type.GetMethod("Add", new Type[2] { keyType, valueType });
		for (int i = 0; i < array.Length; i++)
		{
			object kvp = array.GetValue(i);
			object key = keyProp.GetValue(kvp, null);
			object value = valueProp.GetValue(kvp, null);
			addMethod.Invoke(ret, new object[2] { key, value });
		}
		return ret;
	}

	public bool CanReadContent(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(Dictionary<, >)) && !(type.GetGenericTypeDefinition() == typeof(SortedDictionary<, >)) && !(type.GetGenericTypeDefinition() == typeof(TempDictionary<, >)))
			{
				return type.GetGenericTypeDefinition() == typeof(IDictionary<, >);
			}
			return true;
		}
		return false;
	}

	public void ReadContent(GenericSerialReader reader, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type[] genArgs = type.GetGenericArguments();
		Type keyType = genArgs[0];
		Type valueType = genArgs[1];
		Type kvpType = typeof(KeyValuePair<, >).MakeGenericType(genArgs);
		PropertyInfo keyProp = kvpType.GetProperty("Key");
		PropertyInfo valueProp = kvpType.GetProperty("Value");
		Type arrayType = kvpType.MakeArrayType();
		Array array = (Array)reader.Read(arrayType, ReadFlags.None, progressTracker, member);
		MethodInfo addMethod = type.GetMethod("Add", new Type[2] { keyType, valueType });
		type.InvokeMember("Clear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.InvokeMethod, null, obj, null);
		for (int i = 0; i < array.Length; i++)
		{
			object kvp = array.GetValue(i);
			object key = keyProp.GetValue(kvp, null);
			using SerialState state = SerialState.BeginOperation();
			state.SetCustomObject("Key", key);
			object value = valueProp.GetValue(kvp, null);
			addMethod.Invoke(obj, new object[2] { key, value });
		}
	}
}
