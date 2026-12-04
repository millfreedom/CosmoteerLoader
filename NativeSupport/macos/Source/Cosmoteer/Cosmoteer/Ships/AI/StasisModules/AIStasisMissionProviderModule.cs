using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that stores a list of missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisMissionProviderModule : AIStasisModule
{
	private Time _nextExpireCheckTime;

	/// <summary>
	/// Gets a modifiable list of missions provided by this AIMissionProviderModule.
	/// </summary>
	public MissionList Missions { get; } = new MissionList();

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Missions.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called after this module is created for a ship that is entering stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public override bool OnEnteringStasis(Ship ship, StasisSpawner spawner, SimRoot sim, bool alreadyActioned)
	{
		if (ship.AI != null)
		{
			foreach (AIMissionProviderModule module in ship.AI.CommsModules.OfType<AIMissionProviderModule>())
			{
				while (module.Missions.Count > 0)
				{
					Mission m = module.Missions.First();
					module.Missions.RemoveMission(m);
					Missions.AddMission(m);
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Called when a ship in stasis with this module is leaving stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public override bool OnLeavingStasis(Ship ship, StasisSpawner spawner, bool alreadyActioned)
	{
		if (ship.AI != null)
		{
			foreach (AIMissionProviderModule module in ship.AI.CommsModules.OfType<AIMissionProviderModule>())
			{
				while (Missions.Count > 0)
				{
					Mission m = Missions.First();
					Missions.RemoveMission(m);
					module.Missions.AddMission(m);
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval)
	{
		if (sim.LogicalTime >= _nextExpireCheckTime)
		{
			using TempList<Mission> toRemove = TempList<Mission>.Alloc();
			foreach (Mission m in Missions)
			{
				if (m.CheckExpired())
				{
					toRemove.Add(m);
				}
			}
			foreach (Mission m2 in toRemove)
			{
				Missions.RemoveMission(m2);
			}
			_nextExpireCheckTime = sim.LogicalTime + sim.Rand.Time(10f, 15f);
		}
		return false;
	}

	/// <summary>
	/// Reads the current state of this module from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		Missions.ReadFrom(reader);
	}

	/// <summary>
	/// Writes the current state of this module to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		Missions.WriteTo(writer);
	}
}
