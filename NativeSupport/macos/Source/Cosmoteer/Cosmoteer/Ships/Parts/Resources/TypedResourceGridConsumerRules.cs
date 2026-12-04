using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for part components that consume resources on behalf of resource grids.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TypedResourceGridConsumer")]
[ReflectivePortableHashing(Explicit = true)]
internal class TypedResourceGridConsumerRules : ResourceConsumerRules
{
	/// <summary>
	/// Deserializes a TypedResourceGridConsumerRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public TypedResourceGridConsumerRules(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new TypedResourceGridConsumer(this);
	}
}
