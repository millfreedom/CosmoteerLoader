using System;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Serializes and deserializes Type objects.
/// </summary>
[DefaultSerializer]
public class TypeSerializer : IGenericSerializer, IGenericDeserializer
{
	public bool CanWrite(Type type)
	{
		return typeof(Type).IsAssignableFrom(type);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Type t = (Type)obj;
		writer.Write(t.AssemblyQualifiedName, WriteFlags.None, null, member);
	}

	public bool CanRead(Type type)
	{
		return typeof(Type).IsAssignableFrom(type);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		string assemblyQualifiedName = reader.Read<string>(ReadFlags.None, null, member);
		Type ret = Type.GetType(assemblyQualifiedName);
		if (ret != null)
		{
			return ret;
		}
		string typeName = GetTypeName(assemblyQualifiedName);
		ret = Type.GetType(typeName);
		if (ret != null)
		{
			return ret;
		}
		int dotIndex = typeName.LastIndexOf('.');
		while (dotIndex > 0)
		{
			string ns = typeName.Substring(0, dotIndex);
			try
			{
				Assembly assembly = Assembly.Load(ns);
				ret = assembly.GetType(typeName);
				if (ret != null)
				{
					return ret;
				}
			}
			catch
			{
			}
			dotIndex = ns.LastIndexOf('.');
		}
		throw new DeserializeException("Unable to find any matching type for " + assemblyQualifiedName + ".");
	}

	/// <summary>
	/// Given the specified assembly-qualified name, returns the type name portion of it.
	/// </summary>
	private static string GetTypeName(string assemblyQualifiedName)
	{
		int nesting = 0;
		for (int i = 0; i < assemblyQualifiedName.Length; i++)
		{
			switch (assemblyQualifiedName[i])
			{
			case ',':
				if (nesting <= 0)
				{
					return assemblyQualifiedName.Substring(0, i).Trim();
				}
				break;
			case '[':
				nesting++;
				break;
			case ']':
				nesting--;
				break;
			}
		}
		return assemblyQualifiedName;
	}
}
