using System;
using System.Collections.Generic;

namespace Halfling.PortableHashing;

/// <summary>
/// Marks the specified class or struct as a custom portable hasher that should be automatically registered.
/// The class or struct should implement the IPortableHasher interface.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class DefaultPortableHasherAttribute : Attribute
{
	private static readonly Dictionary<Type, IPortableHasher> _serializerInstances = new Dictionary<Type, IPortableHasher>();

	/// <summary>
	/// Returns all of the default portable hashers in the currently-loaded assemblies.
	/// </summary>
	public static IEnumerable<IPortableHasher> GetDefaultPortableHashers()
	{
		foreach (var item in Util.GetTypesWithAttribute<DefaultPortableHasherAttribute>(typeof(IPortableHasher)))
		{
			Type t = item.Type;
			IPortableHasher instance;
			lock (_serializerInstances)
			{
				if (!_serializerInstances.TryGetValue(t, out instance))
				{
					instance = (IPortableHasher)Activator.CreateInstance(t);
					_serializerInstances.Add(t, instance);
				}
			}
			yield return instance;
		}
	}
}
