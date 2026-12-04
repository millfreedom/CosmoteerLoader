using System.Net;

namespace Halfling.Network;

public delegate void PacketReceiveHandler(MessageData data, EndPoint sender);
