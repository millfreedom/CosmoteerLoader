using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// Specifies which Messengers have the right to invoke a remote procedure call.
/// </summary>
[Flags]
public enum RpcAccessibility
{
	None = 0,
	Server = 1,
	Clients = 2,
	Owner = 4,
	Slaves = 8,
	All = Server | Clients | Owner | Slaves
}
