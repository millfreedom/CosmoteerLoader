using System;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Network.Rpc;

/// <summary>
/// The base class for wrapping a single value whose state is persisted using RPC calls.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public abstract class BaseRpcValue<TValue> : IAfterRegisterRpcs
{
	private RpcManager? _manager;

	private readonly bool _immediateLocalUpdate;

	/// <summary>
	/// Sends a request to change the current value.
	/// </summary>
	[RpcInvoker("1")]
	private RpcActionInvoker<TValue>? _requestChangeRpc;

	/// <summary>
	/// Sends a changed value to all connections.
	/// </summary>
	[RpcInvoker("2")]
	private RpcActionInvoker<TValue>? _changeValueRpc;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	[Serialize(Alias = "", InheritMember = true)]
	public TValue Value
	{
		get
		{
			return GetValue();
		}
		protected set
		{
			TValue oldValue = GetValue();
			if (!object.Equals(value, oldValue))
			{
				SetValue(value);
				Changed?.Invoke(this, new ValueChangedEventArgs<TValue>(oldValue, Value));
			}
		}
	}

	/// <summary>
	/// Gets which Messengers have the right to request that the value be updated.
	/// </summary>
	public RpcAccessibility Accessibility { get; }

	/// <summary>
	/// Invoked only by the owner when a request to change the value of this RpcValue has been received.
	/// By handling this event it is possible for the owner to modify or reject change requests.
	/// </summary>
	public event EventHandler<RpcValueChangeRequestedEventArgs<TValue>>? ChangeRequested;

	/// <summary>
	/// Invoked when the value of this RpcValue has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<TValue>>? Changed;

	/// <summary>
	/// Initializes a new BaseRpcValue.
	/// </summary>
	/// <param name="accessibility">Which Messengers have the right to request that the value be updated.</param>
	/// <param name="immediateLocalUpdate">If true, local value change requests will update the local value immediately without waiting for a response from the owner.</param>
	protected BaseRpcValue(RpcAccessibility accessibility = RpcAccessibility.All, bool immediateLocalUpdate = false)
	{
		Accessibility = accessibility;
		_immediateLocalUpdate = immediateLocalUpdate;
	}

	/// <summary>
	/// Requests from the owner that the value should be changed to the specified value.
	/// </summary>
	public void RequestChange(TValue newValue)
	{
		if (_manager == null || _requestChangeRpc == null)
		{
			throw new InvalidOperationException("Cannot request a value change before RPCs are registered.");
		}
		if (!RpcTools.IsLocallyCallable(Accessibility, _manager))
		{
			throw new InvalidOperationException("The local Messenger does not have the right to change this value.");
		}
		if (!object.Equals(Value, newValue))
		{
			_requestChangeRpc(newValue, RpcReceivers.Owner);
			if (_immediateLocalUpdate && !_manager.IsOwner)
			{
				Value = newValue;
			}
		}
	}

	/// <summary>
	/// Sets the local value without persisting the change to the other computers.
	/// </summary>
	public void SetLocalValue(TValue value)
	{
		Value = value;
	}

	/// <summary>
	/// Returns the current value.
	/// </summary>
	protected abstract TValue GetValue();

	/// <summary>
	/// Sets the current value.
	/// </summary>
	protected abstract void SetValue(TValue value);

	[Rpc(Alias = "1")]
	private void RequestChangeRpc(TValue newValue, RpcInfo rpcInfo)
	{
		if (!RpcTools.IsCallableBy(rpcInfo.SenderID, Accessibility, _manager))
		{
			throw new InvalidOperationException($"Received change request from '{rpcInfo.SenderID}' but that sender does not have the right to change this value.");
		}
		if (ChangeRequested != null)
		{
			RpcValueChangeRequestedEventArgs<TValue> e = new RpcValueChangeRequestedEventArgs<TValue>(Value, newValue, rpcInfo);
			ChangeRequested(this, e);
			newValue = e.NewValue;
		}
		if (!object.Equals(Value, newValue))
		{
			_changeValueRpc(newValue);
		}
		else if (_immediateLocalUpdate)
		{
			_changeValueRpc(newValue, RpcReceivers.Single(rpcInfo.SenderID));
		}
	}

	[Rpc(Alias = "2", Accessibility = RpcAccessibility.Owner)]
	private void ChangeValueRpc(TValue newValue)
	{
		if (!object.Equals(Value, newValue))
		{
			Value = newValue;
		}
	}

	/// <summary>
	/// Implicitly casts a BaseRpcValue to its current value.
	/// </summary>
	public static implicit operator TValue(BaseRpcValue<TValue> rpcValue)
	{
		return rpcValue.Value;
	}

	/// <summary>
	/// Called immediately after RPCs have been registered for this object.
	/// </summary>
	void IAfterRegisterRpcs.AfterRegisterRpcs(RpcReflector rpcReflector)
	{
		if (_manager != null)
		{
			throw new InvalidOperationException("The BaseRpcValue was reflectively-registered twice.");
		}
		_manager = rpcReflector.Manager;
	}
}
