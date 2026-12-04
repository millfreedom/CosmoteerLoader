using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// Stores rules for command consumer components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CommandConsumer")]
[ReflectivePortableHashing(Explicit = true)]
internal class CommandConsumerRules : OperationalPartComponentRules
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
		return new CommandConsumer(this);
	}
}
