using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Contains initialization data for single and multiplayer creative mode games.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Creative")]
internal class CreativeInit : GameInit
{
	[Serialize]
	public int MapSizeIndex;

	[Serialize]
	public SimGenerationFlags SimGenFlags;

	/// <summary>
	/// Gets whether this is a team-based game.
	/// </summary>
	public override bool HasTeams => true;

	/// <summary>
	/// Creates a new CreativeInit.
	/// </summary>
	public CreativeInit(List<MPPlayerInit>? mpPlayers, int mapSizeIndex, SimGenerationFlags simGenFlags, ulong randSeed)
		: base(mpPlayers, randSeed)
	{
		MapSizeIndex = mapSizeIndex;
		SimGenFlags = simGenFlags;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new CreativeGameModeManager(g, this), netManager);
	}
}
