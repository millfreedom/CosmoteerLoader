using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// An AI tech module that provides part techs to the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AITechProviderModule : AICommsModule
{
	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide part techs to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillProvideTechs(Ship? caller, Ship callee)
	{
		if (caller.IsEnemiesWith(callee))
		{
			return false;
		}
		return caller.IsHumanPlayerShip;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AICommsModule Clone(AIParameters? parameters)
	{
		return new AITechProviderModule();
	}
}
