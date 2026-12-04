using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.AI;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Stores information about a specific player in a multiplayer game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MPPlayerInit
{
	[Serialize]
	public MessengerID PlayerID;

	[Serialize(Optional = true, OverrideDeserializer = typeof(NullableSerializer), OverrideSerializer = typeof(NullableSerializer))]
	public string? UniquePlayerKey;

	[Serialize]
	public string Name;

	[Serialize]
	public int Team;

	[Serialize(Optional = true)]
	public int? OverridePlayerIndex;

	[Serialize]
	public bool IsHost;

	[Serialize]
	public bool IsHuman;

	[Serialize]
	public bool IsRecordedHuman;

	[Serialize]
	public bool IsAIPlayer;

	[Serialize(Optional = true)]
	public ID<ShipAIRules>? AIType;

	[Serialize(Optional = true, ReadContentOnly = true)]
	public readonly List<MPShipInit> Ships = new List<MPShipInit>();

	public bool IsObserver => Team == -5;

	[GenericConstructor]
	protected MPPlayerInit(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
	}

	public MPPlayerInit(MessengerID playerID, string? uniquePlayerKey, string name, int team, bool isHuman, bool isHost, bool isAIPlayer, ID<ShipAIRules>? aiType)
	{
		PlayerID = playerID;
		UniquePlayerKey = uniquePlayerKey;
		Name = name;
		Team = team;
		IsHuman = isHuman;
		IsHost = isHost;
		IsAIPlayer = isAIPlayer;
		AIType = aiType;
	}

	/// <summary>
	/// Creates and returns a list containing a single "fake" MPPlayerInit that can be used for single-player.
	/// </summary>
	public static List<MPPlayerInit> CreateFakeSPPlayerList()
	{
		MPPlayerInit player = new MPPlayerInit(default, null, "Player", 0, isHuman: true, isHost: true, isAIPlayer: false, null);
		List<MPPlayerInit> list = new List<MPPlayerInit>();
		list.Add(player);
		return list;
	}
}
