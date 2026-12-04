using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for junk toggle components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "JunkToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class JunkToggleRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool OnWhenJunk = true;

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new JunkToggle(this);
	}
}
