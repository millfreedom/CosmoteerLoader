using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Codex;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Comms;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.TechTree;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Scripting;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Halfling;

namespace Cosmoteer.Game;

/// <summary>
/// Exposes readonly game data to game scripts.
/// </summary>
[ScriptAccessible]
public class GameScriptAccess
{
	private readonly GameRoot _game;

	public bool BuildUIOpen => _game.Gui.ShipGui.BuildToolbox.SelfActive;

	public bool BlueprintsUIOpen => _game.Gui.ShipGui.BuildToolbox.IsEditingBlueprints;

	public bool PaintUIOpen => _game.Gui.ShipGui.PaintToolbox.SelfActive;

	public bool CrewUIOpen => _game.Gui.ShipGui.CrewToolbox.SelfActive;

	public bool CrewSquadAssignmentsOpen
	{
		get
		{
			if (CrewUIOpen)
			{
				return _game.Gui.ShipGui.CrewToolbox.IsInTargetMode;
			}
			return false;
		}
	}

	public bool ResourcesUIOpen => _game.Gui.ShipGui.ResourcesToolbox.SelfActive;

	public bool CommsUIOpen => (_game.Mode as CareerGameModeManager)?.CommsToolbox.SelfActive ?? false;

	public bool CommWindowOpen => CommWindow.IsCommWindowOpen(_game);

	public bool GalaxyMapOpen => _game.MapDisplayFactor >= 1f;

	public bool IsCareerMode => _game.Mode is CareerGameModeManager;

	public bool IsCreativeMode => _game.Mode is CreativeGameModeManager;

	public int PlayerMoney => _game.LocalPlayerState.Money;

	public bool DirectControlEnabled => _game.Gui.ShipGui.ShipsCard.DirectControlEnabled;

	public int ActiveMissionCount => (_game.Mode as CareerGameModeManager)?.Missions.Count ?? 0;

	public int Fame => (_game.Mode as CareerGameModeManager)?.PlayerFame ?? 0;

	public int HighestReputation
	{
		get
		{
			if (!(_game.Mode is CareerGameModeManager gameMode))
			{
				return int.MinValue;
			}
			int max = int.MinValue;
			FactionRules[] factions = GameApp.Rules.Factions;
			foreach (FactionRules fr in factions)
			{
				max = Mathx.Max(max, gameMode.GetFactionReputation(fr.ID));
			}
			return max;
		}
	}

	public int LowestReputation
	{
		get
		{
			if (!(_game.Mode is CareerGameModeManager gameMode))
			{
				return int.MaxValue;
			}
			int min = int.MaxValue;
			FactionRules[] factions = GameApp.Rules.Factions;
			foreach (FactionRules fr in factions)
			{
				min = Mathx.Min(min, gameMode.GetFactionReputation(fr.ID));
			}
			return min;
		}
	}

	/// <summary>
	/// Creates a new GameScriptAccess for the specified game.
	/// </summary>
	internal GameScriptAccess(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}

	public bool HasSeenCodexPage(string tutorialID)
	{
		if (Settings.CodexPageStates.TryGetValue(tutorialID, out var tps))
		{
			if ((tps & CodexPageState.Seen) == 0)
			{
				return (tps & CodexPageState.Hidden) != 0;
			}
			return true;
		}
		return false;
	}

	public bool HasPartCategoryInHand(string category)
	{
		if (_game.Gui.GetSelectionState() is PartBrushState state)
		{
			return state.Part.TypeCategories.Contains(new ID<PartCategory>(category));
		}
		return false;
	}

	public bool PartInHandHasToggleMode(string toggle, int mode)
	{
		if (!(_game.Gui.GetSelectionState() is PartBrushState state))
		{
			return false;
		}
		ID<PartToggleGuiRules> id = new ID<PartToggleGuiRules>(toggle);
		PartMetadata metadata = state.Metadata;
		if (metadata != null)
		{
			Dictionary<ID<PartToggleGuiRules>, int> toggles = metadata.UIToggles;
			if (toggles != null && toggles.TryGetValue(id, out var currentMode))
			{
				return currentMode == mode;
			}
		}
		if (state.Part.UIToggleComponentsByID.TryGetValue(id, out PartUIToggleRules toggleRules))
		{
			return toggleRules.Default == mode;
		}
		return false;
	}

	public bool HasActiveMissionOfMetatype(string metatypeID)
	{
		if (!(_game.Mode is CareerGameModeManager mode))
		{
			return false;
		}
		ID<MissionMetatype> id = new ID<MissionMetatype>(metatypeID);
		return mode.Missions.Any((Mission m) => m.MetatypeID == id);
	}

	public bool HasActiveMissionInCategory(string categoryID)
	{
		if (!(_game.Mode is CareerGameModeManager mode))
		{
			return false;
		}
		ID<MissionCategory> id = new ID<MissionCategory>(categoryID);
		return mode.Missions.Any((Mission m) => m.Metatype.CategoryID == id);
	}

	public bool HasActiveObjectiveType(string objectiveType)
	{
		if (!(_game.Mode is CareerGameModeManager mode))
		{
			return false;
		}
		return mode.Missions.Any((Mission m) => m.HasObjective((Objective o) => o.ScriptTypeName == objectiveType, activeOnly: true));
	}

	public bool HasTechUnlocked(string techID)
	{
		if (!(_game.Mode is CareerGameModeManager mode))
		{
			return false;
		}
		ID<TechRules> id = new ID<TechRules>(techID);
		return mode.Techs.IsTechUnlocked(id);
	}

	public bool HasAnyTechUnlockedInCategory(string techCategory)
	{
		if (!(_game.Mode is CareerGameModeManager mode))
		{
			return false;
		}
		ID<TechCategory> categoryID = new ID<TechCategory>(techCategory);
		foreach (TechRules tech in mode.Rules.TechsByCategory[categoryID])
		{
			if (mode.Techs.IsTechUnlocked(tech.ID))
			{
				return true;
			}
		}
		return false;
	}
}
