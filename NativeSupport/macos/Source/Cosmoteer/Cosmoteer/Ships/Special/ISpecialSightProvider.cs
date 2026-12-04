namespace Cosmoteer.Ships.Special;

/// <summary>
/// Exposes member that override the default sight providing behavior of ships, such as allowing non-player ships
/// to provide sight to the player.
/// </summary>
internal interface ISpecialSightProvider
{
	/// <summary>
	/// Returns whether the ship is within sight of the specified team, or null to use the default behavior.
	/// </summary>
	bool? IsWithinSightOf(int team)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the ship is within radar range of the specified team, or null to use the default behavior.
	/// </summary>
	bool? IsWithinRadarOf(int team)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the ship gives sight for the specified team, or null to use the default behavior.
	/// </summary>
	bool? GivesSightFor(int team)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the interior of the ship should be shown for the local player, or null to use the default behavior.
	/// </summary>
	bool? ShowInterior()
	{
		return null;
	}
}
