using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to immediately delete itself.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIDeleteSelfModule : AIStrategyModule
{
	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		ship.Sim.EnqueueDeterministic(ship.UniqueID, () =>
		{
			ship.Sim?.Ships.Remove(ship, dispose: true, handleLostShip: false);
		});
		return true;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIDeleteSelfModule();
	}
}
