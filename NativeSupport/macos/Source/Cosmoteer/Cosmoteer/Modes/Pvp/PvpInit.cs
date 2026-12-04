using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// The base class for PvP game initialization objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true)]
internal abstract class PvpInit : GameInit
{
	[Serialize]
	public int Teams;

	[Serialize]
	public float GameSpeed;

	[Serialize]
	public GameSpeedControl GameSpeedControl;

	[Serialize]
	public Time TimeLimit;

	[Serialize]
	public int AsteroidDensityIndex;

	[Serialize]
	public int NebulasTypeIndex;

	[Serialize]
	public float PerimeterDistance;

	[Serialize]
	public bool ShrinkingPerimeter;

	[Serialize]
	public bool FogOfWar;

	[Serialize]
	public float FleetDistance;

	[Serialize]
	public bool FriendlyFire;

	[Serialize]
	public bool ShipConstruction;

	[Serialize]
	public bool ResourceDrops;

	/// <summary>
	/// Gets whether this is a team-based game.
	/// </summary>
	public override bool HasTeams => Teams > 0;

	/// <summary>
	/// Gets the total time limit of the game, which is the set real-world TimeLimit multiplied with the GameSpeed.
	/// </summary>
	public Time TotalTime => (float)TimeLimit * GameSpeed;

	/// <summary>
	/// Initializes a new PvpInit.
	/// </summary>
	protected PvpInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, float gameSpeed, GameSpeedControl gameSpeedControl, Time timeLimit, int asteroidDensityIndex, int nebulasTypeIndex, float perimeterDistance, bool shrinkingPerimeter, bool fogOfWar, float fleetDistance, bool friendlyFire, bool shipConstruction, bool resourceDrops)
		: base(mpPlayers, randSeed)
	{
		Teams = teams;
		GameSpeed = gameSpeed;
		GameSpeedControl = gameSpeedControl;
		TimeLimit = timeLimit;
		AsteroidDensityIndex = asteroidDensityIndex;
		NebulasTypeIndex = nebulasTypeIndex;
		PerimeterDistance = perimeterDistance;
		ShrinkingPerimeter = shrinkingPerimeter;
		FogOfWar = fogOfWar;
		FleetDistance = fleetDistance;
		FriendlyFire = friendlyFire;
		ShipConstruction = shipConstruction;
		ResourceDrops = resourceDrops;
	}
}
