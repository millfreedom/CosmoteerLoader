using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// Stores rules for command provider components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CommandProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class CommandProviderRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public int CommandPoints;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CommandProvider(this);
	}
}
