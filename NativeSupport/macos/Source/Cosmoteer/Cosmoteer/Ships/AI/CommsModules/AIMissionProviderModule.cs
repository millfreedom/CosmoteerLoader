using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// An AI comms module that provides missions to the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIMissionProviderModule : AICommsModule
{
	/// <summary>
	/// Gets a modifiable list of missions provided by this AIMissionProviderModule.
	/// </summary>
	public MissionList Missions { get; } = new MissionList();

	/// <summary>
	/// Gets a modifiable list of missions that are pending reward delivery from the attached ship.
	/// </summary>
	public MissionList PendingRewards { get; } = new MissionList();

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Missions.GetIntegrityHash(iHash);
		PendingRewards.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide missions to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillProvideMissions(Ship? caller, Ship callee)
	{
		if (caller == null)
		{
			return true;
		}
		return caller.IsHumanPlayerShip && !caller.IsEnemiesWith(callee);
	}

	/// <summary>
	/// Returns the list of missions provided by this AICommsModule.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public override MissionList GetProvidedMissions(Ship? caller, Ship callee)
	{
		return Missions;
	}

	/// <summary>
	/// Returns the list of missions that are pending rewards given by the attached ship.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public override MissionList GetPendingMissionRewards(Ship? caller, Ship callee)
	{
		return PendingRewards;
	}

	/// <summary>
	/// Called to update this module for the specified ship.
	/// </summary>
	public override void OnAITick(Ship ship, ShipAI ai)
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
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AICommsModule Clone(AIParameters? parameters)
	{
		return new AIMissionProviderModule();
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
