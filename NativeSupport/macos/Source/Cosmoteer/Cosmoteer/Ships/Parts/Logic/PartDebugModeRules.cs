using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for part debug mode components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DebugMode")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDebugModeRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public int DefaultMode;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDebugMode(this);
	}
}
