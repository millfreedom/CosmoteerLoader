using System;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships.AI.CommsModules;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for ship AI modules that govern their communications with the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class AICommsModule : IDisposable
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
	/// Returns whether the 'callee' ship with this module will answer a call from the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillAnswerCall(Ship caller, Ship callee)
	{
		if (!callee.Ftl.IsPreparingToJump)
		{
			if (WillTrade(caller, callee) == true)
			{
				return true;
			}
			if (WillProvideCrew(caller, callee) == true)
			{
				return true;
			}
			if (WillProvideMissions(caller, callee) == true)
			{
				return true;
			}
			if (WillProvideTechs(caller, callee) == true)
			{
				return true;
			}
			if (WillProvideDialogue(caller, callee) == true)
			{
				return true;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will trade with the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillTrade(Ship caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will help with construction tasks on the specified 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillHelpWithConstruction(Ship caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the ship will allow the specified crew to refill its O2 at the ship's airlocks.
	/// </summary>
	public virtual bool? WillAllowO2Refill(Ship ship, CrewSoul crew)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide crew for hire to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillProvideCrew(Ship? caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide missions to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillProvideMissions(Ship? caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide part techs to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillProvideTechs(Ship? caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide dialogue to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public virtual bool? WillProvideDialogue(Ship caller, Ship callee)
	{
		return null;
	}

	/// <summary>
	/// Returns the list of missions provided by this AICommsModule.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public virtual MissionList GetProvidedMissions(Ship? caller, Ship callee)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the list of missions that are pending rewards given by the attached ship.
	/// This should only be called if WillProvideMissions() returns true.
	/// </summary>
	public virtual MissionList GetPendingMissionRewards(Ship? caller, Ship callee)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns ta DialogueExchange provided by this AICommsModule.
	/// This should only be called if WillProvideDialogue() returns true.
	/// Return value may be updated after returning, and gets reused
	/// </summary>
	public virtual AIDialogueModule.DialogueExchange? GetDialogueExchange(Ship player, Ship aiShip)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Called to update this module for the specified ship.
	/// </summary>
	public virtual void OnAITick(Ship ship, ShipAI ai)
	{
	}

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
	public abstract AICommsModule Clone(AIParameters? parameters);
}
