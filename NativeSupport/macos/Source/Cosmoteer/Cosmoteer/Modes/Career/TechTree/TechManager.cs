using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling.Collections;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.TechTree;

/// <summary>
/// Manages the techs that the player has bought and the locked/unlocked state of all parts.
/// </summary>
internal class TechManager
{
	private readonly HashSet<ID<PartRules>> _lockedParts = new HashSet<ID<PartRules>>();

	private readonly HashSet<ID<DoorRules>> _lockedDoors = new HashSet<ID<DoorRules>>();

	private readonly HashSet<TechRules.ToggleChoice> _lockedToggleChoices = new HashSet<TechRules.ToggleChoice>();

	private readonly HashSet<ID<TechRules>> _unlockedTechs = new HashSet<ID<TechRules>>();

	/// <summary>
	/// Gets the career mode rules.
	/// </summary>
	public CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Gets the GameRoot that owns this TechManager.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Invoked when a new tech has been unlocked.
	/// </summary>
	public event EventHandler<ID<TechRules>>? TechUnlocked;

	/// <summary>
	/// Creates the TechManager.
	/// </summary>
	public TechManager(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		_lockedParts.AddRange(Rules.TechsByPart.Keys);
		_lockedDoors.AddRange(Rules.TechsByDoor.Keys);
		TechRules[] techs = Rules.Techs;
		foreach (TechRules tech in techs)
		{
			if (tech.ToggleChoicesUnlocked == null)
			{
				continue;
			}
			foreach (TechRules.ToggleChoice choice in tech.ToggleChoicesUnlocked)
			{
				_lockedToggleChoices.Add(choice);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified part is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsPartLocked(ID<PartRules> part)
	{
		return _lockedParts.Contains(part);
	}

	/// <summary>
	/// Returns whether the specified door is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsDoorLocked(ID<DoorRules> door)
	{
		return _lockedDoors.Contains(door);
	}

	/// <summary>
	/// Returns whether the specified part toggle choice is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsToggleChoiceLocked(ID<PartRules> partID, ID<PartToggleGuiRules> toggleID, int choice)
	{
		if (!_lockedToggleChoices.Contains(new TechRules.ToggleChoice(toggleID, choice)))
		{
			return _lockedToggleChoices.Contains(new TechRules.ToggleChoice(toggleID, choice, partID));
		}
		return true;
	}

	/// <summary>
	/// Returns whether the player has unlocked the specified tech.
	/// </summary>
	public bool IsTechUnlocked(ID<TechRules> tech)
	{
		return _unlockedTechs.Contains(tech);
	}

	/// <summary>
	/// Unlocks the specified tech and thereby any parts it unlocks.
	/// </summary>
	public void UnlockTech(ID<TechRules> tech)
	{
		if (!Rules.TechsByID.TryGetValue(tech, out TechRules tr) || !_unlockedTechs.Add(tr.ID))
		{
			return;
		}
		if (tr.PartsUnlocked != null)
		{
			_lockedParts.RemoveRange(tr.PartsUnlocked);
		}
		if (tr.DoorsUnlocked != null)
		{
			_lockedDoors.RemoveRange(tr.DoorsUnlocked);
		}
		if (tr.ToggleChoicesUnlocked != null)
		{
			_lockedToggleChoices.RemoveRange(tr.ToggleChoicesUnlocked);
		}
		TechUnlocked?.Invoke(this, tr.ID);
		if (Sim == null)
		{
			return;
		}
		foreach (Ship ship in Sim.Ships.HumanPlayerShips)
		{
			ship.BlueprintParts.FlagAllForValidityUpdate();
			ship.BlueprintDoors.FlagAllForValidityUpdate();
		}
	}

	/// <summary>
	/// Returns whether the player has the prerequisite techs to unlock the specified tech.
	/// </summary>
	public bool HasPrerequisites(TechRules tech)
	{
		if (tech == null)
		{
			throw new ArgumentNullException("tech");
		}
		if (tech.Prerequisites != null)
		{
			foreach (ID<TechRules> id in tech.Prerequisites)
			{
				if (!IsTechUnlocked(id))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Reads the unlocked techs from the specified reader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (!reader.TryReadFromPath<HashSet<ID<TechRules>>>("UnlockedTechs", out var techs))
		{
			return;
		}
		foreach (ID<TechRules> tech in techs)
		{
			if (Rules.TechsByID.ContainsKey(tech))
			{
				UnlockTech(tech);
			}
			if (!Rules.TechUpgrades.TryGetValue(tech, out List<TechRules> upgrades))
			{
				continue;
			}
			foreach (TechRules upgraded in upgrades)
			{
				UnlockTech(upgraded.ID);
			}
		}
	}

	/// <summary>
	/// Writes the unlocked techs to the specified writer.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("UnlockedTechs", _unlockedTechs);
	}
}
