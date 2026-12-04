using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Cosmoteer.Crew;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Career;
using Halfling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// An AI comms module that provides crew for hire to the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AICrewProviderModule : AICommsModule
{
	private Ship? _ship;

	private List<CrewSoul>? _crewForHire;

	private ReadOnlyCollection<CrewSoul>? _readonlyCrewForHire;

	/// <summary>
	/// Gets the rules for this AICrewProviderModule.
	/// </summary>
	public AICrewProviderModuleRules Rules { get; }

	/// <summary>
	/// Gets the list of all the crew on the ship that are available for hire.
	/// </summary>
	public ReadOnlyCollection<CrewSoul> CrewForHire => _readonlyCrewForHire ?? throw new InvalidOperationException("Cannot get CrewForHire while the AICrewProviderModule is not attached to a ship.");

	/// <summary>
	/// Creates a new AICrewProviderModule with the specified rules.
	/// </summary>
	public AICrewProviderModule(AICrewProviderModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_crewForHire?.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when the AI is attached to the specified ship.
	/// </summary>
	public override void OnAttached(Ship ship)
	{
		_ship = ship;
		if (_crewForHire == null)
		{
			_crewForHire = new List<CrewSoul>();
			_readonlyCrewForHire = _crewForHire.AsReadOnly();
			List<CrewSoul> orderedCrew = new List<CrewSoul>(ship.Crew.Assigned);
			orderedCrew.Sort(_CompareCrew);
			int max = GetMaxCrewForHire();
			for (int i = 0; i < orderedCrew.Count && i < max; i++)
			{
				_crewForHire.Add(orderedCrew[i]);
			}
		}
		ship.Crew.CrewAssigned += OnCrewAssigned;
		ship.Crew.CrewUnassigned += OnCrewUnassigned;
		static int _CompareCrew(CrewSoul c1, CrewSoul c2)
		{
			int p1 = c1.Role?.AssignmentPriority ?? int.MinValue;
			int p2 = c2.Role?.AssignmentPriority ?? int.MinValue;
			return p1.CompareTo(p2);
		}
	}

	/// <summary>
	/// Called when the AI is detaching from the specified ship.
	/// </summary>
	public override void OnDetaching(Ship ship)
	{
		_crewForHire.Clear();
		_crewForHire = null;
		_readonlyCrewForHire = null;
		ship.Crew.CrewAssigned -= OnCrewAssigned;
		ship.Crew.CrewUnassigned -= OnCrewUnassigned;
		_ship = null;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will provide crew for hire to the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillProvideCrew(Ship? caller, Ship callee)
	{
		if (caller == null)
		{
			return false;
		}
		if (callee.Ftl.IsPreparingToJump || caller.IsEnemiesWith(callee))
		{
			return false;
		}
		return caller.IsHumanPlayerShip;
	}

	/// <summary>
	/// Returns the cost to hire an additional crew with number of existing and maximum crew.
	/// </summary>
	public int GetHireCost(GameRoot game, Ship callee, int totalCrew, int maxCrew)
	{
		if (game.Sim.Mode.AllowFreeBuild)
		{
			return 0;
		}
		float factor = 1f;
		FactionRules faction = FactionRules.GetFaction(callee.Metadata.PlayerIndex);
		if (faction != null)
		{
			factor *= ((CareerGameModeManager)game.Mode).GetCurrentReputationTitle(faction.ID).CrewBuyCostFactor;
		}
		int baseCost = (int)Mathx.Round((float)_GetBaseCost() * factor);
		return (int)(Mathx.Round((float)baseCost / (float)Rules.CrewHireCostRoundToMultiple) * (float)Rules.CrewHireCostRoundToMultiple);
		int _GetBaseCost()
		{
			float crewRatio = (float)totalCrew / (float)maxCrew;
			for (int i = 0; i < Rules.CrewHireCostPerCrewRatio.Count - 1; i++)
			{
				float lowRatio = Rules.CrewHireCostPerCrewRatio[i].FameRatio;
				if (crewRatio <= lowRatio)
				{
					return Rules.CrewHireCostPerCrewRatio[i].Cost;
				}
				float highRatio = Rules.CrewHireCostPerCrewRatio[i + 1].FameRatio;
				if (crewRatio <= highRatio)
				{
					float t = Mathx.InverseLerp(lowRatio, highRatio, crewRatio);
					return Mathx.Lerp(Rules.CrewHireCostPerCrewRatio[i].Cost, Rules.CrewHireCostPerCrewRatio[i + 1].Cost, t);
				}
			}
			List<(float FameRatio, int Cost)> crewHireCostPerCrewRatio = Rules.CrewHireCostPerCrewRatio;
			return crewHireCostPerCrewRatio[crewHireCostPerCrewRatio.Count - 1].Cost;
		}
	}

	/// <summary>
	/// Writes the current state of this module to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		if (_crewForHire != null)
		{
			writer.WriteToPath("CrewForHire", _crewForHire);
		}
	}

	/// <summary>
	/// Reads the current state of this module from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		if (reader.TryReadFromPath<List<CrewSoul>>("CrewForHire", out _crewForHire))
		{
			_readonlyCrewForHire = _crewForHire.AsReadOnly();
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AICommsModule Clone(AIParameters? parameters)
	{
		return new AICrewProviderModule(Rules);
	}

	/// <summary>
	/// Called when a crew has been assigned to the attached ship.
	/// </summary>
	private void OnCrewAssigned(object? sender, CrewSoul c)
	{
		int max = GetMaxCrewForHire();
		if (_crewForHire.Count < max)
		{
			_crewForHire.Add(c);
		}
	}

	/// <summary>
	/// Called when a crew has been unassigned from the attached ship.
	/// </summary>
	private void OnCrewUnassigned(object? sender, CrewSoul c)
	{
		_crewForHire.Remove(c);
	}

	/// <summary>
	/// Returns the maximum crew that can be hired from the ship based on the ship's bed capacity.
	/// </summary>
	private int GetMaxCrewForHire()
	{
		return (int)((float)_ship.Crew.TotalCrewCapacity * Rules.CrewForHireFraction);
	}
}
