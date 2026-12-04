using System.Collections.Generic;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Contains information needed on each computer to setup networking for a multiplayer game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MPNetworkSetupInfo
{
	[Serialize]
	public ulong InstanceID;

	[Serialize]
	public readonly List<MPNetworkPlayerSetupInfo> Players = new List<MPNetworkPlayerSetupInfo>();

	[Serialize]
	public bool HasTeams;

	[Serialize]
	public readonly bool EnableDesyncDebugging;

	public MPNetworkSetupInfo(ulong instanceID, bool hasTeams, bool enableDesyncDebugging)
	{
		InstanceID = instanceID;
		HasTeams = hasTeams;
		EnableDesyncDebugging = enableDesyncDebugging;
	}

	public MPNetworkSetupInfo(ulong instanceID, ConnectionSet<RemoteConnection> connections, List<MPPlayerInit> players, bool hasTeams, bool enableDesyncDebugging)
	{
		InstanceID = instanceID;
		for (int i = 0; i < players.Count; i++)
		{
			MPPlayerInit init = players[i];
			if (init.IsHuman)
			{
				bool hasLeft = !init.IsHost && !connections.Contains(init.PlayerID);
				MPNetworkPlayerSetupInfo info = new MPNetworkPlayerSetupInfo(init.PlayerID, init.Name, init.IsHost, init.IsObserver, hasLeft);
				Players.Add(info);
			}
		}
		HasTeams = hasTeams;
		EnableDesyncDebugging = enableDesyncDebugging;
	}
}
