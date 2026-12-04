using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.ShipConstructionToggle" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.ShipConstructionToggle" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ShipConstructionToggle")]
internal class ShipConstructionToggleRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreRepairs;

	public override PartComponent CreateComponent()
	{
		return new ShipConstructionToggle(this);
	}
}
