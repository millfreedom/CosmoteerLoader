using System.Threading.Tasks;

namespace Halfling.Network.Rpc;

public delegate Task<object?> RpcArrayFuncInvoker(object?[] args, RpcReceivers receivers = default(RpcReceivers));
