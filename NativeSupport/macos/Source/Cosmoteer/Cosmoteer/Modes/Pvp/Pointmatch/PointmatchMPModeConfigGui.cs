using Cosmoteer.Localization;
using Halfling;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// The base class for PvP pointmatch-style game mode config GUIs.
/// </summary>
internal abstract class PointmatchMPModeConfigGui : PvpMPModeConfigGui
{
	protected readonly Wrapper<int>? _goalPoints;

	protected readonly Wrapper<bool>? _allowChangeShips;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new PointmatchModeRules Rules => GetPointmatchModeRules();

	/// <summary>
	/// Initializes a new PointmatchMPModeConfigGui.
	/// </summary>
	protected PointmatchMPModeConfigGui(IGameInfo gameInfo, string keyStringGroup, string rulesetGroup, Features features)
		: base(gameInfo, keyStringGroup, rulesetGroup, features)
	{
		_goalPoints = CreateSyncedNumberBox(Strings.KeyString(keyStringGroup + "/GoalPoints"), Strings.KeyString(keyStringGroup + "/GoalPointsTip"), Rules.MinGoalPoints, Rules.MaxGoalPoints, Rules.DefaultGoalPoints, "GoalPoints", null, 800, showInInfoPanel: true);
		_allowChangeShips = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/AllowChangeShips"), Strings.KeyString(keyStringGroup + "/AllowChangeShipsTip"), defaultValue: true, "AllowChangeShips", null, 850, showInInfoPanel: true);
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return GetPointmatchModeRules();
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected abstract PointmatchModeRules GetPointmatchModeRules();
}
