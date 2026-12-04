using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a door toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DoorPresenceToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class DoorPresenceToggleRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public IntVector2 AdjacentCell;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new DoorPresenceToggle(this);
	}
}
