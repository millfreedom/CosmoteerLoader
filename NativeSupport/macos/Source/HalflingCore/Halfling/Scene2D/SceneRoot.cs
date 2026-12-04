using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Async;
using Halfling.Audio;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Physics2D.Dynamics;
using Halfling.Scene2D.Collision;
using Halfling.Serialization.Binary;
using Halfling.Timing;

namespace Halfling.Scene2D;

/// <summary>
/// The root node of any renderable scene.
/// </summary>
/// <remarks>
/// Reading the state of the scene graph is always thread safe as long as there are no concurrent modifying threads.
/// Subscribing to and unsubscribing from events is also thread-safe.
/// Some methods are thread-safe as documented.
/// </remarks>
public class SceneRoot : SceneNode
{
	private readonly BucketList<(IRenderableSceneObject Obj, int Hash)> _renderBuckets = new BucketList<(IRenderableSceneObject, int)>();

	private readonly ConcurrentQueue<(SceneDrawCallback Callback, object? Data)> _preDrawCallbacks = new ConcurrentQueue<(SceneDrawCallback, object)>();

	private readonly ConcurrentQueue<(SceneDrawCallback Callback, object? Data)> _postDrawCallbacks = new ConcurrentQueue<(SceneDrawCallback, object)>();

	private readonly List<Geo<IRenderableSceneObject, Rect>> _tempRenderables = new List<Geo<IRenderableSceneObject, Rect>>();

	private IUpdateableSceneObject[] _copiedUpdateables = new IUpdateableSceneObject[100];

	private readonly ConcurrentQueue<(SceneUpdateCallback Callback, object? Data)> _preUpdateCallbacks = new ConcurrentQueue<(SceneUpdateCallback, object)>();

	private readonly ConcurrentQueue<(SceneUpdateCallback Callback, object? Data)> _postUpdateCallbacks = new ConcurrentQueue<(SceneUpdateCallback, object)>();

	private readonly Dictionary<int, CustomHandler<IUpdateableSceneObject>> _customUpdateBucketHandlers = new Dictionary<int, CustomHandler<IUpdateableSceneObject>>();

	private IFixedUpdateableSceneObject[] _copiedFixedUpdateables = new IFixedUpdateableSceneObject[100];

	private readonly ConcurrentQueue<(SceneFixedUpdateCallback Callback, object? Data)> _preFixedUpdateCallbacks = new ConcurrentQueue<(SceneFixedUpdateCallback, object)>();

	private readonly ConcurrentQueue<(SceneFixedUpdateCallback Callback, object? Data)> _postFixedUpdateCallbacks = new ConcurrentQueue<(SceneFixedUpdateCallback, object)>();

	private readonly Dictionary<int, CustomHandler<IFixedUpdateableSceneObject>> _customFixedUpdateBucketHandlers = new Dictionary<int, CustomHandler<IFixedUpdateableSceneObject>>();

	private IInputableSceneObject[] _copiedInputables = new IInputableSceneObject[100];

	private readonly ConcurrentQueue<(SceneInputCallback Callback, object? Data)> _preInputCallbacks = new ConcurrentQueue<(SceneInputCallback, object)>();

	private readonly ConcurrentQueue<(SceneInputCallback Callback, object? Data)> _postInputCallbacks = new ConcurrentQueue<(SceneInputCallback, object)>();

	private readonly Dictionary<int, CustomHandler<IInputableSceneObject>> _customInputBucketHandlers = new Dictionary<int, CustomHandler<IInputableSceneObject>>();

	private readonly UntilValueTaskQueue<int> _inputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterInputTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _drawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterDrawTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _updateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _fixedUpdateTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterFixedUpdateTasks = new UntilValueTaskQueue<int>();

	private IChannel? _stateChannel;

	private readonly Dictionary<MessengerID, SortedDictionary<int, ReadStateCallback>> _readStateCallbacks = new Dictionary<MessengerID, SortedDictionary<int, ReadStateCallback>>();

	private readonly SortedDictionary<int, WriteStateCallback> _writeStateCallbacks = new SortedDictionary<int, WriteStateCallback>();

	private readonly Dictionary<NetObjectID, object> _objectsByID = new Dictionary<NetObjectID, object>();

	private readonly Repeater _networkStateRepeater = new Repeater(0.05f, 0.05f);

	/// <summary>
	/// Gets or sets the thread that is allowed to modify the scene.
	/// </summary>
	public Thread? SceneThread { get; set; } = Thread.CurrentThread;

	/// <summary>
	/// Returns null. Setting a SceneRoot's OTParentNode property will throw an InvalidOperationException.
	/// </summary>
	public override SceneNode? Parent
	{
		get
		{
			return null;
		}
		set
		{
			throw new InvalidOperationException("Setting the OTParentNode of a SceneRoot is not allowed.");
		}
	}

	/// <summary>
	/// Returns true if this SceneRoot's SelfActive property is true.
	/// </summary>
	public override bool IsActive => SelfActive;

	/// <summary>
	/// Gets or sets the Clock that provides the current scene time. The clock will start at 0 when the scene is created
	/// and will only advance when the scene is updated.
	/// </summary>
	[Editable]
	public Clock Clock { get; set; } = new Clock();

	/// <summary>
	/// Gets the geometry container used to store objects to be rendered by this SceneRoot.
	/// This SceneRoot will search for any objects in BoundedRenderables currently within view and render them.
	/// </summary>
	public GeoTree<IRenderableSceneObject, Rect> BoundedRenderables { get; } = new GeoTree<IRenderableSceneObject, Rect>();

	/// <summary>
	/// Gets the list used to store objects that should always be rendered by this SceneRoot.
	/// Objects in this list are always considered to be in view and thus are not culled, saving CPU time.
	/// </summary>
	public List<IRenderableSceneObject> UnboundedRenderables { get; } = new List<IRenderableSceneObject>();

	/// <summary>
	/// Gets or sets a CustomRenderCuller delegate that, if not null, will be called after a renderable object
	/// passes frustum culling. If it returns true, the object will be rendered. If it returns false, the object
	/// will not be rendered.
	/// </summary>
	public CustomRenderCuller? CustomRenderCuller { get; set; }

	/// <summary>
	/// Gets the collection used to store objects to be updated by this SceneRoot.
	/// All objects in the scene will be updated each iteration.
	/// </summary>
	public BucketList<IUpdateableSceneObject> Updateables { get; } = new BucketList<IUpdateableSceneObject>();

	/// <summary>
	/// Gets the collection used to store objects to be updated at a fixed interval by this SceneRoot.
	/// All objects in the scene will be updated at a fixed frequency.
	/// </summary>
	public BucketList<IFixedUpdateableSceneObject> FixedUpdateables { get; } = new BucketList<IFixedUpdateableSceneObject>();

	/// <summary>
	/// Gets the collection used to store objects that will handle user input from this SceneRoot.
	/// </summary>
	public BucketList<IInputableSceneObject> Inputables { get; } = new BucketList<IInputableSceneObject>();

	/// <summary>
	/// Gets the default geometry container used to store collidees.
	/// </summary>
	public GeoTree<SceneCollidee, IBounded2DShape> Collidables { get; } = new GeoTree<SceneCollidee, IBounded2DShape>();

	/// <summary>
	/// Gets the FixedUpdater object used to govern when fixed-rate updates occur.
	/// </summary>
	[Editable]
	public FixedUpdater FixedUpdater { get; }

	/// <summary>
	/// Gets or sets the FarseerPhysics.Dynamics.World object that, if not null, is updated at a fixed rate.
	/// The default value is null.
	/// </summary>
	[Editable]
	public World? PhysicsWorld { get; set; }

	/// <summary>
	/// Gets or sets the fixed update bucket in which the PhysicsWorld, if any, is updated.
	/// The physics world will be updated before any other object in this bucket.
	/// The default bucket is 0.
	/// </summary>
	[Editable]
	public int PhysicsWorldBucket { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which sounds in this scene will be played by default (when they don't specify their own AudioGroup).
	/// If null and the sound doesn't specify its own AudioGroup, then the sound will be played in the AudioManager's DefaultAudioGroup.
	/// </summary>
	[Editable]
	public AudioGroup? DefaultAudioGroup { get; set; }

	/// <summary>
	/// Gets the Messenger object from and to which messages will be received and sent.
	/// </summary>
	[Editable]
	public Messenger? Messenger { get; private set; }

	/// <summary>
	/// Gets or sets the amount of time between each network state update is sent. The default is .05 seconds.
	/// </summary>
	[Editable]
	public Time NetworkStateInterval
	{
		get
		{
			return _networkStateRepeater.RepeatInterval;
		}
		set
		{
			_networkStateRepeater.InitialInterval = value;
			_networkStateRepeater.RepeatInterval = value;
		}
	}

	/// <summary>
	/// Gets the ChannelObjectIDSplitter that routes RPC calls to networked objects.
	/// </summary>
	[Editable]
	public ChannelObjectIDSplitter? RpcObjectsSplitter { get; private set; }

	/// <summary>
	/// Gets the BinarySerializer object used to serialize RPC arguments to binary.
	/// </summary>
	public BinarySerializer? RpcSerializer { get; private set; }

	/// <summary>
	/// Gets whether this scene should act as a server and forward RPC calls and state updates to connected clients.
	/// The actual forwarding is handled solely by the networked components and other objects that read this property.
	/// </summary>
	[Editable]
	public bool IsServer { get; private set; }

	/// <summary>
	/// Allows the names of the render buckets to be set.
	/// These names are mainly for development convenience and are used by the Profiler.
	/// </summary>
	public IDictionary<int, string> RenderBucketNames { get; } = new Dictionary<int, string>();

	/// <summary>
	/// Allows the names of the input buckets to be set.
	/// These names are mainly for development convenience and are used by the Profiler.
	/// </summary>
	public IDictionary<int, string> InputBucketNames { get; } = new Dictionary<int, string>();

	/// <summary>
	/// Allows the names of the update buckets to be set.
	/// These names are mainly for development convenience and are used by the Profiler.
	/// </summary>
	public IDictionary<int, string> UpdateBucketNames { get; } = new Dictionary<int, string>();

	/// <summary>
	/// Allows the names of the fixed update buckets to be set.
	/// These names are mainly for development convenience and are used by the Profiler.
	/// </summary>
	public IDictionary<int, string> FixedUpdateBucketNames { get; } = new Dictionary<int, string>();

	/// <summary>
	/// Invoked immediately before the scene is drawn to the screen.
	/// </summary>
	public event EventHandler<DrawEventArgs>? BeforeDraw;

	/// <summary>
	/// Invoked immediately after the scene is drawn to the screen.
	/// </summary>
	public event EventHandler<DrawEventArgs>? AfterDraw;

	/// <summary>
	/// Invoked immediately before the scene is updated.
	/// </summary>
	public event EventHandler<UpdateEventArgs>? BeforeUpdate;

	/// <summary>
	/// Invoked immediately after the scene is updated.
	/// </summary>
	public event EventHandler<UpdateEventArgs>? AfterUpdate;

	/// <summary>
	/// Invoked immediately before a fixed update occurs.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? BeforeFixedUpdate;

	/// <summary>
	/// Invoked immediately after a fixed update occurs.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? AfterFixedUpdate;

	/// <summary>
	/// Invoked immediately before the physics are updated.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? BeforePhysicsUpdate;

	/// <summary>
	/// Invoked immediately after the physics are updated.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? AfterPhysicsUpdate;

	/// <summary>
	/// Invoked immediately before an input occurs.
	/// </summary>
	public event EventHandler<InputEventArgs>? BeforeInput;

	/// <summary>
	/// Invoked immediately after an input occurs.
	/// </summary>
	public event EventHandler<InputEventArgs>? AfterInput;

	/// <summary>
	/// Invoked when networking has been initialized.
	/// </summary>
	public event EventHandler<EventArgs>? NetworkingInitialized;

	/// <summary>
	/// Creates a new, empty SceneRoot.
	/// </summary>
	/// <param name="fixedUpdateIntervalSeconds">The number of seconds between each fixed update event.</param>
	public SceneRoot(string name = "unnamed root", float fixedUpdateIntervalSeconds = 0.016666f)
		: base(name)
	{
		_root = this;
		FixedUpdater = new FixedUpdater(fixedUpdateIntervalSeconds);
	}

	/// <summary>
	/// Initializes the scene for networking.
	/// </summary>
	/// <param name="messenger">The Messenger object from and to which network messages will be received and sent at a fixed rate.</param>
	/// <param name="rpcChannel">The network channel through which RPC calls are transmitted.</param>
	/// <param name="rpcSerializer">The Serializer object used to serialize RPC arguments to binary.</param>
	/// <param name="isServer">
	/// Whether this scene should act as a server and forward RPC calls and state updates to connected clients.
	/// The actual forwarding is handled solely by the networked components and other objects that read this value.
	/// </param>
	public void InitializeNetworking(Messenger messenger, IChannel rpcChannel, IChannel stateChannel, BinarySerializer rpcSerializer, bool isServer)
	{
		if (messenger == null)
		{
			throw new ArgumentNullException("messenger");
		}
		if (rpcChannel == null)
		{
			throw new ArgumentNullException("rpcChannel");
		}
		if (stateChannel == null)
		{
			throw new ArgumentNullException("stateChannel");
		}
		if (rpcSerializer == null)
		{
			throw new ArgumentNullException("rpcSerializer");
		}
		Messenger = messenger;
		RpcObjectsSplitter = new ChannelObjectIDSplitter(rpcChannel, AliasSize.Bits16);
		if (isServer)
		{
			_stateChannel = new ChannelReflector(stateChannel, receiveLocally: true);
		}
		else
		{
			_stateChannel = stateChannel;
		}
		RpcSerializer = rpcSerializer;
		IsServer = isServer;
		Messenger.BeforeSendMessages += OnSendState;
		_stateChannel.MessageReceived += OnReceiveState;
		NetworkingInitialized?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers the specified delegate to be called when the state of the object should be read from the network.
	/// </summary>
	/// <param name="objectID">The unique identifier of the object whose state will be read.</param>
	/// <param name="callback">The delegate to call when the state should be read.</param>
	public void AddStateReader(NetObjectID objectID, ReadStateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (Messenger == null)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (Messenger.UniqueID != objectID.OwnerID)
		{
			if (!_readStateCallbacks.TryGetValue(objectID.OwnerID, out SortedDictionary<int, ReadStateCallback> callbacksForOwner))
			{
				_readStateCallbacks.Add(objectID.OwnerID, callbacksForOwner = new SortedDictionary<int, ReadStateCallback>());
			}
			callbacksForOwner.Add(objectID.ObjectIndex, callback);
		}
	}

	/// <summary>
	/// Unregisters the specified object so that its state will no longer be read from the network.
	/// </summary>
	/// <param name="objectID">The unique identifier of the object whose state will no longer be read.</param>
	public void RemoveStateReader(NetObjectID objectID)
	{
		if (Messenger == null)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (Messenger.UniqueID != objectID.OwnerID)
		{
			SortedDictionary<int, ReadStateCallback> callbacksForOwner = _readStateCallbacks[objectID.OwnerID];
			if (!callbacksForOwner.Remove(objectID.ObjectIndex))
			{
				throw new InvalidOperationException("The specified objectID was not registered.");
			}
			if (callbacksForOwner.Count == 0)
			{
				_readStateCallbacks.Remove(objectID.OwnerID);
			}
		}
	}

	/// <summary>
	/// Registers the specified delegate to be called when the state of the object should be written to the network.
	/// </summary>
	/// <param name="objectID">The unique identifier of the object whose state will be written.</param>
	/// <param name="callback">The delegate to call when the state should be written.</param>
	public void AddStateWriter(NetObjectID objectID, WriteStateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (Messenger == null)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (Messenger.UniqueID == objectID.OwnerID)
		{
			_writeStateCallbacks.Add(objectID.ObjectIndex, callback);
		}
	}

	/// <summary>
	/// Unregisters the specified object so that its state will no longer be written to the network.
	/// </summary>
	/// <param name="objectID">The unique identifier of the object whose state will no longer be written.</param>
	public void RemoveStateWriter(NetObjectID objectID)
	{
		if (Messenger == null)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (Messenger.UniqueID == objectID.OwnerID && !_writeStateCallbacks.Remove(objectID.ObjectIndex))
		{
			throw new InvalidOperationException("The specified objectID was not registered.");
		}
	}

	/// <summary>
	/// Registers the specified object with the specified ID so that it may be retrieved later by its ID.
	/// </summary>
	public void RegisterObjectID(NetObjectID id, object obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		_objectsByID.Add(id, obj);
	}

	/// <summary>
	/// Unregisters the object using the specified ID so that it may no longer be retrieved by its ID.
	/// </summary>
	public void UnregisterObjectID(NetObjectID id)
	{
		if (!_objectsByID.Remove(id))
		{
			throw new InvalidOperationException($"The specified object ID '{id}' was not registered and so could not be removed.");
		}
	}

	/// <summary>
	/// Returns the object that has been registered with the specified ID.
	/// </summary>
	public object GetObjectByID(NetObjectID id)
	{
		return _objectsByID[id];
	}

	/// <summary>
	/// Returns the object that has been registered with the specified ID.
	/// An InvalidOperationException will be thrown if the object does not match the specified type.
	/// </summary>
	public T GetObjectByID<T>(NetObjectID id)
	{
		object obj = _objectsByID[id];
		if (obj is T)
		{
			return (T)obj;
		}
		throw new InvalidOperationException($"Expected to retrieve object of type '{typeof(T)}' but found object of type '{obj.GetType()}");
	}

	/// <summary>
	/// Returns whether there is an object registered with the specified ID.
	/// </summary>
	public bool ContainsObjectWithID(NetObjectID id)
	{
		return _objectsByID.ContainsKey(id);
	}

	/// <summary>
	/// Attempts to retrieve the object registered with the specified ID.
	/// </summary>
	public bool TryGetObjectByID(NetObjectID id, [MaybeNullWhen(false)] out object obj)
	{
		return _objectsByID.TryGetValue(id, out obj);
	}

	/// <summary>
	/// Attempts to retrieve the object registered with the specified ID.
	/// An InvalidOperationException will be thrown if the object does not match the specified type.
	/// </summary>
	public bool TryGetObjectByID<T>(NetObjectID id, [MaybeNullWhen(false)] out T obj)
	{
		if (_objectsByID.TryGetValue(id, out object obj2))
		{
			if (obj2 is T t)
			{
				obj = t;
				return true;
			}
			throw new InvalidOperationException($"Expected to retrieve object of type '{typeof(T)}' but found object of type '{obj2.GetType()}");
		}
		obj = default;
		return false;
	}

	/// <summary>
	/// Before the next draw operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePreDrawCallback(SceneDrawCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preDrawCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// After the current or next draw operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePostDrawCallback(SceneDrawCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_postDrawCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// Before the next update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePreUpdateCallback(SceneUpdateCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preUpdateCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// After the current or next update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePostUpdateCallback(SceneUpdateCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_postUpdateCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// Before the next fixed update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePreFixedUpdateCallback(SceneFixedUpdateCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preFixedUpdateCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// After the current or next fixed update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePostFixedUpdateCallback(SceneFixedUpdateCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_postFixedUpdateCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// Before the next input operation, calls the specified delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePreInputCallback(SceneInputCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_preInputCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// After the current or next input operation, calls the specified delegate.
	/// This method is thread-safe.
	/// </summary>
	/// <param name="customData">An optional object that will be passed into the callback once it is called.</param>
	public void AddOneTimePostInputCallback(SceneInputCallback callback, object? customData = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_postInputCallbacks.Enqueue((callback, customData));
	}

	/// <summary>
	/// Draws this scene into the viewport.
	/// </summary>
	public virtual void Draw(SceneViewport viewport, SceneCamera camera, RotRect viewRect, uint renderMask)
	{
		App.Graphics.SetFloat(BuiltinShaderConstantIDs.GameTime, Clock.Time);
		BeforeDraw?.Invoke(this, new DrawEventArgs(viewport, camera, this, viewRect));
		_drawTasks.Value++;
		(SceneDrawCallback, object) callback;
		while (_preDrawCallbacks.TryDequeue(out callback))
		{
			callback.Item1(viewport, camera, this, viewRect, callback.Item2);
		}
		BoundedRenderables.FindIntersectsWithApproximate(viewRect, _tempRenderables, renderMask);
		for (int i = 0; i < _tempRenderables.Count; i++)
		{
			IRenderableSceneObject obj = _tempRenderables[i].Object;
			if (CustomRenderCuller == null || CustomRenderCuller(obj, _tempRenderables[i].Position))
			{
				_renderBuckets.Add(obj.RenderBucket, (obj, RuntimeHelpers.GetHashCode(obj)));
			}
		}
		_tempRenderables.Clear();
		for (int j = 0; j < UnboundedRenderables.Count; j++)
		{
			IRenderableSceneObject obj2 = UnboundedRenderables[j];
			if ((CustomRenderCuller == null || CustomRenderCuller(obj2, null)) && ((uint)(1 << obj2.RenderLayer) & renderMask) != 0)
			{
				_renderBuckets.Add(obj2.RenderBucket, (obj2, RuntimeHelpers.GetHashCode(obj2)));
			}
		}
		foreach (int bucket in _renderBuckets.Keys)
		{
			DrawForBucket(viewport, camera, viewRect, bucket);
		}
		_renderBuckets.Clear();
		_afterDrawTasks.Value++;
		AfterDraw?.Invoke(this, new DrawEventArgs(viewport, camera, this, viewRect));
		(SceneDrawCallback, object) callback2;
		while (_postDrawCallbacks.TryDequeue(out callback2))
		{
			callback2.Item1(viewport, camera, this, viewRect, callback2.Item2);
		}
	}

	/// <summary>
	/// Updates this scene's game logic.
	/// </summary>
	public virtual void Update()
	{
		AdvanceClockTime();
		DoFixedUpdates();
		BeforeUpdate?.Invoke(this, new UpdateEventArgs(this));
		_updateTasks.Value++;
		(SceneUpdateCallback, object) callback;
		while (_preUpdateCallbacks.TryDequeue(out callback))
		{
			callback.Item1(this, callback.Item2);
		}
		foreach (int bucket in Updateables.Keys)
		{
			UpdateForBucket(bucket);
		}
		_afterUpdateTasks.Value++;
		AfterUpdate?.Invoke(this, new UpdateEventArgs(this));
		(SceneUpdateCallback, object) callback2;
		while (_postUpdateCallbacks.TryDequeue(out callback2))
		{
			callback2.Item1(this, callback2.Item2);
		}
	}

	/// <summary>
	/// Allows this scene to handle user input.
	/// </summary>
	public virtual void Input(Vector2 worldMouseLoc, SceneViewport viewport)
	{
		BeforeInput?.Invoke(this, new InputEventArgs(worldMouseLoc, viewport, this));
		_inputTasks.Value++;
		(SceneInputCallback, object) callback;
		while (_preInputCallbacks.TryDequeue(out callback))
		{
			callback.Item1(worldMouseLoc, this, callback.Item2);
		}
		foreach (int bucket in Inputables.Keys)
		{
			InputForBucket(worldMouseLoc, viewport, bucket);
		}
		_afterInputTasks.Value++;
		AfterInput?.Invoke(this, new InputEventArgs(worldMouseLoc, viewport, this));
		(SceneInputCallback, object) callback2;
		while (_postInputCallbacks.TryDequeue(out callback2))
		{
			callback2.Item1(worldMouseLoc, this, callback2.Item2);
		}
	}

	/// <summary>
	/// Sets a custom function that will be used to update all of the objects in the specified bucket.
	/// Specify null to restore to the default behavior.
	/// </summary>
	public void SetCustomUpdateBucketHandler(int bucket, CustomHandler<IUpdateableSceneObject>? handler)
	{
		if (handler != null)
		{
			_customUpdateBucketHandlers[bucket] = handler;
		}
		else
		{
			_customUpdateBucketHandlers.Remove(bucket);
		}
	}

	/// <summary>
	/// Sets a custom function that will be used to fixed-update all of the objects in the specified bucket.
	/// Specify null to restore to the default behavior.
	/// </summary>
	public void SetCustomFixedUpdateBucketHandler(int bucket, CustomHandler<IFixedUpdateableSceneObject>? handler)
	{
		if (handler != null)
		{
			_customFixedUpdateBucketHandlers[bucket] = handler;
		}
		else
		{
			_customFixedUpdateBucketHandlers.Remove(bucket);
		}
	}

	/// <summary>
	/// Sets a custom function that will be used to input all of the objects in the specified bucket.
	/// Specify null to restore to the default behavior.
	/// </summary>
	public void SetCustomInputBucketHandler(int bucket, CustomHandler<IInputableSceneObject>? handler)
	{
		if (handler != null)
		{
			_customInputBucketHandlers[bucket] = handler;
		}
		else
		{
			_customInputBucketHandlers.Remove(bucket);
		}
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Input() calls are made.
	/// </summary>
	public Task UntilInput(int count = 1)
	{
		return _inputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Input() calls are made.
	/// </summary>
	public Task UntilAfterInput(int count = 1)
	{
		return _afterInputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Draw() calls are made.
	/// </summary>
	public Task UntilDraw(int count = 1)
	{
		return _drawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Draw() calls are made.
	/// </summary>
	public Task UntilAfterDraw(int count = 1)
	{
		return _afterDrawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Update() calls are made.
	/// </summary>
	public Task UntilUpdate(int count = 1)
	{
		return _updateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Update() calls are made.
	/// </summary>
	public Task UntilAfterUpdate(int count = 1)
	{
		return _afterUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of FixedUpdate() calls are made.
	/// </summary>
	public Task UntilFixedUpdate(int count = 1)
	{
		return _fixedUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of FixedUpdate() calls are made.
	/// </summary>
	public Task UntilAfterFixedUpdate(int count = 1)
	{
		return _afterFixedUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// On debug builds, triggers an assertion if the calling thread is not on the thread specified by the AssertedSceneThread property.
	/// </summary>
	[Conditional("DEBUG")]
	public void AssertOnSceneThread()
	{
	}

	/// <summary>
	/// Called every update to advance the scene clock's time.
	/// </summary>
	protected virtual void AdvanceClockTime()
	{
		Clock.Advance(App.Clock.DeltaTime);
	}

	/// <summary>
	/// Renders the specified bucket.
	/// </summary>
	protected virtual void DrawForBucket(SceneViewport viewport, SceneCamera camera, RotRect viewRect, int bucket)
	{
		List<(IRenderableSceneObject, int)> list = _renderBuckets.GetBucket(bucket);
		if (EnableDrawSort(bucket))
		{
			list.Sort(((IRenderableSceneObject Obj, int Hash) o1, (IRenderableSceneObject Obj, int Hash) o2) => o1.Hash - o2.Hash);
		}
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			list[i].Item1.Draw(viewport, camera, this, viewRect);
		}
	}

	/// <summary>
	/// Returns whether the specified bucket should be sorted by its object's hash codes before rendering.
	/// </summary>
	protected virtual bool EnableDrawSort(int bucket)
	{
		return true;
	}

	/// <summary>
	/// Runs an update for the specified bucket.
	/// </summary>
	protected virtual void UpdateForBucket(int bucket)
	{
		List<IUpdateableSceneObject> items = Updateables.GetBucket(bucket);
		int count = items.Count;
		Util.EnsureCapacity(ref _copiedUpdateables, count, keepData: false, 2f);
		items.CopyTo(_copiedUpdateables);
		if (_customUpdateBucketHandlers.TryGetValue(bucket, out CustomHandler<IUpdateableSceneObject> customHandler))
		{
			customHandler(bucket, _copiedUpdateables, 0, count);
		}
		else
		{
			for (int i = 0; i < count; i++)
			{
				_copiedUpdateables[i].Update(this);
			}
		}
		Array.Clear(_copiedUpdateables, 0, count);
	}

	/// <summary>
	/// Runs an input for the specified bucket.
	/// </summary>
	protected virtual void InputForBucket(Vector2 worldMouseLoc, SceneViewport viewport, int bucket)
	{
		List<IInputableSceneObject> items = Inputables.GetBucket(bucket);
		int count = items.Count;
		Util.EnsureCapacity(ref _copiedInputables, count, keepData: false, 2f);
		items.CopyTo(_copiedInputables);
		if (_customInputBucketHandlers.TryGetValue(bucket, out CustomHandler<IInputableSceneObject> customHandler))
		{
			customHandler(bucket, _copiedInputables, 0, count);
		}
		else
		{
			for (int i = 0; i < count; i++)
			{
				_copiedInputables[i].Input(worldMouseLoc, viewport, this);
			}
		}
		Array.Clear(_copiedInputables, 0, count);
	}

	/// <summary>
	/// Called by the Update() method to handle fixed-rate updates.
	/// </summary>
	protected virtual void DoFixedUpdates()
	{
		FixedUpdater.AccumulatedTime = Clock.Time;
		FixedUpdater.Advance(FixedUpdate);
	}

	/// <summary>
	/// Called once for every fixed update that occurs.
	/// </summary>
	protected virtual void FixedUpdate()
	{
		BeforeFixedUpdate?.Invoke(this, new FixedUpdateEventArgs(FixedUpdater, this));
		_fixedUpdateTasks.Value++;
		(SceneFixedUpdateCallback, object) callback;
		while (_preFixedUpdateCallbacks.TryDequeue(out callback))
		{
			callback.Item1(FixedUpdater, this, callback.Item2);
		}
		bool updatedPhysics = false;
		foreach (int bucket in FixedUpdateables.Keys)
		{
			if (!updatedPhysics && PhysicsWorld != null && bucket >= PhysicsWorldBucket)
			{
				UpdatePhysics();
				updatedPhysics = true;
			}
			if (FixedUpdateables.ContainsKey(bucket))
			{
				FixedUpdateForBucket(bucket);
			}
		}
		if (!updatedPhysics && PhysicsWorld != null)
		{
			UpdatePhysics();
		}
		_afterFixedUpdateTasks.Value++;
		AfterFixedUpdate?.Invoke(this, new FixedUpdateEventArgs(FixedUpdater, this));
		(SceneFixedUpdateCallback, object) callback2;
		while (_postFixedUpdateCallbacks.TryDequeue(out callback2))
		{
			callback2.Item1(FixedUpdater, this, callback2.Item2);
		}
	}

	/// <summary>
	/// Runs a fixed-update for the specified bucket.
	/// </summary>
	protected virtual void FixedUpdateForBucket(int bucket)
	{
		List<IFixedUpdateableSceneObject> items = FixedUpdateables.GetBucket(bucket);
		int count = items.Count;
		Util.EnsureCapacity(ref _copiedFixedUpdateables, count, keepData: false, 2f);
		items.CopyTo(_copiedFixedUpdateables);
		FixedUpdater.CurrentBucket = bucket;
		if (_customFixedUpdateBucketHandlers.TryGetValue(bucket, out CustomHandler<IFixedUpdateableSceneObject> customHandler))
		{
			customHandler(bucket, _copiedFixedUpdateables, 0, count);
		}
		else
		{
			for (int i = 0; i < count; i++)
			{
				_copiedFixedUpdateables[i].FixedUpdate(FixedUpdater, this);
			}
		}
		Array.Clear(_copiedFixedUpdateables, 0, count);
	}

	/// <summary>
	/// Called when the state of all state-persisted objects owned by the local Messenger should be sent.
	/// </summary>
	protected virtual void OnSendState(object? sender, EventArgs e)
	{
		if (!_networkStateRepeater.Tick(Messenger.ClockTime) || _writeStateCallbacks.Count <= 0)
		{
			return;
		}
		using MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		foreach (WriteStateCallback callback in _writeStateCallbacks.Values)
		{
			callback(writer);
		}
		_stateChannel.SendMessage(data, TransmitMode.Unreliable, 0);
	}

	/// <summary>
	/// Called when a state update has been received and the state of remotely-owned objects should be updated.
	/// </summary>
	protected virtual void OnReceiveState(object? sender, MessageReceivedEventArgs e)
	{
		MessengerID ownerID = e.Message.SenderID.Value;
		SortedDictionary<int, ReadStateCallback> callbacksForOwner = _readStateCallbacks[ownerID];
		BinaryReader reader = e.Message.Data.GetReader();
		foreach (ReadStateCallback callback in callbacksForOwner.Values)
		{
			callback(reader);
		}
	}

	/// <summary>
	/// Updates physics.
	/// </summary>
	protected virtual void UpdatePhysics()
	{
		BeforePhysicsUpdate?.Invoke(this, new FixedUpdateEventArgs(FixedUpdater, this));
		PhysicsWorld.Step((float)FixedUpdater.Interval);
		AfterPhysicsUpdate?.Invoke(this, new FixedUpdateEventArgs(FixedUpdater, this));
	}

	/// <summary>
	/// Gets the initial state for the _parentIsActive field.
	/// </summary>
	protected override bool GetInitParentIsActive()
	{
		return true;
	}

	/// <summary>
	/// Returns a new instance of this SceneNode whose properties, components, and children may be set to copy this SceneNode.
	/// </summary>
	protected override SceneNode GetNewCloneableInstance()
	{
		return new SceneRoot();
	}
}
