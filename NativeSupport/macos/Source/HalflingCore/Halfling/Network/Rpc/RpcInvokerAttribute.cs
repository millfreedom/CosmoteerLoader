using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// When applied to a field or property, that field or property will be set to the invoker for the specified remote procedure call.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class RpcInvokerAttribute : Attribute
{
	/// <summary>
	/// Gets the name of the remote procedure call which the field or property is an invoker for.
	/// </summary>
	public string RpcName { get; }

	/// <summary>
	/// Creates a new RpcInvokeAttribute.
	/// </summary>
	/// <param name="rpcName">The name of the remote procedure call which the field or property is an invoker for.</param>
	public RpcInvokerAttribute(string rpcName)
	{
		RpcName = rpcName;
	}
}
