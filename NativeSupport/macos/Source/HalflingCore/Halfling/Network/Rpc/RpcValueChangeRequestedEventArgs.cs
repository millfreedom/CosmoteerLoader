using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// Stores data for a BaseRpcValue.ChangeRequested event.
/// </summary>
public class RpcValueChangeRequestedEventArgs<TValue> : EventArgs
{
	/// <summary>
	/// Gets the value as it currently exists.
	/// </summary>
	public TValue CurrentValue { get; }

	/// <summary>
	/// Gets or sets the new value.
	/// If this property is set, then the new value will be modified for all clients and server.
	/// </summary>
	public TValue NewValue { get; set; }

	/// <summary>
	/// Contains metadata about the RPC call made to change the value.
	/// </summary>
	public RpcInfo RpcInfo { get; }

	/// <summary>
	/// Creates a new RpcValueChangingEventArgs.
	/// </summary>
	public RpcValueChangeRequestedEventArgs(TValue currentValue, TValue newValue, RpcInfo rpcInfo)
	{
		if (rpcInfo == null)
		{
			throw new ArgumentNullException("rpcInfo");
		}
		CurrentValue = currentValue;
		NewValue = newValue;
		RpcInfo = rpcInfo;
	}

	/// <summary>
	/// Rejects the request to change the value by setting NewValue to CurrentValue.
	/// </summary>
	public void Reject()
	{
		NewValue = CurrentValue;
	}
}
