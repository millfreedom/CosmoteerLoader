using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// The base class for PvP elimination-style sim modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EliminationMode")]
internal class EliminationSimModeManager : PvpSimModeManager
{
	[Serialize]
	protected readonly Dictionary<int, int> _initTeamValues = new Dictionary<int, int>();

	[Serialize]
	protected readonly Dictionary<int, int> _initPlayerValues = new Dictionary<int, int>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new EliminationModeRules Rules => GameApp.Rules.EliminationMode;

	/// <summary>
	/// Gets the EliminationGameModeManager for the current game.
	/// </summary>
	public new EliminationGameModeManager GameMode => (EliminationGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new EliminationInit Init => GameMode.Init;

	/// <summary>
	/// Creates a new EliminationSimModeManager for the specified SimRoot.
	/// </summary>
	public EliminationSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Reads a new EliminationSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected EliminationSimModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		base.InitSimRoot();
		foreach (Ship ship in Sim.Ships)
		{
			int team = ship.Metadata.Team;
			if (team >= 0)
			{
				_initTeamValues.TryGetValue(team, out var teamValue);
				teamValue += ship.TotalPhysicalValue;
				_initTeamValues[team] = teamValue;
			}
			int player = ship.Metadata.PlayerIndex;
			if (player >= 0)
			{
				_initPlayerValues.TryGetValue(player, out var playerValue);
				playerValue += ship.TotalPhysicalValue;
				_initPlayerValues[player] = playerValue;
			}
		}
	}

	/// <summary>
	/// Called by the SimRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public override void OnInputTick(Time dt)
	{
		base.OnInputTick(dt);
		if (!GameMode.IsBattleEnded && (_HasOneRemainingTeam() || _HasTimeLimitExpired()))
		{
			GameMode.EndBattle(GetWinningTeams());
		}
		bool _HasOneRemainingTeam()
		{
			if (GameMode.Teams.Count > 1)
			{
				return CountRemainingTeams() <= 1;
			}
			return false;
		}
		bool _HasTimeLimitExpired()
		{
			if (TimeRemaining.HasValue && TimeRemaining.Value <= 0f)
			{
				return !Init.ShrinkingPerimeter;
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified team can hidden objects.
	/// </summary>
	public override bool TeamSeesHiddenObjects(int team)
	{
		if (!base.TeamSeesHiddenObjects(team))
		{
			return CalculateTeamValue(team) == 0;
		}
		return true;
	}

	/// <summary>
	/// Returns a number between 0 and 1 that indicates the value of the specified team relative to its initial value.
	/// </summary>
	public float CalculateTeamValueFraction(int team)
	{
		_initTeamValues.TryGetValue(team, out var initTeamValue);
		if (initTeamValue == 0)
		{
			return 0f;
		}
		return (float)CalculateTeamValue(team) / (float)initTeamValue;
	}

	/// <summary>
	/// Returns a number between 0 and 1 that indicates the value of the specified player relative to their initial value.
	/// </summary>
	public float CalculatePlayerValueFraction(int playerIndex)
	{
		_initPlayerValues.TryGetValue(playerIndex, out var initPlayerValue);
		if (initPlayerValue == 0)
		{
			return 0f;
		}
		return (float)CalculatePlayerValue(playerIndex) / (float)initPlayerValue;
	}

	/// <summary>
	/// Counts the number of teams that are remaining in the game.
	/// </summary>
	private int CountRemainingTeams()
	{
		int remaining = 0;
		foreach (int team in GameMode.Teams)
		{
			if (GameMode.HasTeamForfeited(team))
			{
				continue;
			}
			if (Init.DestructionGoal > 0f)
			{
				float valFrac = CalculateTeamValueFraction(team);
				if (valFrac > 1f - Init.DestructionGoal)
				{
					remaining++;
				}
			}
			else
			{
				remaining++;
			}
		}
		return remaining;
	}

	/// <summary>
	/// Returns the team (or multiple teams, if tied) that have won the game.
	/// </summary>
	private List<int> GetWinningTeams()
	{
		List<int> ret = new List<int>();
		float winningFrac = 0f;
		foreach (int team in GameMode.Teams)
		{
			if (!GameMode.HasTeamForfeited(team))
			{
				float frac = CalculateTeamValueFraction(team);
				if (frac > winningFrac)
				{
					ret.Clear();
					ret.Add(team);
					winningFrac = frac;
				}
				else if (frac.Equals(winningFrac))
				{
					ret.Add(team);
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "EliminationMode";
	}
}
