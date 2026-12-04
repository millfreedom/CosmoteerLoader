using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for part debug value components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DebugValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDebugValueRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public float DefaultValue;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDebugValue(this);
	}
}
