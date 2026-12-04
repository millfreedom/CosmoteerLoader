using System;
using System.Collections.Generic;

namespace Halfling.Serialization;

/// <summary>
/// Marks the specified class or struct as a custom serializer/deserializer that should be automatically registered.
/// The class or struct should implement the appropriate interfaces depending on the serialization format.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public class DefaultSerializerAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the order in which the attributed custom serializer will be tried.
	/// Lower-ordered custom serializers will be tried first.
	/// </summary>
	public int Order { get; set; }

	/// <summary>
	/// Returns all of the default serializers in the currently-loaded assemblies that implement the specified interface.
	/// </summary>
	public static IEnumerable<(TInterface Serializer, int Order)> GetDefaultSerializers<TInterface>()
	{
		foreach (var item in Util.GetTypesWithAttribute<DefaultSerializerAttribute>(typeof(TInterface)))
		{
			Type t = item.Type;
			DefaultSerializerAttribute attr = item.Attribute;
			TInterface instance = (TInterface)SerializerCache.Get(t);
			yield return (Serializer: instance, Order: attr.Order);
		}
	}
}
