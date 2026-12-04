using System;

namespace Cosmoteer.Ships.Networks;

[Flags]
public enum SubnetworkNodeAccessFlags
{
	Inbound = 1,
	Outbound = 2,
	InboundOutbound = Inbound | Outbound
}
