namespace Halfling.Network.Rpc;

/// <summary>
/// Stores a value whose state is persisted using RPC calls.
/// </summary>
public class RpcValue<TValue> : BaseRpcValue<TValue>
{
	private TValue _value;

	/// <summary>
	/// Initializes a new RpcValue. The owner will be the server.
	/// </summary>
	/// <param name="accessibility">Which Messengers have the right to request that the value be updated.</param>
	/// <param name="immediateLocalUpdate">If true, local value change requests will update the local value immediately without waiting for a response from the owner.</param>
	public RpcValue(TValue value, RpcAccessibility accessibility = RpcAccessibility.All, bool immediateLocalUpdate = false)
		: base(accessibility, immediateLocalUpdate)
	{
		_value = value;
	}

	/// <summary>
	/// Returns the current value.
	/// </summary>
	protected sealed override TValue GetValue()
	{
		return _value;
	}

	/// <summary>
	/// Sets the current value.
	/// </summary>
	protected sealed override void SetValue(TValue value)
	{
		_value = value;
	}
}
