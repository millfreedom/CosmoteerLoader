using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that causes the spawner to immediately delete itself.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisDeleteSelfModule : AIStasisModule
{
	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval)
	{
		sim.EnqueueDeterministic(spawner.ReservedObjectID, () =>
		{
			sim.Stasis.RemoveStasisSpawner(spawner);
		});
		return true;
	}
}
