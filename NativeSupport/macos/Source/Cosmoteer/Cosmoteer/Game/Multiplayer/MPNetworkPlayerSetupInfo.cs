using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Contains information needed on each computer to setup networking for a player in a multiplayer game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MPNetworkPlayerSetupInfo
{
	[Serialize]
	public readonly MessengerID PlayerID;

	[Serialize]
	public readonly string Name;

	[Serialize]
	public readonly bool IsHost;

	[Serialize]
	public readonly bool IsObserver;

	[Serialize]
	public bool HasLeft;

	public MPNetworkPlayerSetupInfo(MessengerID playerID, string name, bool isHost, bool isObserver, bool hasLeft = false)
	{
		PlayerID = playerID;
		Name = name;
		IsHost = isHost;
		IsObserver = isObserver;
		HasLeft = hasLeft;
	}
}
