using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for part debug toggle components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DebugToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDebugToggleRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public bool DefaultToggle;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDebugToggle(this);
	}
}
