using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Halfling.Collections;
using Halfling.Serialization.Binary;
using Halfling.Timing;

namespace Halfling.Network.Rpc;

/// <summary>
/// Manages a library of remote procedure calls that are serialized through network channels.
/// </summary>
public class RpcManager : IEnumerable<KeyValuePair<string, Delegate>>, IEnumerable
{
	/// <summary>
	/// Stores the header describing an RPC message.
	/// </summary>
	private struct RpcHeader : IEquatable<RpcHeader>
	{
		public MessengerID SenderID;

		public string RpcID;

		public RpcReceivers Receivers;

		public byte Flags;

		/// <summary>
		/// Returns whether this RpcHeader is equal to the specified object.
		/// </summary>
		public override readonly bool Equals(object? obj)
		{
			if (obj is RpcHeader rh)
			{
				return Equals(rh);
			}
			return false;
		}

		/// <summary>
		/// Returns whether the specified RpcHeader is equal to this RpcHeader.
		/// </summary>
		public readonly bool Equals(RpcHeader rpch)
		{
			if (SenderID == rpch.SenderID && RpcID == rpch.RpcID && Receivers == rpch.Receivers)
			{
				return Flags == rpch.Flags;
			}
			return false;
		}

		/// <summary>
		/// Returns the hash code for this RpcHeader.
		/// </summary>
		public override readonly int GetHashCode()
		{
			int hash = 17;
			hash = hash * 23 + SenderID.GetHashCode();
			hash = hash * 23 + RpcID.GetHashCode();
			hash = hash * 23 + Receivers.GetHashCode();
			return hash * 23 + Flags.GetHashCode();
		}
	}

	/// <summary>
	/// Stores an entry for a single remote procedure call.
	/// </summary>
	private class RpcEntry
	{
		private readonly RpcManager _manager;

		private readonly Delegate _handler;

		private readonly string _id;

		private readonly TransmitMode _mode;

		private readonly byte _streamIndex;

		private readonly RpcAccessibility _accessibility;

		private readonly Type? _returnType;

		private readonly Type[] _argTypes;

		private Dictionary<int, TaskCompletionSource<object?>>? _awaitingReturns;

		private int _nextReturnID = 1;

		/// <summary>
		/// Gets or sets the invoker delegate used to invoke this rpc entry.
		/// </summary>
		public Delegate Invoker { get; }

		/// <summary>
		/// Creates a new RpcEntry.
		/// </summary>
		public RpcEntry(RpcManager manager, Delegate invoker, RpcArrayAction handler, string id, TransmitMode mode, byte streamIndex, RpcAccessibility accessibility, params Type[] argTypes)
		{
			_manager = manager;
			Invoker = invoker;
			_handler = handler;
			_id = id;
			_mode = mode;
			_streamIndex = streamIndex;
			_accessibility = accessibility;
			_returnType = null;
			_argTypes = argTypes;
		}

		/// <summary>
		/// Creates a new RpcEntry.
		/// </summary>
		public RpcEntry(RpcManager manager, Delegate invoker, ArrayAction handler, string id, TransmitMode mode, byte streamIndex, RpcAccessibility accessibility, params Type[] argTypes)
		{
			_manager = manager;
			Invoker = invoker;
			_handler = handler;
			_id = id;
			_mode = mode;
			_streamIndex = streamIndex;
			_accessibility = accessibility;
			_returnType = null;
			_argTypes = argTypes;
		}

		/// <summary>
		/// Creates a new RpcEntry.
		/// </summary>
		public RpcEntry(RpcManager manager, Delegate invoker, RpcArrayFunc handler, string id, TransmitMode mode, byte streamIndex, RpcAccessibility accessibility, Type returnType, params Type[] argTypes)
		{
			_manager = manager;
			Invoker = invoker;
			_handler = handler;
			_id = id;
			_mode = mode;
			_streamIndex = streamIndex;
			_accessibility = accessibility;
			_returnType = returnType;
			_argTypes = argTypes;
		}

		/// <summary>
		/// Creates a new RpcEntry.
		/// </summary>
		public RpcEntry(RpcManager manager, Delegate invoker, ArrayFunc handler, string id, TransmitMode mode, byte streamIndex, RpcAccessibility accessibility, Type returnType, params Type[] argTypes)
		{
			_manager = manager;
			Invoker = invoker;
			_handler = handler;
			_id = id;
			_mode = mode;
			_streamIndex = streamIndex;
			_accessibility = accessibility;
			_returnType = returnType;
			_argTypes = argTypes;
		}

		/// <summary>
		/// Invokes the remote procedure call as a non-returning action.
		/// </summary>
		public void InvokeAction(RpcReceivers receivers, params object?[] args)
		{
			if (args.Length != _argTypes.Length)
			{
				throw new InvalidOperationException("Number of arguments does not match expected number of arguments.");
			}
			if (_manager.Messenger == null)
			{
				throw new InvalidOperationException("Attempting make a remote procedure call with no Messenger set.");
			}
			if (!RpcTools.IsLocallyCallable(_accessibility, _manager))
			{
				throw new InvalidOperationException("The local Messenger does not have the right to call this RPC.");
			}
			SendMessage(receivers, null, args);
			if (!_manager.ShouldSendToSelf(receivers))
			{
				return;
			}
			if (_handler is RpcArrayAction)
			{
				ReceiveAction(args, new RpcInfo(_manager.Messenger.UniqueID, TransmitMode.Reliable));
				return;
			}
			if (_handler is ArrayAction)
			{
				ReceiveAction(args);
				return;
			}
			if (_handler is RpcArrayFunc)
			{
				ReceiveFunc(args, new RpcInfo(_manager.Messenger.UniqueID, TransmitMode.Reliable));
				return;
			}
			if (_handler is ArrayFunc)
			{
				ReceiveFunc(args);
				return;
			}
			throw new NotSupportedException($"Handler delegate type '{_handler.GetType()}' is not supported.");
		}

		/// <summary>
		/// Invokes the remote procedure call as a returning function.
		/// </summary>
		public Task<object?> InvokeFunc(RpcReceivers receivers, params object?[] args)
		{
			if (_returnType == null)
			{
				throw new InvalidOperationException("Invoking an RPC as a function with a return value, but it has no return value.");
			}
			if (args.Length != _argTypes.Length)
			{
				throw new InvalidOperationException("Number of arguments does not match expected number of arguments.");
			}
			if (_manager.Messenger == null)
			{
				throw new InvalidOperationException("Attempting make a remote procedure call with no Messenger set.");
			}
			if (!RpcTools.IsLocallyCallable(_accessibility, _manager))
			{
				throw new InvalidOperationException("The local Messenger does not have the right to call this RPC.");
			}
			int returnID = _nextReturnID++;
			TaskCompletionSource<object> completionSource = new TaskCompletionSource<object>();
			if (_awaitingReturns == null)
			{
				_awaitingReturns = new Dictionary<int, TaskCompletionSource<object>>();
			}
			_awaitingReturns.Add(returnID, completionSource);
			TimeoutTaskAfter(completionSource, RETURN_TIMEOUT, _manager.Messenger);
			SendMessage(receivers, returnID, args);
			if (_manager.ShouldSendToSelf(receivers))
			{
				if (_handler is RpcArrayFunc)
				{
					ReceiveFuncAndSendReturn(returnID, args, new RpcInfo(_manager.Messenger.UniqueID, TransmitMode.Reliable));
				}
				else
				{
					if (!(_handler is ArrayFunc))
					{
						throw new NotSupportedException($"Handler delegate type '{_handler.GetType()}' is not supported.");
					}
					ReceiveFuncAndSendReturn(returnID, args, _manager.Messenger.UniqueID, TransmitMode.Reliable);
				}
			}
			return completionSource.Task;
		}

		/// <summary>
		/// Deserializes the arguments for the handler and then calls the handler.
		/// </summary>
		public void ReceiveAction(BinaryReader reader, MessengerID senderID, TransmitMode mode)
		{
			if (!RpcTools.IsCallableBy(senderID, _accessibility, _manager))
			{
				throw new InvalidOperationException($"Received RPC from '{senderID}' but that sender does not have the right to call this RPC.");
			}
			object[] args = new object[_argTypes.Length];
			for (int i = 0; i < args.Length; i++)
			{
				Type type = _argTypes[i];
				args[i] = DeserializeParameter(reader, type, i == args.Length - 1);
			}
			if (_handler is RpcArrayAction)
			{
				ReceiveAction(args, new RpcInfo(senderID, mode));
				return;
			}
			if (_handler is ArrayAction)
			{
				ReceiveAction(args);
				return;
			}
			if (_handler is RpcArrayFunc)
			{
				ReceiveFunc(args, new RpcInfo(senderID, mode));
				return;
			}
			if (_handler is ArrayFunc)
			{
				ReceiveFunc(args);
				return;
			}
			throw new NotSupportedException($"Handler delegate type '{_handler.GetType()}' is not supported.");
		}

		/// <summary>
		/// Deserializes the arguments for the handler and then calls the handler.
		/// </summary>
		public void ReceiveFunc(int returnID, BinaryReader reader, MessengerID senderID, TransmitMode mode)
		{
			if (!RpcTools.IsCallableBy(senderID, _accessibility, _manager))
			{
				throw new InvalidOperationException($"Received RPC from '{senderID}' but that sender does not have the right to call this RPC.");
			}
			object[] args = new object[_argTypes.Length];
			for (int i = 0; i < args.Length; i++)
			{
				Type type = _argTypes[i];
				args[i] = DeserializeParameter(reader, type, i == args.Length - 1);
			}
			if (_handler is RpcArrayAction)
			{
				throw new InvalidOperationException("Expected RPC handler to have return value, but it does not.");
			}
			if (_handler is ArrayAction)
			{
				throw new InvalidOperationException("Expected RPC handler to have return value, but it does not.");
			}
			if (_handler is RpcArrayFunc)
			{
				ReceiveFuncAndSendReturn(returnID, args, new RpcInfo(senderID, mode));
				return;
			}
			if (_handler is ArrayFunc)
			{
				ReceiveFuncAndSendReturn(returnID, args, senderID, mode);
				return;
			}
			throw new NotSupportedException($"Handler delegate type '{_handler.GetType()}' is not supported.");
		}

		/// <summary>
		/// Deserializes a return value and returns it to the awaiting caller.
		/// </summary>
		public void ReceiveReturnValue(int returnID, BinaryReader reader)
		{
			object returnValue = _manager.Serializer.Read(reader, _returnType);
			ReceiveReturnValue(returnID, returnValue);
		}

		/// <summary>
		/// Cancels all current returns being awaited.
		/// </summary>
		public void CancelAllAwaitingReturns()
		{
			if (_awaitingReturns == null)
			{
				return;
			}
			foreach (TaskCompletionSource<object> completionSource in _awaitingReturns.Values)
			{
				completionSource.SetCanceled();
			}
			_awaitingReturns.Clear();
		}

		/// <summary>
		/// Sends an RPC message to the appropriate receivers.
		/// </summary>
		private void SendMessage(RpcReceivers receivers, int? returnID, params object?[] args)
		{
			if (args.Length != _argTypes.Length)
			{
				throw new InvalidOperationException("Number of arguments does not match expected number of arguments.");
			}
			if (_manager.Messenger == null)
			{
				throw new InvalidOperationException("Attempting make a remote procedure call with no Messenger set.");
			}
			if (_manager.Channel == null)
			{
				throw new InvalidOperationException("Attempting to make a remote procedure call with no channel set.");
			}
			if (!RpcTools.IsLocallyCallable(_accessibility, _manager))
			{
				throw new InvalidOperationException("The local Messenger does not have the right to call this RPC.");
			}
			if (!_manager.ShouldSendToChannel(receivers))
			{
				return;
			}
			using MessageData serializedArgs = MessageData.Alloc();
			BinaryWriter argWriter = serializedArgs.GetWriter();
			for (int i = 0; i < args.Length; i++)
			{
				object arg = args[i];
				Type type = _argTypes[i];
				SerializeParameter(argWriter, arg, type, i == args.Length - 1);
			}
			Func<Connection, bool> connectionFilter = _manager.GetConnectionFilter(receivers, _manager.Messenger.UniqueID);
			foreach (Connection c in _manager.Channel.Connections.Where(connectionFilter))
			{
				using MessageData data = MessageData.Alloc();
				BinaryWriter writer = data.GetWriter();
				TransmitMode mode = _mode;
				RpcHeader rpch = new RpcHeader
				{
					SenderID = _manager.Messenger.UniqueID,
					RpcID = _id,
					Receivers = receivers,
					Flags = (byte)(returnID.HasValue ? 128 : 0)
				};
				_manager._aliases.Write(writer, rpch, c.TargetID, ref mode);
				if (returnID.HasValue)
				{
					writer.Write(returnID.Value);
				}
				writer.Write(serializedArgs.GetStream(resetPosition: false).GetBuffer(), 0, serializedArgs.Length);
				_manager.Channel.SendMessageTo(data, c, _mode, _streamIndex);
			}
		}

		/// <summary>
		/// Sends a return value to the specified sender.
		/// </summary>
		private void SendReturnValue(int returnID, object? returnValue, MessengerID senderID, TransmitMode mode)
		{
			RpcReceivers receivers = RpcReceivers.Single(senderID);
			if (_manager.ShouldSendToSelf(receivers))
			{
				ReceiveReturnValue(returnID, returnValue);
			}
			if (!_manager.ShouldSendToChannel(receivers))
			{
				return;
			}
			Func<Connection, bool> connectionFilter = _manager.GetConnectionFilter(receivers, _manager.Messenger.UniqueID);
			foreach (Connection c in _manager.Channel.Connections.Where(connectionFilter))
			{
				using MessageData data = MessageData.Alloc();
				BinaryWriter writer = data.GetWriter();
				TransmitMode newMode = mode;
				RpcHeader rpch = new RpcHeader
				{
					SenderID = _manager.Messenger.UniqueID,
					RpcID = _id,
					Receivers = receivers,
					Flags = 128
				};
				_manager._aliases.Write(writer, rpch, c.TargetID, ref newMode);
				writer.Write(-returnID);
				_manager.Serializer.Write(writer, returnValue, _returnType);
				_manager.Channel.SendMessageTo(data, c, newMode, _streamIndex);
			}
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveAction(object?[] args, RpcInfo info)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			((RpcArrayAction)_handler)(args, info);
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveAction(object?[] args)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			((ArrayAction)_handler)(args);
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveFunc(object?[] args, RpcInfo info)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			((RpcArrayFunc)_handler)(args, info);
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveFunc(object?[] args)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			((ArrayFunc)_handler)(args);
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveFuncAndSendReturn(int returnID, object?[] args, RpcInfo info)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			object returnVal = ((RpcArrayFunc)_handler)(args, info);
			SendReturnValue(returnID, returnVal, info.SenderID, info.Mode);
		}

		/// <summary>
		/// Calls the handler for this RPC entry.
		/// </summary>
		private void ReceiveFuncAndSendReturn(int returnID, object?[] args, MessengerID senderID, TransmitMode mode)
		{
			if ((object)_handler == null)
			{
				throw new InvalidOperationException("Received RPC for id " + _id + " but there is no handler associated with that ID.");
			}
			object returnVal = ((ArrayFunc)_handler)(args);
			SendReturnValue(returnID, returnVal, senderID, mode);
		}

		/// <summary>
		/// Deserializes a return value and returns it to the awaiting caller.
		/// </summary>
		private void ReceiveReturnValue(int returnID, object? returnValue)
		{
			if (_awaitingReturns != null && _awaitingReturns.TryGetValue(returnID, out TaskCompletionSource<object> completionSource))
			{
				_awaitingReturns.Remove(returnID);
				completionSource.SetResult(returnValue);
			}
		}

		/// <summary>
		/// Serializes the specified parameter to the specified BinaryWriter.
		/// </summary>
		private void SerializeParameter(BinaryWriter writer, object? obj, Type type, bool isLastParameter)
		{
			if ((isLastParameter && type == typeof(byte[])) || type == typeof(MessageData))
			{
				if (obj is byte[] byteArray)
				{
					writer.Write(byteArray);
					return;
				}
				MessageData md = (MessageData)obj;
				MemoryStream stream = md.GetStream(resetPosition: false);
				writer.Write(stream.GetBuffer(), 0, (int)stream.Length);
			}
			else
			{
				_manager.Serializer.Write(writer, obj, type);
			}
		}

		/// <summary>
		/// Deserializes the specified parameter from the specified BinaryReader.
		/// </summary>
		private object? DeserializeParameter(BinaryReader reader, Type type, bool isLastParameter)
		{
			if ((isLastParameter && type == typeof(byte[])) || type == typeof(MessageData))
			{
				Stream baseStream = reader.BaseStream;
				int length = (int)(baseStream.Length - baseStream.Position);
				if (type == typeof(byte[]))
				{
					return reader.ReadBytes(length);
				}
				return MessageData.Alloc(baseStream, length);
			}
			return _manager.Serializer.Read(reader, type);
		}

		/// <summary>
		/// Causes the specified Task to timeout after the specified elapsed time.
		/// </summary>
		private static async void TimeoutTaskAfter(TaskCompletionSource<object?> completionSource, Time elapsed, Messenger messenger)
		{
			await messenger.UntilElapsed(elapsed);
			if (completionSource.Task.Status == TaskStatus.Running)
			{
				completionSource.SetCanceled();
			}
		}
	}

	/// <summary>
	/// Stores RPC-related bit flags.
	/// </summary>
	[Flags]
	private enum BitFlags : byte
	{
		HasReturnCode = 0x80
	}

	private static readonly Time RETURN_TIMEOUT = 10f;

	private readonly Dictionary<string, RpcEntry> _rpcEntries = new Dictionary<string, RpcEntry>();

	private readonly Dictionary<Delegate, string> _idsByInvoker = new Dictionary<Delegate, string>();

	private readonly AliasManager<RpcHeader> _aliases;

	/// <summary>
	/// Gets or sets the channel through which serialized remote procedure calls are sent and received.
	/// Automatic forwarding should not be enabled for this channel or any connected channels.
	/// Forwarding logic will be handled directly by this RpcManager.
	/// </summary>
	public IChannel? Channel
	{
		get;
		set
		{
			if (value != field)
			{
				if (field != null)
				{
					field.MessageReceived -= OnMessageReceived;
				}
				field = value;
				if (field != null)
				{
					field.MessageReceived += OnMessageReceived;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the local Messenger object.
	/// </summary>
	public Messenger? Messenger { get; set; }

	/// <summary>
	/// Gets or sets the BinarySerializer used to serialize RPC arguments.
	/// </summary>
	public BinarySerializer? Serializer { get; set; }

	/// <summary>
	/// Gets or sets whether this RpcManager should act as a server and forward RPC calls to connected clients.
	/// </summary>
	public bool IsServer { get; set; }

	/// <summary>
	/// Gets or sets the Messenger ID of the "owner" of the object state.
	/// If null, then the owner is assumed to be the server.
	/// </summary>
	public MessengerID? OwnerID { get; set; }

	/// <summary>
	/// Gets whether the local Messenger is the "owner" of the object state.
	/// </summary>
	public bool IsOwner
	{
		get
		{
			if (OwnerID.HasValue)
			{
				MessengerID value = OwnerID.Value;
				MessengerID? messengerID = Messenger?.UniqueID;
				return value == messengerID;
			}
			return IsServer;
		}
	}

	/// <summary>
	/// Gets the number of remote procedure calls currently registered with this RpcManager.
	/// </summary>
	public int Count => _rpcEntries.Count;

	/// <summary>
	/// Gets all of the unique identifiers associated with remote procedure calls.
	/// </summary>
	public IEnumerable<string> Identifiers => _rpcEntries.Keys;

	/// <summary>
	/// Gets all of the invoker delegates used to make remote procedure calls.
	/// </summary>
	public IEnumerable<Delegate> Invokers => _idsByInvoker.Keys;

	/// <summary>
	/// Creates a new RpcManager.
	/// </summary>
	/// <param name="messenger">The local Messenger object.</param>
	/// <param name="channel">
	/// The channel through which serialized remote procedure calls are sent and received.
	/// Automatic forwarding should not be enabled for the specified channel or any connected channels.
	/// Forwarding logic will be handled directly by this RpcManager.
	/// </param>
	/// <param name="serializer">The BinarySerializer used to serialize RPC arguments.</param>
	/// <param name="isServer">Whether this RpcManager should act as a server and forward RPC calls to connected clients.</param>
	/// <param name="ownerID">The Messenger ID of the "owner" of the object state, or null to assume that the owner is the server.</param>
	/// <param name="aliasSize">The size of the alias to use when aliasing RPC message headers. Smaller values will use fewer bytes per call, but will allow for less calls to be aliased.</param>
	public RpcManager(Messenger? messenger, IChannel? channel, BinarySerializer? serializer, bool isServer, MessengerID? ownerID = null, AliasSize aliasSize = AliasSize.None)
	{
		Messenger = messenger;
		Channel = channel;
		Serializer = serializer;
		IsServer = isServer;
		OwnerID = ownerID;
		_aliases = AliasManager<RpcHeader>.Create(aliasSize, WriteRpcHeader, ReadRpcHeader);
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker RegisterRpc(Action handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler();
		};
		RpcEntry entry = null;
		RpcActionInvoker invoker = (RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility);
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T> RegisterRpc<T>(Action<T> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T)args[0]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T> invoker = (T arg, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2> RegisterRpc<T1, T2>(Action<T1, T2> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2> invoker = (T1 arg1, T2 arg2, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3> RegisterRpc<T1, T2, T3>(Action<T1, T2, T3> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3> invoker = (T1 arg1, T2 arg2, T3 arg3, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4> RegisterRpc<T1, T2, T3, T4>(Action<T1, T2, T3, T4> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5> RegisterRpc<T1, T2, T3, T4, T5>(Action<T1, T2, T3, T4, T5> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6> RegisterRpc<T1, T2, T3, T4, T5, T6>(Action<T1, T2, T3, T4, T5, T6> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7> RegisterRpc<T1, T2, T3, T4, T5, T6, T7>(Action<T1, T2, T3, T4, T5, T6, T7> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8>(Action<T1, T2, T3, T4, T5, T6, T7, T8> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9>(Action<T1, T2, T3, T4, T5, T6, T7, T8, T9> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(Action<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayAction handler2 = (object?[] args) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], (T10)args[9]);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="argTypes">The in-order list of argument types.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcArrayActionInvoker RegisterRpc(ArrayAction handler, Type[] argTypes, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (argTypes == null)
		{
			throw new ArgumentNullException("argTypes");
		}
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcEntry entry = null;
		RpcArrayActionInvoker invoker = (object?[] args, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, args);
		};
		entry = new RpcEntry(this, invoker, handler, id, mode, streamIndex, accessibility, (Type[])argTypes.Clone());
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker RegisterRpc(RpcAction handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler(info);
		};
		RpcEntry entry = null;
		RpcActionInvoker invoker = (RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility);
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T> RegisterRpc<T>(RpcAction<T> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T)args[0], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T> invoker = (T arg, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2> RegisterRpc<T1, T2>(RpcAction<T1, T2> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2> invoker = (T1 arg1, T2 arg2, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3> RegisterRpc<T1, T2, T3>(RpcAction<T1, T2, T3> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3> invoker = (T1 arg1, T2 arg2, T3 arg3, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4> RegisterRpc<T1, T2, T3, T4>(RpcAction<T1, T2, T3, T4> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5> RegisterRpc<T1, T2, T3, T4, T5>(RpcAction<T1, T2, T3, T4, T5> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6> RegisterRpc<T1, T2, T3, T4, T5, T6>(RpcAction<T1, T2, T3, T4, T5, T6> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7> RegisterRpc<T1, T2, T3, T4, T5, T6, T7>(RpcAction<T1, T2, T3, T4, T5, T6, T7> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8>(RpcAction<T1, T2, T3, T4, T5, T6, T7, T8> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9>(RpcAction<T1, T2, T3, T4, T5, T6, T7, T8, T9> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(RpcAction<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayAction handler2 = (object?[] args, RpcInfo info) =>
		{
			handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], (T10)args[9], info);
		};
		RpcEntry entry = null;
		RpcActionInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> invoker = (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10);
		};
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="argTypes">The in-order list of argument types.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcArrayActionInvoker RegisterRpc(RpcArrayAction handler, Type[] argTypes, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (argTypes == null)
		{
			throw new ArgumentNullException("argTypes");
		}
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcEntry entry = null;
		RpcArrayActionInvoker invoker = (object?[] args, RpcReceivers receivers) =>
		{
			entry.InvokeAction(receivers, args);
		};
		entry = new RpcEntry(this, invoker, handler, id, mode, streamIndex, accessibility, (Type[])argTypes.Clone());
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<TResult> RegisterRpc<TResult>(Func<TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler();
		RpcEntry entry = null;
		RpcFuncInvoker<TResult> invoker = async (RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T, TResult> RegisterRpc<T, TResult>(Func<T, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T)args[0]);
		RpcEntry entry = null;
		RpcFuncInvoker<T, TResult> invoker = async (T arg, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, TResult> RegisterRpc<T1, T2, TResult>(Func<T1, T2, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, TResult> invoker = async (T1 arg1, T2 arg2, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, TResult> RegisterRpc<T1, T2, T3, TResult>(Func<T1, T2, T3, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, TResult> RegisterRpc<T1, T2, T3, T4, TResult>(Func<T1, T2, T3, T4, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, TResult> RegisterRpc<T1, T2, T3, T4, T5, TResult>(Func<T1, T2, T3, T4, T5, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, TResult>(Func<T1, T2, T3, T4, T5, T6, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, TResult>(Func<T1, T2, T3, T4, T5, T6, T7, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, TResult>(Func<T1, T2, T3, T4, T5, T6, T7, T8, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult>(Func<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult>(Func<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		ArrayFunc handler2 = (object?[] args) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], (T10)args[9]);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="returnType">The return type.</param>
	/// <param name="argTypes">The in-order list of argument types.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcArrayFuncInvoker RegisterRpc(ArrayFunc handler, Type returnType, Type[] argTypes, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (returnType == null)
		{
			throw new ArgumentNullException("returnType");
		}
		if (argTypes == null)
		{
			throw new ArgumentNullException("argTypes");
		}
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcEntry entry = null;
		RpcArrayFuncInvoker invoker = (object?[] args, RpcReceivers receivers) => entry.InvokeFunc(receivers, args);
		entry = new RpcEntry(this, invoker, handler, id, mode, streamIndex, accessibility, returnType, (Type[])argTypes.Clone());
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<TResult> RegisterRpc<TResult>(RpcFunc<TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler(info);
		RpcEntry entry = null;
		RpcFuncInvoker<TResult> invoker = async (RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T, TResult> RegisterRpc<T, TResult>(RpcFunc<T, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T)args[0], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T, TResult> invoker = async (T arg, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, TResult> RegisterRpc<T1, T2, TResult>(RpcFunc<T1, T2, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, TResult> invoker = async (T1 arg1, T2 arg2, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, TResult> RegisterRpc<T1, T2, T3, TResult>(RpcFunc<T1, T2, T3, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, TResult> RegisterRpc<T1, T2, T3, T4, TResult>(RpcFunc<T1, T2, T3, T4, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, TResult> RegisterRpc<T1, T2, T3, T4, T5, TResult>(RpcFunc<T1, T2, T3, T4, T5, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, TResult>(RpcFunc<T1, T2, T3, T4, T5, T6, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, TResult>(RpcFunc<T1, T2, T3, T4, T5, T6, T7, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, TResult>(RpcFunc<T1, T2, T3, T4, T5, T6, T7, T8, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult>(RpcFunc<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> RegisterRpc<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult>(RpcFunc<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> handler, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcArrayFunc handler2 = (object?[] args, RpcInfo info) => handler((T1)args[0], (T2)args[1], (T3)args[2], (T4)args[3], (T5)args[4], (T6)args[5], (T7)args[6], (T8)args[7], (T9)args[8], (T10)args[9], info);
		RpcEntry entry = null;
		RpcFuncInvoker<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, TResult> invoker = async (T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcReceivers receivers) => (TResult)(await entry.InvokeFunc(receivers, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10));
		entry = new RpcEntry(this, invoker, handler2, id, mode, streamIndex, accessibility, typeof(TResult), typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10));
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Registers a new remote procedure call.
	/// </summary>
	/// <param name="handler">The handler method called when the remote procedure call is received. May be null to register a send-only RPC.</param>
	/// <param name="returnType">The return type.</param>
	/// <param name="argTypes">The in-order list of argument types.</param>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	/// <param name="mode">How the remote procedure call is transmitted.</param>
	/// <param name="streamIndex">The index of the stream in which the RPC call is ordered.</param>
	/// <param name="accessibility">Which Messengers have the right to invoke the remote procedure call.</param>
	/// <returns>A delegate that can be called to make the remote procedure call.</returns>
	public RpcArrayFuncInvoker RegisterRpc(RpcArrayFunc handler, Type returnType, Type[] argTypes, string id, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (returnType == null)
		{
			throw new ArgumentNullException("returnType");
		}
		if (argTypes == null)
		{
			throw new ArgumentNullException("argTypes");
		}
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (IsRpcRegistered(id))
		{
			throw new InvalidOperationException("There is already an RPC registered with id " + id + ".");
		}
		RpcEntry entry = null;
		RpcArrayFuncInvoker invoker = (object?[] args, RpcReceivers receivers) => entry.InvokeFunc(receivers, args);
		entry = new RpcEntry(this, invoker, handler, id, mode, streamIndex, accessibility, returnType, (Type[])argTypes.Clone());
		_rpcEntries.Add(id, entry);
		_idsByInvoker.Add(invoker, id);
		return invoker;
	}

	/// <summary>
	/// Unregisters the specified remote procedure call.
	/// </summary>
	/// <param name="id">The identifier unique to the remote procedure call within this RpcManager.</param>
	public void UnregisterRpc(string id)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (!IsRpcRegistered(id))
		{
			throw new InvalidOperationException("The specified RPC id " + id + " is not currently registered.");
		}
		_rpcEntries[id].CancelAllAwaitingReturns();
		_rpcEntries.Remove(id);
	}

	/// <summary>
	/// Unregisters the specified remote procedure call.
	/// </summary>
	/// <param name="invoker">The invoker delegate used to invoke the remote procedure call.</param>
	public void UnregisterRpc(Delegate invoker)
	{
		if (!IsRpcRegistered(invoker))
		{
			throw new InvalidOperationException("The specified RPC is not currently registered.");
		}
		UnregisterRpc(_idsByInvoker[invoker]);
	}

	/// <summary>
	/// Unregisters all registered remote procedure calls.
	/// </summary>
	public void UnregisterAllRpcs()
	{
		foreach (RpcEntry entry in _rpcEntries.Values)
		{
			entry.CancelAllAwaitingReturns();
		}
		_rpcEntries.Clear();
	}

	/// <summary>
	/// Returns whether there is a remote procedure call registered with the specified unique identifier.
	/// </summary>
	public bool IsRpcRegistered(string id)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		return _rpcEntries.ContainsKey(id);
	}

	/// <summary>
	/// Returns whether the specified delegate is an invoker for a currently-registered remote procedure call.
	/// </summary>
	public bool IsRpcRegistered(Delegate invoker)
	{
		if ((object)invoker == null)
		{
			throw new ArgumentNullException("invoker");
		}
		return _idsByInvoker.ContainsKey(invoker);
	}

	/// <summary>
	/// Returns the invoker delegate associated with the specified unique RPC identifier.
	/// </summary>
	public Delegate GetRpcInvoker(string id)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		return _rpcEntries[id].Invoker;
	}

	/// <summary>
	/// Returns the unique RPC identifier associated with the specified invoker delegate.
	/// </summary>
	public string GetRpcID(Delegate invoker)
	{
		return _idsByInvoker[invoker];
	}

	/// <summary>
	/// Attempts to get the invoker associated with the specified unique RPC identifier.
	/// </summary>
	public bool TryGetRpcInvoker(string id, [MaybeNullWhen(false)] out Delegate invoker)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (_rpcEntries.TryGetValue(id, out RpcEntry entry))
		{
			invoker = entry.Invoker;
			return true;
		}
		invoker = null;
		return false;
	}

	/// <summary>
	/// Attempts to get the unique RPC identifier associated with the specified invoker delegate.
	/// </summary>
	public bool TryGetRpcID(Delegate invoker, [MaybeNullWhen(false)] out string id)
	{
		return _idsByInvoker.TryGetValue(invoker, out id);
	}

	/// <summary>
	/// Dynamically invokes the specified remote procedure call as a non-returning action for all receivers.
	/// This is much faster than calling the DynamicInvoke method on an invoker delegate.
	/// </summary>
	public void DynamicInvokeAction(string id, params object?[] args)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		if (!_rpcEntries.TryGetValue(id, out RpcEntry entry))
		{
			throw new InvalidOperationException("The specified RPC identifier " + id + " is not registered.");
		}
		entry.InvokeAction(RpcReceivers.All, args);
	}

	/// <summary>
	/// Dynamically invokes the specified remote procedure call as a non-returning action for the specified receivers.
	/// This is much faster than calling the DynamicInvoke method on an invoker delegate.
	/// </summary>
	public void DynamicInvokeActionFor(string id, RpcReceivers receivers, params object?[] args)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		if (!_rpcEntries.TryGetValue(id, out RpcEntry entry))
		{
			throw new InvalidOperationException("The specified RPC identifier " + id + " is not registered.");
		}
		entry.InvokeAction(receivers, args);
	}

	/// <summary>
	/// Dynamically invokes the specified remote procedure call as a returning function for all receivers.
	/// This is much faster than calling the DynamicInvoke method on an invoker delegate.
	/// </summary>
	public Task<object?> DynamicInvokeFunc(string id, params object?[] args)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		if (!_rpcEntries.TryGetValue(id, out RpcEntry entry))
		{
			throw new InvalidOperationException("The specified RPC identifier " + id + " is not registered.");
		}
		return entry.InvokeFunc(RpcReceivers.All, args);
	}

	/// <summary>
	/// Dynamically invokes the specified remote procedure call as a returning function for the specified receivers.
	/// This is much faster than calling the DynamicInvoke method on an invoker delegate.
	/// </summary>
	public Task<object?> DynamicInvokeFuncFor(string id, RpcReceivers receivers, params object?[] args)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		if (!_rpcEntries.TryGetValue(id, out RpcEntry entry))
		{
			throw new InvalidOperationException("The specified RPC identifier " + id + " is not registered.");
		}
		return entry.InvokeFunc(receivers, args);
	}

	/// <summary>
	/// Returns the identifier/invoker pairs of all remote procedure calls.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the identifier/invoker pairs of all remote procedure calls.
	/// </summary>
	public IEnumerator<KeyValuePair<string, Delegate>> GetEnumerator()
	{
		foreach (var (invoker, id) in _idsByInvoker)
		{
			yield return new KeyValuePair<string, Delegate>(id, invoker);
		}
	}

	/// <summary>
	/// Called when a message is received from the channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		if (Messenger == null)
		{
			throw new InvalidOperationException("Received a remote procedure call but there is no Messenger set.");
		}
		BinaryReader reader = e.Message.Data.GetReader();
		RpcHeader rpch = _aliases.Read(reader, e.Message.SenderID.Value);
		bool hasReturnID = (rpch.Flags & 0x80) != 0;
		int returnID = (hasReturnID ? reader.ReadInt32() : 0);
		int dataStart = (int)reader.BaseStream.Position;
		if (ShouldForward(rpch.Receivers))
		{
			Func<Connection, bool> connectionFilter = GetConnectionFilter(rpch.Receivers, rpch.SenderID);
			foreach (Connection c in Channel.Connections.Where(connectionFilter))
			{
				using MessageData data = MessageData.Alloc();
				BinaryWriter writer = data.GetWriter();
				TransmitMode newMode = e.Message.Mode;
				_aliases.Write(writer, rpch, c.TargetID, ref newMode);
				if (hasReturnID)
				{
					writer.Write(returnID);
				}
				writer.Write(e.Message.Data.GetStream(resetPosition: false).GetBuffer(), dataStart, e.Message.Data.Length - dataStart);
				Channel.SendMessageTo(data, c, newMode, e.Message.StreamIndex);
			}
		}
		if (ShouldReceive(rpch.Receivers) && _rpcEntries.TryGetValue(rpch.RpcID, out RpcEntry entry))
		{
			if (returnID == 0)
			{
				entry.ReceiveAction(reader, rpch.SenderID, e.Message.Mode);
			}
			else if (returnID > 0)
			{
				entry.ReceiveFunc(returnID, reader, rpch.SenderID, e.Message.Mode);
			}
			else
			{
				entry.ReceiveReturnValue(-returnID, reader);
			}
		}
	}

	/// <summary>
	/// Returns whether this manager should receive an RPC message.
	/// </summary>
	private bool ShouldReceive(RpcReceivers receivers)
	{
		switch (receivers.Mode)
		{
		case RpcReceivers.RpcMode.All:
		case RpcReceivers.RpcMode.Others:
			return true;
		case RpcReceivers.RpcMode.AllExcept:
		case RpcReceivers.RpcMode.OthersExcept:
			return receivers.MessengerID != Messenger.UniqueID;
		case RpcReceivers.RpcMode.Server:
			return IsServer;
		case RpcReceivers.RpcMode.Clients:
		case RpcReceivers.RpcMode.OtherClients:
			return !IsServer;
		case RpcReceivers.RpcMode.ClientsExcept:
		case RpcReceivers.RpcMode.OtherClientsExcept:
			if (!IsServer)
			{
				return receivers.MessengerID != Messenger.UniqueID;
			}
			return false;
		case RpcReceivers.RpcMode.Owner:
			return IsOwner;
		case RpcReceivers.RpcMode.Slaves:
		case RpcReceivers.RpcMode.OtherSlaves:
			return !IsOwner;
		case RpcReceivers.RpcMode.SlavesExcept:
		case RpcReceivers.RpcMode.OtherSlavesExcept:
			if (!IsOwner)
			{
				return receivers.MessengerID != Messenger.UniqueID;
			}
			return false;
		case RpcReceivers.RpcMode.Single:
			return receivers.MessengerID == Messenger.UniqueID;
		default:
			return false;
		}
	}

	/// <summary>
	/// Returns whether this manager should forward an RPC message.
	/// </summary>
	private bool ShouldForward(RpcReceivers receivers)
	{
		if (!IsServer)
		{
			return false;
		}
		switch (receivers.Mode)
		{
		case RpcReceivers.RpcMode.All:
		case RpcReceivers.RpcMode.AllExcept:
		case RpcReceivers.RpcMode.Others:
		case RpcReceivers.RpcMode.OthersExcept:
		case RpcReceivers.RpcMode.Clients:
		case RpcReceivers.RpcMode.ClientsExcept:
		case RpcReceivers.RpcMode.OtherClients:
		case RpcReceivers.RpcMode.OtherClientsExcept:
		case RpcReceivers.RpcMode.Slaves:
		case RpcReceivers.RpcMode.SlavesExcept:
		case RpcReceivers.RpcMode.OtherSlaves:
		case RpcReceivers.RpcMode.OtherSlavesExcept:
			return true;
		case RpcReceivers.RpcMode.Owner:
			return !IsOwner;
		case RpcReceivers.RpcMode.Single:
			return receivers.MessengerID != Messenger.UniqueID;
		default:
			return false;
		}
	}

	/// <summary>
	/// Returns whether an RPC should be sent to itself.
	/// </summary>
	private bool ShouldSendToSelf(RpcReceivers receivers)
	{
		switch (receivers.Mode)
		{
		case RpcReceivers.RpcMode.All:
		case RpcReceivers.RpcMode.Self:
			return true;
		case RpcReceivers.RpcMode.AllExcept:
			return receivers.MessengerID != Messenger.UniqueID;
		case RpcReceivers.RpcMode.Server:
			return IsServer;
		case RpcReceivers.RpcMode.Clients:
			return !IsServer;
		case RpcReceivers.RpcMode.ClientsExcept:
			if (!IsServer)
			{
				return receivers.MessengerID != Messenger.UniqueID;
			}
			return false;
		case RpcReceivers.RpcMode.Owner:
			return IsOwner;
		case RpcReceivers.RpcMode.Slaves:
			return !IsOwner;
		case RpcReceivers.RpcMode.SlavesExcept:
			if (!IsOwner)
			{
				return receivers.MessengerID != Messenger.UniqueID;
			}
			return false;
		case RpcReceivers.RpcMode.Single:
			return receivers.MessengerID == Messenger.UniqueID;
		default:
			return false;
		}
	}

	/// <summary>
	/// Returns whether an RPC should be sent through the channel.
	/// </summary>
	private bool ShouldSendToChannel(RpcReceivers receivers)
	{
		if (Channel == null || Channel.Connections.None())
		{
			return false;
		}
		switch (receivers.Mode)
		{
		case RpcReceivers.RpcMode.All:
		case RpcReceivers.RpcMode.AllExcept:
		case RpcReceivers.RpcMode.Others:
		case RpcReceivers.RpcMode.OthersExcept:
		case RpcReceivers.RpcMode.Clients:
		case RpcReceivers.RpcMode.ClientsExcept:
		case RpcReceivers.RpcMode.OtherClients:
		case RpcReceivers.RpcMode.OtherClientsExcept:
		case RpcReceivers.RpcMode.Slaves:
		case RpcReceivers.RpcMode.SlavesExcept:
		case RpcReceivers.RpcMode.OtherSlaves:
		case RpcReceivers.RpcMode.OtherSlavesExcept:
			return true;
		case RpcReceivers.RpcMode.Server:
			return !IsServer;
		case RpcReceivers.RpcMode.Owner:
			return !IsOwner;
		case RpcReceivers.RpcMode.Single:
			return receivers.MessengerID != Messenger.UniqueID;
		default:
			return false;
		}
	}

	/// <summary>
	/// Returns the connection filter predicate used to filter outgoing RPC messages.
	/// </summary>
	private Func<Connection, bool> GetConnectionFilter(RpcReceivers receivers, MessengerID senderID)
	{
		if (!IsServer)
		{
			return (Connection c) => true;
		}
		switch (receivers.Mode)
		{
		case RpcReceivers.RpcMode.AllExcept:
		case RpcReceivers.RpcMode.OthersExcept:
		case RpcReceivers.RpcMode.ClientsExcept:
		case RpcReceivers.RpcMode.OtherClientsExcept:
			return (Connection c) => c.TargetID != senderID && c.TargetID != receivers.MessengerID;
		case RpcReceivers.RpcMode.Owner:
			return (Connection c) => c.TargetID == OwnerID.Value;
		case RpcReceivers.RpcMode.Slaves:
		case RpcReceivers.RpcMode.OtherSlaves:
			return (Connection c) =>
			{
				if (c.TargetID != senderID)
				{
					MessengerID targetID = c.TargetID;
					MessengerID? ownerID = OwnerID;
					return targetID != ownerID;
				}
				return false;
			};
		case RpcReceivers.RpcMode.SlavesExcept:
		case RpcReceivers.RpcMode.OtherSlavesExcept:
			return (Connection c) =>
			{
				if (c.TargetID != senderID)
				{
					MessengerID targetID = c.TargetID;
					MessengerID? ownerID = OwnerID;
					if (targetID != ownerID)
					{
						return c.TargetID != receivers.MessengerID;
					}
				}
				return false;
			};
		case RpcReceivers.RpcMode.Single:
			return (Connection c) => c.TargetID == receivers.MessengerID;
		default:
			return (Connection c) => c.TargetID != senderID;
		}
	}

	/// <summary>
	/// Reads an RpcHeader from the specified BinaryReader.
	/// </summary>
	private static RpcHeader ReadRpcHeader(BinaryReader reader)
	{
		RpcHeader ret = default;
		ret.SenderID = reader.ReadMessengerID();
		ret.RpcID = reader.ReadString();
		ret.Receivers = new RpcReceivers(reader, out ret.Flags);
		return ret;
	}

	/// <summary>
	/// Writes the specified RpcHeader to a BinaryWriter.
	/// </summary>
	private static void WriteRpcHeader(BinaryWriter writer, RpcHeader header)
	{
		writer.Write(header.SenderID);
		writer.Write(header.RpcID);
		header.Receivers.WriteTo(writer, header.Flags);
	}
}
