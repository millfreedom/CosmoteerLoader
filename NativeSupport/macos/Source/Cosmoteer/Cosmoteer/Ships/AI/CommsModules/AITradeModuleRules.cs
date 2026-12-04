using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// Stores rules for AI comms modules that permit trading.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Trade")]
[ReflectivePortableHashing(Explicit = true)]
internal class AITradeModuleRules : AICommsModuleRules
{
	[Serialize]
	[PortableHash]
	public bool AllowHumanTrade;

	[Serialize]
	[PortableHash]
	public bool AllowNpcTrade;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool HelpWithConstruction;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowO2Refill;

	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public override AICommsModule CreateModule(AIParameters? parameters)
	{
		return new AITradeModule(this);
	}
}
