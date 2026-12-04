using System;
using Cosmoteer.Factions;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer;

/// <summary>
/// Contains special-case player allegiance indexes.
/// </summary>
internal static class PlayerIndexes
{
	/// <summary>
	/// Neutral ships are friends with all ships.
	/// </summary>
	public const int Neutral = -1;

	/// <summary>
	/// Barbarian ships are enemies with all ships, including other barbarian ships.
	/// </summary>
	public const int Barbarian = -2;

	/// <summary>
	/// Junk ships aren't enemies with any ships but can still be damaged by all ships.
	/// </summary>
	public const int Junk = -3;

	/// <summary>
	/// The index to use for players that can control all ships.
	/// </summary>
	public const int AllPlayers = -4;

	/// <summary>
	/// The index used when the player's index cannot be determined.
	/// </summary>
	public const int Unknown = -5;

	/// <summary>
	/// Matches the faction's lowest index
	/// </summary>
	public const int MinAITruceIndex = 100;

	/// <summary>
	/// A delegate that can be passed to a raycast call to ignore junk ships.
	/// </summary>
	public static readonly Func<Fixture, Vector2, bool> RaycastIgnoreJunk = (Fixture f, Vector2 p) => !(f.Body.UserData is Ship ship) || !ship.IsJunk;

	/// <summary>
	/// Returns whether the specified player index is for a faction military ship.
	/// </summary>
	public static bool IsFactionMilitary(int playerIndex)
	{
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules faction in factions)
		{
			if (faction.MilitaryPlayerIndex == playerIndex)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player index is for a faction civilian ship.
	/// </summary>
	public static bool IsFactionCivilian(int playerIndex)
	{
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules faction in factions)
		{
			if (faction.CivilianPlayerIndex == playerIndex)
			{
				return true;
			}
		}
		return false;
	}
}
