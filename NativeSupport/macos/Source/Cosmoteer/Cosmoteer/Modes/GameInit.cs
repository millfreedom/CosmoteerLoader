using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Modes;

/// <summary>
/// The base class for objects that are used to initialize single and multiplayer games.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true)]
internal abstract class GameInit
{
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public List<MPPlayerInit>? MPPlayers;

	[Serialize]
	public ulong RandSeed;

	/// <summary>
	/// Gets whether this is a team-based game.
	/// </summary>
	public abstract bool HasTeams { get; }

	/// <summary>
	/// Initializes a new MPGameInit.
	/// </summary>
	protected GameInit(List<MPPlayerInit>? mpPlayers, ulong randSeed)
	{
		MPPlayers = mpPlayers;
		RandSeed = randSeed;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public abstract GameRoot CreateGame(NetManagerFactory netManager);
}
