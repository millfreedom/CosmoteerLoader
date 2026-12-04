using System;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for ship AI modules that are attached to stasis spawners to update them.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class AIStasisModule
{
	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Called after this module is created for a ship that is entering stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public virtual bool OnEnteringStasis(Ship ship, StasisSpawner spawner, SimRoot sim, bool alreadyActioned)
	{
		return false;
	}

	/// <summary>
	/// Called when a ship in stasis with this module is leaving stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public virtual bool OnLeavingStasis(Ship ship, StasisSpawner spawner, bool alreadyActioned)
	{
		return false;
	}

	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public abstract bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval);

	/// <summary>
	/// Writes the current state of this module to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the current state of this module from the specified GenericSerialReader.
	/// </summary>
	public virtual void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}
}
