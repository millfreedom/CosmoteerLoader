using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// Wraps a value in getter and setter delegates, allowing it to be persisted using RPC calls.
/// </summary>
public class DelegatedRpcValue<TValue> : BaseRpcValue<TValue>
{
	private readonly Func<TValue> _getValue;

	private readonly Action<TValue> _setValue;

	/// <summary>
	/// Creates a new DelegatedRpcValue that gets and sets the value using the specified delegates.
	/// The owner will be the server.
	/// </summary>
	/// <param name="accessibility">Which Messengers have the right to request that the value be updated.</param>
	/// <param name="immediateLocalUpdate">If true, local value change requests will update the local value immediately without waiting for a response from the owner.</param>
	public DelegatedRpcValue(Func<TValue> getValue, Action<TValue> setValue, RpcAccessibility accessibility = RpcAccessibility.All, bool immediateLocalUpdate = false)
		: base(accessibility, immediateLocalUpdate)
	{
		if (getValue == null)
		{
			throw new ArgumentNullException("getValue");
		}
		if (setValue == null)
		{
			throw new ArgumentNullException("setValue");
		}
		_getValue = getValue;
		_setValue = setValue;
	}

	/// <summary>
	/// Returns the current value.
	/// </summary>
	protected override TValue GetValue()
	{
		return _getValue();
	}

	/// <summary>
	/// Sets the current value.
	/// </summary>
	protected override void SetValue(TValue value)
	{
		_setValue(value);
	}
}
