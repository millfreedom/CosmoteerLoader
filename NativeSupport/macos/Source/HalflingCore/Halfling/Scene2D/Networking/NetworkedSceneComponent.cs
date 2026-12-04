using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Halfling.Network;
using Halfling.Network.Rpc;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// The base class for components whose behavior and state is persisted over a network.
/// </summary>
public class NetworkedSceneComponent : SceneComponent
{
	private delegate void WriteStateDelegate(BinaryWriter writer);

	private delegate void ReadStateDelegate(BinaryReader reader);

	/// <summary>
	/// Stores information about what methods a particular component type overrides.
	/// </summary>
	private class OverrideInfo
	{
		public bool OverridesWriteState;

		public bool OverridesReadState;
	}

	private static readonly Dictionary<Type, OverrideInfo> _overrideInfos = new Dictionary<Type, OverrideInfo>();

	private readonly OverrideInfo _overrideInfo;

	private NetObjectID? _curObjectID;

	private NetObjectID? _rememberedObjectID;

	/// <summary>
	/// Gets or sets the identifier of the Messenger that owns this networked component.
	/// </summary>
	public MessengerID OwnerID
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				RpcManager.OwnerID = value;
				if (RootNode != null)
				{
					ReChannel();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the object index of this networked component unique within its owner.
	/// A value of null will cause the index to be automatically generated.
	/// The actual automatically-generated index can be retrieved using the ObjectID property.
	/// </summary>
	public int? ObjectIndex
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				if (field.HasValue && RootNode != null)
				{
					ReChannel();
				}
			}
		}
	}

	/// <summary>
	/// Gets the actual NetObjectID used to uniquely identify this networked component.
	/// An exception will be thrown if the ObjectIndex is null (automatically generated)
	/// and this networked component is not a currently-registered network object.
	/// </summary>
	public NetObjectID ObjectID
	{
		get
		{
			if (ObjectIndex.HasValue)
			{
				return new NetObjectID(OwnerID, ObjectIndex.Value);
			}
			if (_curObjectID.HasValue)
			{
				return _curObjectID.Value;
			}
			throw new InvalidOperationException("Could not retrieve ObjectID because this networked component has an automatically-generated ObjectIndex and is not currently registered as a networked object.");
		}
	}

	/// <summary>
	/// Gets the actual NetObjectID used to currently or previously identify this networked component.
	/// If this component never had an ObjectID, then this property will be null.
	/// </summary>
	public NetObjectID? LastObjectID
	{
		get
		{
			if (ObjectIndex.HasValue)
			{
				return new NetObjectID(OwnerID, ObjectIndex.Value);
			}
			if (_curObjectID.HasValue)
			{
				return _curObjectID.Value;
			}
			return _rememberedObjectID;
		}
	}

	/// <summary>
	/// Gets whether this networked component is owned by the scene's local Messenger.
	/// </summary>
	public bool IsOwned
	{
		get
		{
			if (RootNode?.Messenger != null)
			{
				return RootNode.Messenger.UniqueID == OwnerID;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected WriteState method.
	/// </summary>
	public bool OverridesWriteState => _overrideInfo.OverridesWriteState;

	/// <summary>
	/// Gets whether this component overrides its protected ReadState method.
	/// </summary>
	public bool OverridesReadState => _overrideInfo.OverridesReadState;

	/// <summary>
	/// Returns whether the state of this component is persisted across the network.
	/// This is true if either WriteState or ReadState are overridden.
	/// </summary>
	public bool PersistsState
	{
		get
		{
			if (!OverridesWriteState)
			{
				return OverridesReadState;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets or sets whether the networking capabilities of this NetworkedSceneComponent are currently enabled.
	/// The default is true.
	/// </summary>
	public bool NetworkingEnabled
	{
		get;
		set
		{
			if (field != value)
			{
				if (value && IsActive && RootNode.Messenger != null)
				{
					OnNetworkingEnabled();
				}
				field = value;
				if (!value && IsActive && RootNode.Messenger != null)
				{
					OnNetworkingDisabled();
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets the RpcManager object that manages remote procedure calls sent and received by this NetworkedSceneComponent.
	/// </summary>
	public RpcManager RpcManager { get; }

	/// <summary>
	/// Gets the ReflectiveRpcLibrary object that stores a library of RPC methods.
	/// </summary>
	public RpcReflector RpcReflector { get; }

	/// <summary>
	/// Initializes a new NetworkedSceneComponent.
	/// </summary>
	/// <param name="ownerID">The identifier of the Messenger that owns this networked component.</param>
	/// <param name="objectIndex">
	/// The object index of this networked component unique within its owner.
	/// A value of null will cause the index to be automatically generated.
	/// The actual automatically-generated index can be retrieved using the ObjectID property.
	/// </param>
	/// <param name="registerRpcs">If true, this object's Rpc methods will be registered.</param>
	protected NetworkedSceneComponent(MessengerID ownerID, int? objectIndex, bool registerRpcs = true)
	{
		_overrideInfo = GetOverrideInfo();
		RpcManager = new RpcManager(null, null, null, isServer: false, null, AliasSize.Bits8);
		RpcReflector = new RpcReflector(RpcManager);
		if (registerRpcs)
		{
			RpcReflector.RegisterRpcsFor(this);
		}
		OwnerID = ownerID;
		ObjectIndex = objectIndex;
	}

	/// <summary>
	/// Registers remote procedure calls for the methods of the specified object that are marked with the RpcAttribute.
	/// </summary>
	public void RegisterRpcsFor(object obj, string? methodNamePrefix = null)
	{
		RpcReflector.RegisterRpcsFor(obj, methodNamePrefix);
	}

	/// <summary>
	/// Invokes the specified remote procedure call as an action without a return value and with the specified arguments for all receivers.
	/// </summary>
	public void InvokeAction(string rpcID, params object[] args)
	{
		RpcManager.DynamicInvokeAction(rpcID, args);
	}

	/// <summary>
	/// Invokes the specified remote procedure call as an action without a return value and with the specified arguments for the specified receivers.
	/// </summary>
	public void InvokeActionFor(string rpcID, RpcReceivers receivers, params object[] args)
	{
		RpcManager.DynamicInvokeActionFor(rpcID, receivers, args);
	}

	/// <summary>
	/// Invokes the specified remote procedure call as a function with a return value and with the specified arguments for all receivers.
	/// </summary>
	public Task<object?> InvokeFunc(string rpcID, params object[] args)
	{
		return RpcManager.DynamicInvokeFunc(rpcID, args);
	}

	/// <summary>
	/// Invokes the specified remote procedure call as a function with a return value and with the specified arguments for the specified receivers.
	/// </summary>
	public Task<object?> InvokeFuncFor(string rpcID, RpcReceivers receivers, params object[] args)
	{
		return RpcManager.DynamicInvokeFuncFor(rpcID, receivers, args);
	}

	/// <summary>
	/// When this component is owned by the local messenger, this method will be called to write the state of
	/// this component to the specified stateData object. The ReadState method on the corresponding object
	/// of each non-owner will be called with the written data. All state data will be transmitted unreliably.
	/// </summary>
	protected virtual void WriteState(BinaryWriter writer)
	{
		throw new InvalidOperationException("The WriteState method has not been overridden in the derived class.");
	}

	/// <summary>
	/// When this component is not owned by the local messenger, this method will be called to read the state
	/// of this component from the specified stateData object. The WriteState method on the corresponding
	/// object of the owner will be called first to write the state data. All state data will be transmitted unreliably.
	/// </summary>
	protected virtual void ReadState(BinaryReader reader)
	{
		throw new InvalidOperationException("The ReadState method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		if (RootNode.Messenger == null)
		{
			RootNode.NetworkingInitialized += OnNetworkingInitialized;
		}
		else
		{
			OnNetworkingInitialized(null, null);
		}
		OnNetworkedComponentActivated();
	}

	/// <summary>
	/// Called when this NetworkedSceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnNetworkedComponentActivated()
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated()
	{
		RootNode.NetworkingInitialized -= OnNetworkingInitialized;
		if (RootNode.Messenger != null && NetworkingEnabled)
		{
			OnNetworkingDisabled();
		}
		OnNetworkedComponentDeactivated();
	}

	/// <summary>
	/// Called when this NetworkedSceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnNetworkedComponentDeactivated()
	{
	}

	/// <summary>
	/// Called when the RootNode's networking has been initialized.
	/// </summary>
	private void OnNetworkingInitialized(object? sender, EventArgs? e)
	{
		if (NetworkingEnabled)
		{
			OnNetworkingEnabled();
		}
	}

	/// <summary>
	/// Called when networking is enabled.
	/// </summary>
	private void OnNetworkingEnabled()
	{
		ReChannel();
	}

	/// <summary>
	/// Called when networking is disabled.
	/// </summary>
	private void OnNetworkingDisabled()
	{
		if (_curObjectID.HasValue)
		{
			RootNode.UnregisterObjectID(_curObjectID.Value);
			if (OverridesReadState)
			{
				RootNode.RemoveStateReader(_curObjectID.Value);
			}
			if (OverridesWriteState)
			{
				RootNode.RemoveStateWriter(_curObjectID.Value);
			}
			RootNode.RpcObjectsSplitter.CloseChannel(_curObjectID.Value);
			RpcManager.Channel = null;
			RpcManager.Messenger = null;
			_curObjectID = null;
		}
	}

	/// <summary>
	/// Re-registers this component for a new network channel.
	/// </summary>
	private void ReChannel()
	{
		if (_curObjectID.HasValue)
		{
			RootNode.UnregisterObjectID(_curObjectID.Value);
			if (OverridesReadState)
			{
				RootNode.RemoveStateReader(_curObjectID.Value);
			}
			if (OverridesWriteState)
			{
				RootNode.RemoveStateWriter(_curObjectID.Value);
			}
			RootNode.RpcObjectsSplitter.CloseChannel(_curObjectID.Value);
			RpcManager.Channel = null;
			RpcManager.Serializer = null;
			_curObjectID = null;
		}
		if (RootNode.RpcObjectsSplitter != null)
		{
			SplitChannel<NetObjectID> channel;
			if (ObjectIndex.HasValue)
			{
				channel = RootNode.RpcObjectsSplitter.OpenChannel(OwnerID, ObjectIndex.Value);
			}
			else
			{
				channel = ((!_rememberedObjectID.HasValue || !(_rememberedObjectID.Value.OwnerID == OwnerID) || RootNode.RpcObjectsSplitter.IsChannelOpen(_rememberedObjectID.Value)) ? RootNode.RpcObjectsSplitter.OpenChannel(OwnerID) : RootNode.RpcObjectsSplitter.OpenChannel(_rememberedObjectID.Value));
			}
			RpcManager.Channel = channel;
			RpcManager.Serializer = RootNode.RpcSerializer;
			RpcManager.Messenger = RootNode.Messenger;
			RpcManager.IsServer = RootNode.IsServer;
			_curObjectID = channel.UniqueID;
			_rememberedObjectID = _curObjectID;
			if (OverridesWriteState)
			{
				RootNode.AddStateWriter(_curObjectID.Value, WriteState);
			}
			if (OverridesReadState)
			{
				RootNode.AddStateReader(_curObjectID.Value, ReadState);
			}
			RootNode.RegisterObjectID(_curObjectID.Value, this);
		}
	}

	/// <summary>
	/// Returns the OverrideInfo object for the type of this component.
	/// </summary>
	private OverrideInfo GetOverrideInfo()
	{
		Type type = GetType();
		lock (_overrideInfos)
		{
			if (!_overrideInfos.TryGetValue(type, out OverrideInfo info))
			{
				_overrideInfos.Add(type, info = CreateOverrideInfo());
			}
			return info;
		}
	}

	/// <summary>
	/// Creates the OverrideInfo object for the type of this component.
	/// </summary>
	private OverrideInfo CreateOverrideInfo()
	{
		WriteStateDelegate wsd = WriteState;
		ReadStateDelegate rsd = ReadState;
		OverrideInfo overrideInfo = new OverrideInfo();
		overrideInfo.OverridesWriteState = wsd.Method.DeclaringType != typeof(NetworkedSceneComponent);
		overrideInfo.OverridesReadState = rsd.Method.DeclaringType != typeof(NetworkedSceneComponent);
		return overrideInfo;
	}
}
