using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes KeyValuePair objects.
/// </summary>
[DefaultSerializer]
public class KeyValuePairSerializer : IGenericSerializer, IGenericDeserializer
{
	public bool CanWrite(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(KeyValuePair<, >);
		}
		return false;
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		KeyValuePairNamesAttribute attr = (((object)member != null) ? member.GetCustomAttribute<KeyValuePairNamesAttribute>() : null);
		string keyName = attr?.Key ?? "Key";
		string valueName = attr?.Value ?? "Value";
		Type keyType = type.GetGenericArguments()[0];
		Type valueType = type.GetGenericArguments()[1];
		object key = type.GetProperty(keyName).GetValue(obj, null);
		object value = type.GetProperty(valueName).GetValue(obj, null);
		using (progressTracker?.BeginSubOperation(2f))
		{
			writer.WriteToPath(keyName, key, keyType, WriteFlags.None, progressTracker, member);
			writer.WriteToPath(valueName, value, valueType, WriteFlags.None, progressTracker, member);
		}
	}

	public bool CanRead(Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(KeyValuePair<, >);
		}
		return false;
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		KeyValuePairNamesAttribute attr = (((object)member != null) ? member.GetCustomAttribute<KeyValuePairNamesAttribute>() : null);
		string keyName = attr?.Key ?? "Key";
		string valueName = attr?.Value ?? "Value";
		Type keyType = type.GetGenericArguments()[0];
		Type valueType = type.GetGenericArguments()[1];
		object key;
		object value;
		using (progressTracker?.BeginSubOperation(2f))
		{
			using SerialState state = SerialState.BeginOperation();
			key = reader.ReadFromPath(keyName, keyType, ReadFlags.None, progressTracker, member);
			state.SetCustomObject("Key", key);
			value = reader.ReadFromPath(valueName, valueType, ReadFlags.None, progressTracker, member);
		}
		ConstructorInfo constructor = type.GetConstructor(new Type[2] { keyType, valueType });
		if (constructor == null)
		{
			throw new Exception("Unable to find constructor for KeyValuePair.");
		}
		return constructor.Invoke(new object[2] { key, value });
	}
}
