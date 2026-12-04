using System;
using System.Collections.Generic;

namespace Halfling.Serialization;

/// <summary>
/// Creates and caches serializers by type.
/// </summary>
public static class SerializerCache
{
	private static readonly Dictionary<Type, object> s_instances = new Dictionary<Type, object>();

	/// <summary>
	/// Returns the serializer of the specified type, creating it if necessary.
	/// </summary>
	public static object Get(Type t)
	{
		object instance;
		lock (s_instances)
		{
			if (!s_instances.TryGetValue(t, out instance))
			{
				instance = Activator.CreateInstance(t);
				s_instances.Add(t, instance);
			}
		}
		return instance;
	}

	/// <summary>
	/// Returns the serializer of the specified type, creating it if necessary.
	/// </summary>
	public static T Get<T>()
	{
		return (T)Get(typeof(T));
	}
}
