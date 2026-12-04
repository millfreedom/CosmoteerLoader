using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// Stores rules for command toggle components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CommandToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class CommandToggleRules : PartComponentRules
{
	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CommandToggle(this);
	}
}
