using System;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for ship AI modules that govern a ship's combat tactics.
/// </summary>
internal abstract class AITacticsModule : IDisposable
{
	/// <summary>
	/// Releases any unmanaged resources allocated by this module.
	/// </summary>
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Called when the AI is attached to the specified ship.
	/// </summary>
	public virtual void OnAttached(Ship ship)
	{
	}

	/// <summary>
	/// Called when the AI is detaching from the specified ship.
	/// </summary>
	public virtual void OnDetaching(Ship ship)
	{
	}

	/// <summary>
	/// Called when the AI's ship is entering stasis.
	/// </summary>
	public virtual void OnEnteringStasis(Ship ship)
	{
	}

	/// <summary>
	/// Called to update the angle of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public abstract bool UpdateAttackAngle(AttackCommand ac, ShipAI ai);

	/// <summary>
	/// Called to update the rotation and radius of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public abstract bool UpdateAttackRadiusAndRotation(AttackCommand ac, ShipAI ai);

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

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public abstract AITacticsModule Clone(AIParameters? parameters);
}
