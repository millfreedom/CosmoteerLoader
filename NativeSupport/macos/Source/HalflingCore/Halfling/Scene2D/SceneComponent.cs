using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Async;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Timing;

namespace Halfling.Scene2D;

/// <summary>
/// Base class for behaviors that can be attached to nodes.
/// Contains protected Update, Draw, and Input methods that when overridden trigger the automatic insertion
/// of the object into the SceneRoot's Updateables, BoundedRenderables, and Inputables collections.
/// </summary>
/// <remarks>
/// Reading the state of the scene graph is always thread safe as long as there are no concurrent modifying threads.
/// Subscribing to and unsubscribing from events is also thread-safe.
/// Some methods are thread-safe as documented.
/// </remarks>
public abstract class SceneComponent : IRenderableSceneObject, IUpdateableSceneObject, IFixedUpdateableSceneObject, IInputableSceneObject, IComplexCloneable<SceneComponent>
{
	private class DrawFields
	{
		public int _renderBucket;

		public int _renderLayer;

		public int _needsReBound;

		public int? _curKey;

		public bool _renderingEnabled = true;

		public DrawCallback? _reBoundCallback;

		public DrawFieldsEx? _ex;

		public DrawFields(bool overridesGetRenderBounds)
		{
			if (!overridesGetRenderBounds)
			{
				_needsReBound = -1;
			}
		}
	}

	private class DrawFieldsEx
	{
		public List<DrawCallback>? _preSceneDrawCallbacksAdded;

		public List<DrawCallback>? _postSceneDrawCallbacksAdded;

		public List<DrawCallback>? _preDrawCallbacks;

		public List<DrawCallback>? _postDrawCallbacks;

		public SceneDrawCallback? _onScenePreDrawCallback;

		public SceneDrawCallback? _onScenePostDrawCallback;

		public UntilValueTaskQueue<int>? _drawTasks;

		public UntilValueTaskQueue<int>? _afterDrawTasks;
	}

	private class UpdateFields
	{
		public int _updateBucket;

		public int? _curUpdateBucket;

		public bool _updatingEnabled = true;

		public UpdateFieldsEx? _ex;
	}

	private class UpdateFieldsEx
	{
		public List<UpdateCallback>? _preSceneUpdateCallbacksAdded;

		public List<UpdateCallback>? _postSceneUpdateCallbacksAdded;

		public List<UpdateCallback>? _preUpdateCallbacks;

		public List<UpdateCallback>? _postUpdateCallbacks;

		public SceneUpdateCallback? _onScenePreUpdateCallback;

		public SceneUpdateCallback? _onScenePostUpdateCallback;

		public UntilValueTaskQueue<int>? _updateTasks;

		public UntilValueTaskQueue<int>? _afterUpdateTasks;
	}

	private class FixedUpdateFields
	{
		public int _fixedUpdateBucket;

		public int? _curFixedUpdateBucket;

		public bool _fixedUpdatingEnabled = true;

		public FixedUpdateFieldsEx? _ex;
	}

	private class FixedUpdateFieldsEx
	{
		public List<FixedUpdateCallback>? _preSceneFixedUpdateCallbacksAdded;

		public List<FixedUpdateCallback>? _postSceneFixedUpdateCallbacksAdded;

		public List<FixedUpdateCallback>? _preFixedUpdateCallbacks;

		public List<FixedUpdateCallback>? _postFixedUpdateCallbacks;

		public SceneFixedUpdateCallback? _onScenePreFixedUpdateCallback;

		public SceneFixedUpdateCallback? _onScenePostFixedUpdateCallback;

		public UntilValueTaskQueue<int>? _fixedUpdateTasks;

		public UntilValueTaskQueue<int>? _afterFixedUpdateTasks;
	}

	private class InputFields
	{
		public int _inputBucket;

		public int? _curInputBucket;

		public bool _inputingEnabled = true;

		public InputFieldsEx? _ex;
	}

	private class InputFieldsEx
	{
		public List<InputCallback>? _preSceneInputCallbacksAdded;

		public List<InputCallback>? _postSceneInputCallbacksAdded;

		public List<InputCallback>? _preInputCallbacks;

		public List<InputCallback>? _postInputCallbacks;

		public SceneInputCallback? _onScenePreInputCallback;

		public SceneInputCallback? _onScenePostInputCallback;

		public UntilValueTaskQueue<int>? _inputTasks;

		public UntilValueTaskQueue<int>? _afterInputTasks;
	}

	private delegate void DrawDelegate(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect);

	private delegate Rect? GetRenderBoundsDelegate(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect);

	private delegate void UpdateDelegate(SceneRoot root);

	private delegate void FixedUpdateDelegate(FixedUpdater fixedUpdater, SceneRoot root);

	private delegate void InputDelegate(Vector2 mouseWorldLoc, SceneViewport viewport, SceneRoot root);

	public delegate void DrawCallback(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect);

	public delegate void UpdateCallback(SceneRoot root);

	public delegate void FixedUpdateCallback(FixedUpdater fixedUpdater, SceneRoot root);

	public delegate void InputCallback(Vector2 worldMouseLoc, SceneRoot root);

	/// <summary>
	/// Stores information about what methods a particular component type overrides.
	/// </summary>
	private class OverrideInfo
	{
		public bool OverridesDraw;

		public bool OverridesUpdate;

		public bool OverridesFixedUpdate;

		public bool OverridesInput;

		public bool OverridesGetRenderBounds;
	}

	private static readonly Dictionary<Type, OverrideInfo> s_overrideInfos = new Dictionary<Type, OverrideInfo>();

	internal SceneNode? _node;

	private bool _nodeIsActive;

	private DrawFields? _drawFields;

	private UpdateFields? _updateFields;

	private FixedUpdateFields? _fuFields;

	private InputFields? _inputFields;

	protected SparseEventManager _events;

	private static readonly SparseEventKey E_ATTACHING = new SparseEventKey();

	private static readonly SparseEventKey E_ATTACHED = new SparseEventKey();

	private static readonly SparseEventKey E_DETACHING = new SparseEventKey();

	private static readonly SparseEventKey E_DETACHED = new SparseEventKey();

	private static readonly SparseEventKey E_ACTIVATED = new SparseEventKey();

	private static readonly SparseEventKey E_DEACTIVATED = new SparseEventKey();

	private static readonly SparseEventKey E_BEFORE_DRAW = new SparseEventKey();

	private static readonly SparseEventKey E_AFTER_DRAW = new SparseEventKey();

	private static readonly SparseEventKey E_BEFORE_UPDATE = new SparseEventKey();

	private static readonly SparseEventKey E_AFTER_UPDATE = new SparseEventKey();

	private static readonly SparseEventKey E_BEFORE_FIXED_UPDATE = new SparseEventKey();

	private static readonly SparseEventKey E_AFTER_FIXED_UPDATE = new SparseEventKey();

	private static readonly SparseEventKey E_BEFORE_INPUT = new SparseEventKey();

	private static readonly SparseEventKey E_AFTER_INPUT = new SparseEventKey();

	/// <summary>
	/// Gets whether this component is currently activated, which is only true
	/// if its SelfActive property is true, it has a node, and its node's IsActive property is true.
	/// </summary>
	[MemberNotNullWhen(true, "Node")]
	[MemberNotNullWhen(true, "_node")]
	[MemberNotNullWhen(true, "ParentNode")]
	[MemberNotNullWhen(true, "RootNode")]
	public bool IsActive
	{
		[MemberNotNullWhen(true, "Node")]
		[MemberNotNullWhen(true, "_node")]
		[MemberNotNullWhen(true, "ParentNode")]
		[MemberNotNullWhen(true, "RootNode")]
		get
		{
			if (_nodeIsActive)
			{
				return SelfActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether this component is itself set to be active. This component's IsActive property
	/// will only be true if its SelfActive property is true, it has a node,
	/// and its node's IsActive property is true.
	/// </summary>
	public bool SelfActive
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (_nodeIsActive)
			{
				if (value)
				{
					InvokeActivated();
				}
				else
				{
					InvokeDeactivated();
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets the node to which this component is attached.
	/// </summary>
	public SceneNode? Node
	{
		get
		{
			return _node;
		}
		set
		{
			if (_node != value)
			{
				_node?.Components.Remove(this);
				value?.Components.Add(this);
			}
		}
	}

	/// <summary>
	/// If this component is attached to a node, gets that node's parent, if any.
	/// Otherwise returns null.
	/// </summary>
	public SceneNode? ParentNode => Node?.Parent;

	/// <summary>
	/// If this component is attached to a node, gets the root node of the entire scene, if any.
	/// Otherwise returns null.
	/// </summary>
	public SceneRoot? RootNode => Node?.Root;

	/// <summary>
	/// Gets or sets the ordered bucket in which this component is rendered.
	/// This will throw an exception if this component does not override its protected Draw method.
	/// </summary>
	protected int RenderBucket
	{
		get
		{
			return (_drawFields ?? throw new InvalidOperationException("Attempting to get the RenderBucket property of a component that does not override its Draw method."))._renderBucket;
		}
		set
		{
			if (!OverridesDraw)
			{
				throw new InvalidOperationException("Attempting to set the RenderBucket property of a component that does not override its Draw method.");
			}
			_drawFields._renderBucket = value;
		}
	}

	/// <summary>
	/// Gets or sets the layer used to determine whether this component is rendered.
	/// This will throw an exception if this component does not override its protected Draw method.
	/// </summary>
	protected int RenderLayer
	{
		get
		{
			return (_drawFields ?? throw new InvalidOperationException("Attempting to get the RenderLayer property of a component that does not override its Draw method."))._renderLayer;
		}
		set
		{
			if (!OverridesDraw)
			{
				throw new InvalidOperationException("Attempting to set the RenderLayer property of a component that does not override its Draw method.");
			}
			if (value < 0 || value > 31)
			{
				throw new ArgumentOutOfRangeException("value", "The specified render layer must be between 0 and 31, inclusive.");
			}
			if (value != _drawFields._renderLayer)
			{
				_drawFields._renderLayer = value;
				if (IsRenderBounded)
				{
					SetNeedsReBound();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this component will be rendered by the SceneRoot.
	/// Enabling this will throw an exception if this component does not override its protected Draw method.
	/// </summary>
	protected bool RenderingEnabled
	{
		get
		{
			return _drawFields?._renderingEnabled ?? false;
		}
		set
		{
			if (!OverridesDraw)
			{
				if (value)
				{
					throw new InvalidOperationException("Attempting to enable rendering of a component that does not override its Draw method.");
				}
			}
			else
			{
				if (value == _drawFields._renderingEnabled)
				{
					return;
				}
				_drawFields._renderingEnabled = value;
				if (IsRenderBounded)
				{
					SetNeedsReBound();
				}
				else if (IsActive)
				{
					if (value)
					{
						RootNode.UnboundedRenderables.Add(this);
					}
					else
					{
						RootNode.UnboundedRenderables.Remove(this);
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which this component is updated.
	/// This will throw an exception if this component does not override its protected Update method.
	/// </summary>
	protected int UpdateBucket
	{
		get
		{
			return (_updateFields ?? throw new InvalidOperationException("Attempting to get the UpdateBucket property of a component that does not override its Update method."))._updateBucket;
		}
		set
		{
			if (!OverridesUpdate)
			{
				throw new InvalidOperationException("Attempting to set the UpdateBucket property of a component that does not override its Update method.");
			}
			if (value != _updateFields._updateBucket)
			{
				_updateFields._updateBucket = value;
				ReAddUpdate();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this component's Update method will be called by the SceneRoot.
	/// Enabling this will throw an exception if this component does not override its protected Update method.
	/// </summary>
	protected bool UpdatingEnabled
	{
		get
		{
			return _updateFields?._updatingEnabled ?? false;
		}
		set
		{
			if (!OverridesUpdate)
			{
				if (value)
				{
					throw new InvalidOperationException("Attempting to enable updating of a component that does not override its Update method.");
				}
			}
			else if (value != _updateFields._updatingEnabled)
			{
				_updateFields._updatingEnabled = value;
				ReAddUpdate();
			}
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which this component is updated at a fixed interval.
	/// This will throw an exception if this component does not override its protected FixedUpdate method.
	/// </summary>
	protected int FixedUpdateBucket
	{
		get
		{
			return (_fuFields ?? throw new InvalidOperationException("Attempting to get the FixedUpdateBucket property of a component that does not override its FixedUpdate method."))._fixedUpdateBucket;
		}
		set
		{
			if (!OverridesFixedUpdate)
			{
				throw new InvalidOperationException("Attempting to set the FixedUpdateBucket property of a component that does not override its FixedUpdate method.");
			}
			if (value != _fuFields._fixedUpdateBucket)
			{
				_fuFields._fixedUpdateBucket = value;
				ReAddFixedUpdate();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this component's FixedUpdate method will be called by the SceneRoot.
	/// Enabling this will throw an exception if this component does not override its protected FixedUpdate method.
	/// </summary>
	protected bool FixedUpdatingEnabled
	{
		get
		{
			return _fuFields?._fixedUpdatingEnabled ?? false;
		}
		set
		{
			if (!OverridesFixedUpdate)
			{
				if (value)
				{
					throw new InvalidOperationException("Attempting to enable fixed updating of a component that does not override its FixedUpdate method.");
				}
			}
			else if (value != _fuFields._fixedUpdatingEnabled)
			{
				_fuFields._fixedUpdatingEnabled = value;
				ReAddFixedUpdate();
			}
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which this component handles user input.
	/// This will throw an exception if this component does not override its protected Input method.
	/// </summary>
	protected int InputBucket
	{
		get
		{
			return (_inputFields ?? throw new InvalidOperationException("Attempting to get the InputBucket property of a component that does not override its Input method."))._inputBucket;
		}
		set
		{
			if (!OverridesInput)
			{
				throw new InvalidOperationException("Attempting to set the InputBucket property of a component that does not override its Input method.");
			}
			if (value != _inputFields._inputBucket)
			{
				_inputFields._inputBucket = value;
				ReAddInput();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this component's Input method will be called by the SceneRoot.
	/// Enabling this will throw an exception if this component does not override its protected Input method.
	/// </summary>
	protected bool InputingEnabled
	{
		get
		{
			return _inputFields?._inputingEnabled ?? false;
		}
		set
		{
			if (!OverridesInput)
			{
				if (value)
				{
					throw new InvalidOperationException("Attempting to enable inputing of a component that does not override its Input method.");
				}
			}
			else if (value != _inputFields._inputingEnabled)
			{
				_inputFields._inputingEnabled = value;
				ReAddInput();
			}
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected Draw method.
	/// </summary>
	[MemberNotNullWhen(true, "_drawFields")]
	public bool OverridesDraw
	{
		[MemberNotNullWhen(true, "_drawFields")]
		get
		{
			return _drawFields != null;
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected Update method.
	/// </summary>
	[MemberNotNullWhen(true, "_updateFields")]
	public bool OverridesUpdate
	{
		[MemberNotNullWhen(true, "_updateFields")]
		get
		{
			return _updateFields != null;
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected FixedUpdate method.
	/// </summary>
	[MemberNotNullWhen(true, "_fuFields")]
	public bool OverridesFixedUpdate
	{
		[MemberNotNullWhen(true, "_fuFields")]
		get
		{
			return _fuFields != null;
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected Input method.
	/// </summary>
	[MemberNotNullWhen(true, "_inputFields")]
	public bool OverridesInput
	{
		[MemberNotNullWhen(true, "_inputFields")]
		get
		{
			return _inputFields != null;
		}
	}

	/// <summary>
	/// Gets whether this component overrides its protected Draw method and it is bounded by overriding its protected GetRenderBounds method.
	/// </summary>
	[MemberNotNullWhen(true, "_drawFields")]
	public bool IsRenderBounded
	{
		[MemberNotNullWhen(true, "_drawFields")]
		get
		{
			DrawFields drawFields = _drawFields;
			if (drawFields != null)
			{
				return drawFields._needsReBound >= 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the ordered bucket in which this object is rendered.
	/// </summary>
	int IRenderableSceneObject.RenderBucket => RenderBucket;

	/// <summary>
	/// Gets or the layer used to determine whether this object is rendered.
	/// </summary>
	int IRenderableSceneObject.RenderLayer => RenderLayer;

	/// <summary>
	/// Invoked when this component is about to be attached to a node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Attaching
	{
		add
		{
			_events.Add(E_ATTACHING, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ATTACHING, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this component has been attached to a node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Attached
	{
		add
		{
			_events.Add(E_ATTACHED, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ATTACHED, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this component is about to be detached from a node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Detaching
	{
		add
		{
			_events.Add(E_DETACHING, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DETACHING, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this component has been detached from a node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Detached
	{
		add
		{
			_events.Add(E_DETACHED, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DETACHED, value, (EventHandler<NodeEventArgs>? cur, EventHandler<NodeEventArgs> h) => (EventHandler<NodeEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this component's IsActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? Activated
	{
		add
		{
			_events.Add(E_ACTIVATED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ACTIVATED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this component's IsActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated
	{
		add
		{
			_events.Add(E_DEACTIVATED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DEACTIVATED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately before this component draws itself to the screen.
	/// Subscribing to this event will throw an exception if this component does not override its protected Draw method.
	/// </summary>
	public event EventHandler<DrawEventArgs>? BeforeDraw
	{
		add
		{
			if (!OverridesDraw)
			{
				throw new InvalidOperationException("Attempting to subscribe to the BeforeDraw event of a component that does not override its Draw method.");
			}
			_events.Add(E_BEFORE_DRAW, value, (EventHandler<DrawEventArgs>? cur, EventHandler<DrawEventArgs> h) => (EventHandler<DrawEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		}
		remove
		{
			_events.Remove(E_BEFORE_DRAW, value, (EventHandler<DrawEventArgs>? cur, EventHandler<DrawEventArgs> h) => (EventHandler<DrawEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately after this component draws itself to the screen.
	/// Subscribing to this event will throw an exception if this component does not override its protected Draw method.
	/// </summary>
	public event EventHandler<DrawEventArgs>? AfterDraw
	{
		add
		{
			if (!OverridesDraw)
			{
				throw new InvalidOperationException("Attempting to subscribe to the AfterDraw event of a component that does not override its Draw method.");
			}
			_events.Add(E_AFTER_DRAW, value, (EventHandler<DrawEventArgs>? cur, EventHandler<DrawEventArgs> h) => (EventHandler<DrawEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		}
		remove
		{
			_events.Remove(E_AFTER_DRAW, value, (EventHandler<DrawEventArgs>? cur, EventHandler<DrawEventArgs> h) => (EventHandler<DrawEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately before this component updates itself.
	/// Subscribing to this event will throw an exception if this component does not override its protected Update method.
	/// </summary>
	public event EventHandler<UpdateEventArgs>? BeforeUpdate
	{
		add
		{
			if (!OverridesUpdate)
			{
				throw new InvalidOperationException("Attempting to subscribe to the BeforeUpdate event of a component that does not override its Update method.");
			}
			_events.Add(E_BEFORE_UPDATE, value, (EventHandler<UpdateEventArgs>? cur, EventHandler<UpdateEventArgs> h) => (EventHandler<UpdateEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		}
		remove
		{
			_events.Remove(E_BEFORE_UPDATE, value, (EventHandler<UpdateEventArgs>? cur, EventHandler<UpdateEventArgs> h) => (EventHandler<UpdateEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately after this component updates itself.
	/// Subscribing to this event will throw an exception if this component does not override its protected Update method.
	/// </summary>
	public event EventHandler<UpdateEventArgs>? AfterUpdate
	{
		add
		{
			if (!OverridesUpdate)
			{
				throw new InvalidOperationException("Attempting to subscribe to the AfterUpdate event of a component that does not override its Update method.");
			}
			_events.Add(E_AFTER_UPDATE, value, (EventHandler<UpdateEventArgs>? cur, EventHandler<UpdateEventArgs> h) => (EventHandler<UpdateEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		}
		remove
		{
			_events.Remove(E_AFTER_UPDATE, value, (EventHandler<UpdateEventArgs>? cur, EventHandler<UpdateEventArgs> h) => (EventHandler<UpdateEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately before this component updates itself at a fixed interval.
	/// Subscribing to this event will throw an exception if this component does not override its protected FixedUpdate method.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? BeforeFixedUpdate
	{
		add
		{
			if (!OverridesFixedUpdate)
			{
				throw new InvalidOperationException("Attempting to subscribe to the BeforeFixedUpdate event of a component that does not override its FixedUpdate method.");
			}
			_events.Add(E_BEFORE_FIXED_UPDATE, value, (EventHandler<FixedUpdateEventArgs>? cur, EventHandler<FixedUpdateEventArgs> h) => (EventHandler<FixedUpdateEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		}
		remove
		{
			_events.Remove(E_BEFORE_FIXED_UPDATE, value, (EventHandler<FixedUpdateEventArgs>? cur, EventHandler<FixedUpdateEventArgs> h) => (EventHandler<FixedUpdateEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately after this component updates itself at a fixed interval.
	/// Subscribing to this event will throw an exception if this component does not override its protected FixedUpdate method.
	/// </summary>
	public event EventHandler<FixedUpdateEventArgs>? AfterFixedUpdate
	{
		add
		{
			if (!OverridesFixedUpdate)
			{
				throw new InvalidOperationException("Attempting to subscribe to the AfterFixedUpdate event of a component that does not override its FixedUpdate method.");
			}
			_events.Add(E_AFTER_FIXED_UPDATE, value, (EventHandler<FixedUpdateEventArgs>? cur, EventHandler<FixedUpdateEventArgs> h) => (EventHandler<FixedUpdateEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		}
		remove
		{
			_events.Remove(E_AFTER_FIXED_UPDATE, value, (EventHandler<FixedUpdateEventArgs>? cur, EventHandler<FixedUpdateEventArgs> h) => (EventHandler<FixedUpdateEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately before this component handles user input.
	/// Subscribing to this event will throw an exception if this component does not override its protected Input method.
	/// </summary>
	public event EventHandler<InputEventArgs>? BeforeInput
	{
		add
		{
			if (!OverridesInput)
			{
				throw new InvalidOperationException("Attempting to subscribe to the BeforeInput event of a component that does not override its Input method.");
			}
			_events.Add(E_BEFORE_INPUT, value, (EventHandler<InputEventArgs>? cur, EventHandler<InputEventArgs> h) => (EventHandler<InputEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		}
		remove
		{
			_events.Remove(E_BEFORE_INPUT, value, (EventHandler<InputEventArgs>? cur, EventHandler<InputEventArgs> h) => (EventHandler<InputEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked immediately after this component handles user input.
	/// Subscribing to this event will throw an exception if this component does not override its protected Input method.
	/// </summary>
	public event EventHandler<InputEventArgs>? AfterInput
	{
		add
		{
			if (!OverridesInput)
			{
				throw new InvalidOperationException("Attempting to subscribe to the AfterInput event of a component that does not override its Input method.");
			}
			_events.Add(E_AFTER_INPUT, value, (EventHandler<InputEventArgs>? cur, EventHandler<InputEventArgs> h) => (EventHandler<InputEventArgs>)Delegate.Combine(cur, h));
			LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		}
		remove
		{
			_events.Remove(E_AFTER_INPUT, value, (EventHandler<InputEventArgs>? cur, EventHandler<InputEventArgs> h) => (EventHandler<InputEventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Initializes a new Component.
	/// </summary>
	protected SceneComponent()
	{
		OverrideInfo info = GetOverrideInfo();
		if (info.OverridesDraw)
		{
			_drawFields = new DrawFields(info.OverridesGetRenderBounds);
		}
		if (info.OverridesUpdate)
		{
			_updateFields = new UpdateFields();
		}
		if (info.OverridesFixedUpdate)
		{
			_fuFields = new FixedUpdateFields();
		}
		if (info.OverridesInput)
		{
			_inputFields = new InputFields();
		}
	}

	/// <summary>
	/// Creates a new SceneComponent that is a copy of the current SceneComponent.
	/// The component will be identical to this SceneComponent except that it will not be attached to any node.
	/// Some component sub-types may not be cloneable, in which case an exception will be thrown.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	public SceneComponent Clone(IDictionary<object, object> clones)
	{
		if (clones == null)
		{
			throw new ArgumentNullException("clones");
		}
		if (clones.TryGetValue(this, out object existingClone))
		{
			return (SceneComponent)existingClone;
		}
		SceneComponent clone = GetClone(clones);
		clone.SelfActive = SelfActive;
		if (OverridesUpdate)
		{
			clone.UpdateBucket = UpdateBucket;
			clone.UpdatingEnabled = UpdatingEnabled;
		}
		if (OverridesFixedUpdate)
		{
			clone.FixedUpdateBucket = FixedUpdateBucket;
			clone.FixedUpdatingEnabled = FixedUpdatingEnabled;
		}
		if (OverridesDraw)
		{
			clone.RenderBucket = RenderBucket;
			clone.RenderLayer = RenderLayer;
			clone.RenderingEnabled = RenderingEnabled;
		}
		if (OverridesInput)
		{
			clone.InputBucket = InputBucket;
			clone.InputingEnabled = InputingEnabled;
		}
		clones.Add(this, clone);
		return clone;
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Input() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilInput(int count = 1)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to get an UntilInput task for a SceneComponent that doesn't override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._inputTasks);
		return _inputFields._ex._inputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Input() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilAfterInput(int count = 1)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to get an UntilAfterInput task for a SceneComponent that doesn't override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._afterInputTasks);
		return _inputFields._ex._afterInputTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Draw() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilDraw(int count = 1)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to get an UntilDraw task for a SceneComponent that doesn't override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._drawTasks);
		return _drawFields._ex._drawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Draw() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilAfterDraw(int count = 1)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to get an UntilAfterDraw task for a SceneComponent that doesn't override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._afterDrawTasks);
		return _drawFields._ex._afterDrawTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of Update() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilUpdate(int count = 1)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to get an UntilUpdate task for a SceneComponent that doesn't override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._updateTasks);
		return _updateFields._ex._updateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of Update() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilAfterUpdate(int count = 1)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to get an UntilAfterUpdate task for a SceneComponent that doesn't override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._afterUpdateTasks);
		return _updateFields._ex._afterUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of FixedUpdate() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilFixedUpdate(int count = 1)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to get an UntilFixedUpdate task for a SceneComponent that doesn't override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._fixedUpdateTasks);
		return _fuFields._ex._fixedUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a Task that is completed after the specified number of FixedUpdate() calls are made.
	/// This method is thread-safe.
	/// </summary>
	public Task UntilAfterFixedUpdate(int count = 1)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to get an UntilAfterFixedUpdate task for a SceneComponent that doesn't override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._afterFixedUpdateTasks);
		return _fuFields._ex._afterFixedUpdateTasks.UntilDelta(count);
	}

	/// <summary>
	/// Draws this component onto the screen.
	/// </summary>
	void IRenderableSceneObject.Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		DrawFieldsEx fields = _drawFields._ex;
		if (fields != null)
		{
			if (fields._preDrawCallbacks != null)
			{
				for (int i = 0; i < fields._preDrawCallbacks.Count; i++)
				{
					fields._preDrawCallbacks[i](viewport, camera, root, viewRect);
				}
				fields._preDrawCallbacks.Clear();
			}
			_events.Get<EventHandler<DrawEventArgs>>(E_BEFORE_DRAW)?.Invoke(this, new DrawEventArgs(viewport, camera, root, viewRect));
			if (fields._drawTasks != null)
			{
				fields._drawTasks.Value++;
			}
			Draw(viewport, camera, root, viewRect);
			if (fields._afterDrawTasks != null)
			{
				fields._afterDrawTasks.Value++;
			}
			_events.Get<EventHandler<DrawEventArgs>>(E_AFTER_DRAW)?.Invoke(this, new DrawEventArgs(viewport, camera, root, viewRect));
			if (fields._postDrawCallbacks != null)
			{
				for (int j = 0; j < fields._postDrawCallbacks.Count; j++)
				{
					fields._postDrawCallbacks[j](viewport, camera, root, viewRect);
				}
				fields._postDrawCallbacks.Clear();
			}
		}
		else
		{
			Draw(viewport, camera, root, viewRect);
		}
	}

	/// <summary>
	/// Updates this component's logic.
	/// </summary>
	void IUpdateableSceneObject.Update(SceneRoot root)
	{
		UpdateFieldsEx fields = _updateFields._ex;
		if (fields != null)
		{
			if (fields._preUpdateCallbacks != null)
			{
				for (int i = 0; i < fields._preUpdateCallbacks.Count; i++)
				{
					fields._preUpdateCallbacks[i](root);
				}
				fields._preUpdateCallbacks.Clear();
			}
			_events.Get<EventHandler<UpdateEventArgs>>(E_BEFORE_UPDATE)?.Invoke(this, new UpdateEventArgs(root));
			if (fields._updateTasks != null)
			{
				fields._updateTasks.Value++;
			}
			Update(root);
			if (fields._afterUpdateTasks != null)
			{
				fields._afterUpdateTasks.Value++;
			}
			_events.Get<EventHandler<UpdateEventArgs>>(E_AFTER_UPDATE)?.Invoke(this, new UpdateEventArgs(root));
			if (fields._postUpdateCallbacks != null)
			{
				for (int j = 0; j < fields._postUpdateCallbacks.Count; j++)
				{
					fields._postUpdateCallbacks[j](root);
				}
				fields._postUpdateCallbacks.Clear();
			}
		}
		else
		{
			Update(root);
		}
	}

	/// <summary>
	/// Updates this component at a fixed interval.
	/// </summary>
	void IFixedUpdateableSceneObject.FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		FixedUpdateFieldsEx fields = _fuFields._ex;
		if (fields != null)
		{
			if (fields._preFixedUpdateCallbacks != null)
			{
				for (int i = 0; i < fields._preFixedUpdateCallbacks.Count; i++)
				{
					fields._preFixedUpdateCallbacks[i](fixedUpdater, root);
				}
				fields._preFixedUpdateCallbacks.Clear();
			}
			_events.Get<EventHandler<FixedUpdateEventArgs>>(E_BEFORE_FIXED_UPDATE)?.Invoke(this, new FixedUpdateEventArgs(fixedUpdater, root));
			if (fields._fixedUpdateTasks != null)
			{
				fields._fixedUpdateTasks.Value++;
			}
			FixedUpdate(fixedUpdater, root);
			if (fields._afterFixedUpdateTasks != null)
			{
				fields._afterFixedUpdateTasks.Value++;
			}
			_events.Get<EventHandler<FixedUpdateEventArgs>>(E_AFTER_FIXED_UPDATE)?.Invoke(this, new FixedUpdateEventArgs(fixedUpdater, root));
			if (fields._postFixedUpdateCallbacks != null)
			{
				for (int j = 0; j < fields._postFixedUpdateCallbacks.Count; j++)
				{
					fields._postFixedUpdateCallbacks[j](fixedUpdater, root);
				}
				fields._postFixedUpdateCallbacks.Clear();
			}
		}
		else
		{
			FixedUpdate(fixedUpdater, root);
		}
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	void IInputableSceneObject.Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		InputFieldsEx fields = _inputFields._ex;
		if (fields != null)
		{
			if (fields._preInputCallbacks != null)
			{
				for (int i = 0; i < fields._preInputCallbacks.Count; i++)
				{
					fields._preInputCallbacks[i](worldMouseLoc, root);
				}
				fields._preInputCallbacks.Clear();
			}
			_events.Get<EventHandler<InputEventArgs>>(E_BEFORE_INPUT)?.Invoke(this, new InputEventArgs(worldMouseLoc, viewport, root));
			if (fields._inputTasks != null)
			{
				fields._inputTasks.Value++;
			}
			Input(worldMouseLoc, viewport, root);
			if (fields._afterInputTasks != null)
			{
				fields._afterInputTasks.Value++;
			}
			_events.Get<EventHandler<InputEventArgs>>(E_AFTER_INPUT)?.Invoke(this, new InputEventArgs(worldMouseLoc, viewport, root));
			if (fields._postInputCallbacks != null)
			{
				for (int j = 0; j < fields._postInputCallbacks.Count; j++)
				{
					fields._postInputCallbacks[j](worldMouseLoc, root);
				}
				fields._postInputCallbacks.Clear();
			}
		}
		else
		{
			Input(worldMouseLoc, viewport, root);
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected virtual void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		throw new InvalidOperationException("The Draw method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected virtual void Update(SceneRoot root)
	{
		throw new InvalidOperationException("The Update method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected virtual void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		throw new InvalidOperationException("The FixedUpdate method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Handles user input. By overriding this method, this component will be automatically inserted into the
	/// SceneRoot's Inputables collection.
	/// </summary>
	protected virtual void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		throw new InvalidOperationException("The Input method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Before the next scene-level draw operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneDrawCallback(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-draw callback to a component that does not override its Draw method.");
		}
		DrawFields drawFields = _drawFields;
		if (drawFields._ex == null)
		{
			drawFields._ex = new DrawFieldsEx();
		}
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._preSceneDrawCallbacksAdded == null)
		{
			ex._preSceneDrawCallbacksAdded = new List<DrawCallback>();
		}
		_drawFields._ex._preSceneDrawCallbacksAdded.Add(callback);
		AddOneTimePreSceneDrawCallbackToRoot(callback);
	}

	/// <summary>
	/// Before the next scene-level draw operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneDrawCallbackThreadSafe(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-draw callback to a component that does not override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._preSceneDrawCallbacksAdded);
		lock (_drawFields._ex._preSceneDrawCallbacksAdded)
		{
			_drawFields._ex._preSceneDrawCallbacksAdded.Add(callback);
		}
		AddOneTimePreSceneDrawCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified pre-draw callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePreSceneDrawCallbackToRoot(DrawCallback callback)
	{
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._onScenePreDrawCallback == null)
		{
			ex._onScenePreDrawCallback = OnScenePreDrawCallback;
		}
		RootNode?.AddOneTimePreDrawCallback(_drawFields._ex._onScenePreDrawCallback, callback);
	}

	/// <summary>
	/// Adds the specified pre-draw callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePreSceneDrawCallbackToRootThreadSafe(DrawCallback callback)
	{
		EnsureInitialized<SceneDrawCallback>(ref _drawFields._ex._onScenePreDrawCallback, this, (SceneComponent self) => self.OnScenePreDrawCallback);
		RootNode?.AddOneTimePreDrawCallback(_drawFields._ex._onScenePreDrawCallback, callback);
	}

	/// <summary>
	/// Forwards a scene draw callback to a component draw callback.
	/// </summary>
	private void OnScenePreDrawCallback(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect, object? customData)
	{
		DrawCallback callback = (DrawCallback)customData;
		if (root == RootNode && IsActive && _drawFields._ex._preSceneDrawCallbacksAdded.Remove(callback))
		{
			callback(viewport, camera, root, viewRect);
		}
	}

	/// <summary>
	/// After the current or next scene-level draw operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneDrawCallback(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-draw callback to a component that does not override its Draw method.");
		}
		DrawFields drawFields = _drawFields;
		if (drawFields._ex == null)
		{
			drawFields._ex = new DrawFieldsEx();
		}
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._postSceneDrawCallbacksAdded == null)
		{
			ex._postSceneDrawCallbacksAdded = new List<DrawCallback>();
		}
		_drawFields._ex._postSceneDrawCallbacksAdded.Add(callback);
		AddOneTimePostSceneDrawCallbackToRoot(callback);
	}

	/// <summary>
	/// After the current or next scene-level draw operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneDrawCallbackThreadSafe(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-draw callback to a component that does not override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._postSceneDrawCallbacksAdded);
		lock (_drawFields._ex._postSceneDrawCallbacksAdded)
		{
			_drawFields._ex._postSceneDrawCallbacksAdded.Add(callback);
		}
		AddOneTimePostSceneDrawCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified post-draw callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePostSceneDrawCallbackToRoot(DrawCallback callback)
	{
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._onScenePostDrawCallback == null)
		{
			ex._onScenePostDrawCallback = OnScenePostDrawCallback;
		}
		RootNode?.AddOneTimePostDrawCallback(_drawFields._ex._onScenePostDrawCallback, callback);
	}

	/// <summary>
	/// Adds the specified post-draw callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePostSceneDrawCallbackToRootThreadSafe(DrawCallback callback)
	{
		EnsureInitialized<SceneDrawCallback>(ref _drawFields._ex._onScenePostDrawCallback, this, (SceneComponent self) => self.OnScenePostDrawCallback);
		RootNode?.AddOneTimePostDrawCallback(_drawFields._ex._onScenePostDrawCallback, callback);
	}

	/// <summary>
	/// Forwards a scene draw callback to a component draw callback.
	/// </summary>
	private void OnScenePostDrawCallback(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect, object? customData)
	{
		DrawCallback callback = (DrawCallback)customData;
		if (root == RootNode && IsActive && _drawFields._ex._postSceneDrawCallbacksAdded.Remove(callback))
		{
			callback(viewport, camera, root, viewRect);
		}
	}

	/// <summary>
	/// Before the next scene-level update operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneUpdateCallback(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-update callback to a component that does not override its Update method.");
		}
		UpdateFields updateFields = _updateFields;
		if (updateFields._ex == null)
		{
			updateFields._ex = new UpdateFieldsEx();
		}
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._preSceneUpdateCallbacksAdded == null)
		{
			ex._preSceneUpdateCallbacksAdded = new List<UpdateCallback>();
		}
		_updateFields._ex._preSceneUpdateCallbacksAdded.Add(callback);
		AddOneTimePreSceneUpdateCallbackToRoot(callback);
	}

	/// <summary>
	/// Before the next scene-level update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneUpdateCallbackThreadSafe(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-update callback to a component that does not override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._preSceneUpdateCallbacksAdded);
		lock (_updateFields._ex._preSceneUpdateCallbacksAdded)
		{
			_updateFields._ex._preSceneUpdateCallbacksAdded.Add(callback);
		}
		AddOneTimePreSceneUpdateCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified pre-update callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePreSceneUpdateCallbackToRoot(UpdateCallback callback)
	{
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._onScenePreUpdateCallback == null)
		{
			ex._onScenePreUpdateCallback = OnScenePreUpdateCallback;
		}
		RootNode?.AddOneTimePreUpdateCallback(_updateFields._ex._onScenePreUpdateCallback, callback);
	}

	/// <summary>
	/// Adds the specified pre-update callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePreSceneUpdateCallbackToRootThreadSafe(UpdateCallback callback)
	{
		EnsureInitialized<SceneUpdateCallback>(ref _updateFields._ex._onScenePreUpdateCallback, this, (SceneComponent self) => self.OnScenePreUpdateCallback);
		RootNode?.AddOneTimePreUpdateCallback(_updateFields._ex._onScenePreUpdateCallback, callback);
	}

	/// <summary>
	/// Forwards a scene update callback to a component update callback.
	/// </summary>
	private void OnScenePreUpdateCallback(SceneRoot root, object? customData)
	{
		UpdateCallback callback = (UpdateCallback)customData;
		if (root == RootNode && IsActive && _updateFields._ex._preSceneUpdateCallbacksAdded.Remove(callback))
		{
			callback(root);
		}
	}

	/// <summary>
	/// After the current or next scene-level update operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneUpdateCallback(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-update callback to a component that does not override its Update method.");
		}
		UpdateFields updateFields = _updateFields;
		if (updateFields._ex == null)
		{
			updateFields._ex = new UpdateFieldsEx();
		}
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._postSceneUpdateCallbacksAdded == null)
		{
			ex._postSceneUpdateCallbacksAdded = new List<UpdateCallback>();
		}
		_updateFields._ex._postSceneUpdateCallbacksAdded.Add(callback);
		AddOneTimePostSceneUpdateCallbackToRoot(callback);
	}

	/// <summary>
	/// After the current or next scene-level update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneUpdateCallbackThreadSafe(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-update callback to a component that does not override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._postSceneUpdateCallbacksAdded);
		lock (_updateFields._ex._postSceneUpdateCallbacksAdded)
		{
			_updateFields._ex._postSceneUpdateCallbacksAdded.Add(callback);
		}
		AddOneTimePostSceneUpdateCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified post-update callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePostSceneUpdateCallbackToRoot(UpdateCallback callback)
	{
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._onScenePostUpdateCallback == null)
		{
			ex._onScenePostUpdateCallback = OnScenePostUpdateCallback;
		}
		RootNode?.AddOneTimePostUpdateCallback(_updateFields._ex._onScenePostUpdateCallback, callback);
	}

	/// <summary>
	/// Adds the specified post-update callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePostSceneUpdateCallbackToRootThreadSafe(UpdateCallback callback)
	{
		EnsureInitialized<SceneUpdateCallback>(ref _updateFields._ex._onScenePostUpdateCallback, this, (SceneComponent self) => self.OnScenePostUpdateCallback);
		RootNode?.AddOneTimePostUpdateCallback(_updateFields._ex._onScenePostUpdateCallback, callback);
	}

	/// <summary>
	/// Forwards a scene update callback to a component update callback.
	/// </summary>
	private void OnScenePostUpdateCallback(SceneRoot root, object? customData)
	{
		UpdateCallback callback = (UpdateCallback)customData;
		if (root == RootNode && IsActive && _updateFields._ex._postSceneUpdateCallbacksAdded.Remove(callback))
		{
			callback(root);
		}
	}

	/// <summary>
	/// Before the next scene-level fixed update operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneFixedUpdateCallback(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		FixedUpdateFields fuFields = _fuFields;
		if (fuFields._ex == null)
		{
			fuFields._ex = new FixedUpdateFieldsEx();
		}
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._preSceneFixedUpdateCallbacksAdded == null)
		{
			ex._preSceneFixedUpdateCallbacksAdded = new List<FixedUpdateCallback>();
		}
		_fuFields._ex._preSceneFixedUpdateCallbacksAdded.Add(callback);
		AddOneTimePreSceneFixedUpdateCallbackToRoot(callback);
	}

	/// <summary>
	/// Before the next scene-level fixed update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneFixedUpdateCallbackThreadSafe(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._preSceneFixedUpdateCallbacksAdded);
		lock (_fuFields._ex._preSceneFixedUpdateCallbacksAdded)
		{
			_fuFields._ex._preSceneFixedUpdateCallbacksAdded.Add(callback);
		}
		AddOneTimePreSceneFixedUpdateCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified pre-fixed-update callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePreSceneFixedUpdateCallbackToRoot(FixedUpdateCallback callback)
	{
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._onScenePreFixedUpdateCallback == null)
		{
			ex._onScenePreFixedUpdateCallback = OnScenePreFixedUpdateCallback;
		}
		RootNode?.AddOneTimePreFixedUpdateCallback(_fuFields._ex._onScenePreFixedUpdateCallback, callback);
	}

	/// <summary>
	/// Adds the specified pre-fixed-update callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePreSceneFixedUpdateCallbackToRootThreadSafe(FixedUpdateCallback callback)
	{
		EnsureInitialized<SceneFixedUpdateCallback>(ref _fuFields._ex._onScenePreFixedUpdateCallback, this, (SceneComponent self) => self.OnScenePreFixedUpdateCallback);
		RootNode?.AddOneTimePreFixedUpdateCallback(_fuFields._ex._onScenePreFixedUpdateCallback, callback);
	}

	/// <summary>
	/// Forwards a scene fixed update callback to a component fixed update callback.
	/// </summary>
	private void OnScenePreFixedUpdateCallback(FixedUpdater fixedUpdater, SceneRoot root, object? customData)
	{
		FixedUpdateCallback callback = (FixedUpdateCallback)customData;
		if (root == RootNode && IsActive && _fuFields._ex._preSceneFixedUpdateCallbacksAdded.Remove(callback))
		{
			callback(fixedUpdater, root);
		}
	}

	/// <summary>
	/// After the current or next scene-level fixed update operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneFixedUpdateCallback(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		FixedUpdateFields fuFields = _fuFields;
		if (fuFields._ex == null)
		{
			fuFields._ex = new FixedUpdateFieldsEx();
		}
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._postSceneFixedUpdateCallbacksAdded == null)
		{
			ex._postSceneFixedUpdateCallbacksAdded = new List<FixedUpdateCallback>();
		}
		_fuFields._ex._postSceneFixedUpdateCallbacksAdded.Add(callback);
		AddOneTimePostSceneFixedUpdateCallbackToRoot(callback);
	}

	/// <summary>
	/// After the current or next scene-level fixed update operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneFixedUpdateCallbackThreadSafe(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._postSceneFixedUpdateCallbacksAdded);
		lock (_fuFields._ex._postSceneFixedUpdateCallbacksAdded)
		{
			_fuFields._ex._postSceneFixedUpdateCallbacksAdded.Add(callback);
		}
		AddOneTimePostSceneFixedUpdateCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified post-fixed-update callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePostSceneFixedUpdateCallbackToRoot(FixedUpdateCallback callback)
	{
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._onScenePostFixedUpdateCallback == null)
		{
			ex._onScenePostFixedUpdateCallback = OnScenePostFixedUpdateCallback;
		}
		RootNode?.AddOneTimePostFixedUpdateCallback(_fuFields._ex._onScenePostFixedUpdateCallback, callback);
	}

	/// <summary>
	/// Adds the specified post-fixed-update callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePostSceneFixedUpdateCallbackToRootThreadSafe(FixedUpdateCallback callback)
	{
		EnsureInitialized<SceneFixedUpdateCallback>(ref _fuFields._ex._onScenePostFixedUpdateCallback, this, (SceneComponent self) => self.OnScenePostFixedUpdateCallback);
		RootNode?.AddOneTimePostFixedUpdateCallback(_fuFields._ex._onScenePostFixedUpdateCallback, callback);
	}

	/// <summary>
	/// Forwards a scene fixed update callback to a component fixed update callback.
	/// </summary>
	private void OnScenePostFixedUpdateCallback(FixedUpdater fixedUpdater, SceneRoot root, object? customData)
	{
		FixedUpdateCallback callback = (FixedUpdateCallback)customData;
		if (root == RootNode && IsActive && _fuFields._ex._postSceneFixedUpdateCallbacksAdded.Remove(callback))
		{
			callback(fixedUpdater, root);
		}
	}

	/// <summary>
	/// Before the next scene-level input operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneInputCallback(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-input callback to a component that does not override its Input method.");
		}
		InputFields inputFields = _inputFields;
		if (inputFields._ex == null)
		{
			inputFields._ex = new InputFieldsEx();
		}
		InputFieldsEx ex = _inputFields._ex;
		if (ex._preSceneInputCallbacksAdded == null)
		{
			ex._preSceneInputCallbacksAdded = new List<InputCallback>();
		}
		_inputFields._ex._preSceneInputCallbacksAdded.Add(callback);
		AddOneTimePreSceneInputCallbackToRoot(callback);
	}

	/// <summary>
	/// Before the next scene-level input operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreSceneInputCallbackThreadSafe(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-scene-input callback to a component that does not override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._preSceneInputCallbacksAdded);
		lock (_inputFields._ex._preSceneInputCallbacksAdded)
		{
			_inputFields._ex._preSceneInputCallbacksAdded.Add(callback);
		}
		AddOneTimePreSceneInputCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified pre-input callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePreSceneInputCallbackToRoot(InputCallback callback)
	{
		InputFieldsEx ex = _inputFields._ex;
		if (ex._onScenePreInputCallback == null)
		{
			ex._onScenePreInputCallback = OnScenePreInputCallback;
		}
		RootNode?.AddOneTimePreInputCallback(_inputFields._ex._onScenePreInputCallback, callback);
	}

	/// <summary>
	/// Adds the specified pre-input callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePreSceneInputCallbackToRootThreadSafe(InputCallback callback)
	{
		EnsureInitialized<SceneInputCallback>(ref _inputFields._ex._onScenePreInputCallback, this, (SceneComponent self) => self.OnScenePreInputCallback);
		RootNode?.AddOneTimePreInputCallback(_inputFields._ex._onScenePreInputCallback, callback);
	}

	/// <summary>
	/// Forwards a scene input callback to a component input callback.
	/// </summary>
	private void OnScenePreInputCallback(Vector2 worldMouseLoc, SceneRoot root, object? customData)
	{
		InputCallback callback = (InputCallback)customData;
		if (root == RootNode && IsActive && _inputFields._ex._preSceneInputCallbacksAdded.Remove(callback))
		{
			callback(worldMouseLoc, root);
		}
	}

	/// <summary>
	/// After the current or next scene-level input operation, calls the specified callback delegate.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneInputCallback(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-input callback to a component that does not override its Input method.");
		}
		InputFields inputFields = _inputFields;
		if (inputFields._ex == null)
		{
			inputFields._ex = new InputFieldsEx();
		}
		InputFieldsEx ex = _inputFields._ex;
		if (ex._postSceneInputCallbacksAdded == null)
		{
			ex._postSceneInputCallbacksAdded = new List<InputCallback>();
		}
		_inputFields._ex._postSceneInputCallbacksAdded.Add(callback);
		AddOneTimePostSceneInputCallbackToRoot(callback);
	}

	/// <summary>
	/// After the current or next scene-level input operation, calls the specified callback delegate.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostSceneInputCallbackThreadSafe(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-scene-input callback to a component that does not override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._postSceneInputCallbacksAdded);
		lock (_inputFields._ex._postSceneInputCallbacksAdded)
		{
			_inputFields._ex._postSceneInputCallbacksAdded.Add(callback);
		}
		AddOneTimePostSceneInputCallbackToRootThreadSafe(callback);
	}

	/// <summary>
	/// Adds the specified post-input callback to the scene root.
	/// This method is not thread-safe.
	/// </summary>
	private void AddOneTimePostSceneInputCallbackToRoot(InputCallback callback)
	{
		InputFieldsEx ex = _inputFields._ex;
		if (ex._onScenePostInputCallback == null)
		{
			ex._onScenePostInputCallback = OnScenePostInputCallback;
		}
		RootNode?.AddOneTimePostInputCallback(_inputFields._ex._onScenePostInputCallback, callback);
	}

	/// <summary>
	/// Adds the specified post-input callback to the scene root.
	/// This method is thread-safe.
	/// </summary>
	private void AddOneTimePostSceneInputCallbackToRootThreadSafe(InputCallback callback)
	{
		EnsureInitialized<SceneInputCallback>(ref _inputFields._ex._onScenePostInputCallback, this, (SceneComponent self) => self.OnScenePostInputCallback);
		RootNode?.AddOneTimePostInputCallback(_inputFields._ex._onScenePostInputCallback, callback);
	}

	/// <summary>
	/// Forwards a scene input callback to a component input callback.
	/// </summary>
	private void OnScenePostInputCallback(Vector2 worldMouseLoc, SceneRoot root, object? customData)
	{
		InputCallback callback = (InputCallback)customData;
		if (root == RootNode && IsActive && _inputFields._ex._postSceneInputCallbacksAdded.Remove(callback))
		{
			callback(worldMouseLoc, root);
		}
	}

	/// <summary>
	/// Before the next self-level draw operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreDrawCallback(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-draw callback to a component that does not override its Draw method.");
		}
		DrawFields drawFields = _drawFields;
		if (drawFields._ex == null)
		{
			drawFields._ex = new DrawFieldsEx();
		}
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._preDrawCallbacks == null)
		{
			ex._preDrawCallbacks = new List<DrawCallback>();
		}
		_drawFields._ex._preDrawCallbacks.Add(callback);
	}

	/// <summary>
	/// Before the next self-level draw operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreDrawCallbackThreadSafe(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-draw callback to a component that does not override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._preDrawCallbacks);
		lock (_drawFields._ex._preDrawCallbacks)
		{
			_drawFields._ex._preDrawCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// After the current or next self-level draw operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostDrawCallback(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-draw callback to a component that does not override its Draw method.");
		}
		DrawFields drawFields = _drawFields;
		if (drawFields._ex == null)
		{
			drawFields._ex = new DrawFieldsEx();
		}
		DrawFieldsEx ex = _drawFields._ex;
		if (ex._postDrawCallbacks == null)
		{
			ex._postDrawCallbacks = new List<DrawCallback>();
		}
		_drawFields._ex._postDrawCallbacks.Add(callback);
	}

	/// <summary>
	/// After the current or next self-level draw operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostDrawCallbackThreadSafe(DrawCallback callback)
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-draw callback to a component that does not override its Draw method.");
		}
		LazyInitializer.EnsureInitialized(ref _drawFields._ex);
		LazyInitializer.EnsureInitialized(ref _drawFields._ex._postDrawCallbacks);
		lock (_drawFields._ex._postDrawCallbacks)
		{
			_drawFields._ex._postDrawCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// Before the next self-level update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Update method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreUpdateCallback(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-update callback to a component that does not override its Update method.");
		}
		UpdateFields updateFields = _updateFields;
		if (updateFields._ex == null)
		{
			updateFields._ex = new UpdateFieldsEx();
		}
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._preUpdateCallbacks == null)
		{
			ex._preUpdateCallbacks = new List<UpdateCallback>();
		}
		_updateFields._ex._preUpdateCallbacks.Add(callback);
	}

	/// <summary>
	/// Before the next self-level update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Update method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreUpdateCallbackThreadSafe(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-update callback to a component that does not override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._preUpdateCallbacks);
		lock (_updateFields._ex._preUpdateCallbacks)
		{
			_updateFields._ex._preUpdateCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// After the current or next self-level update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Update method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostUpdateCallback(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-update callback to a component that does not override its Update method.");
		}
		UpdateFields updateFields = _updateFields;
		if (updateFields._ex == null)
		{
			updateFields._ex = new UpdateFieldsEx();
		}
		UpdateFieldsEx ex = _updateFields._ex;
		if (ex._postUpdateCallbacks == null)
		{
			ex._postUpdateCallbacks = new List<UpdateCallback>();
		}
		_updateFields._ex._postUpdateCallbacks.Add(callback);
	}

	/// <summary>
	/// After the current or next self-level update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Update method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostUpdateCallbackThreadSafe(UpdateCallback callback)
	{
		if (!OverridesUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-update callback to a component that does not override its Update method.");
		}
		LazyInitializer.EnsureInitialized(ref _updateFields._ex);
		LazyInitializer.EnsureInitialized(ref _updateFields._ex._postUpdateCallbacks);
		lock (_updateFields._ex._postUpdateCallbacks)
		{
			_updateFields._ex._postUpdateCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// Before the next self-level fixed update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its FixedUpdate method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreFixedUpdateCallback(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		FixedUpdateFields fuFields = _fuFields;
		if (fuFields._ex == null)
		{
			fuFields._ex = new FixedUpdateFieldsEx();
		}
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._preFixedUpdateCallbacks == null)
		{
			ex._preFixedUpdateCallbacks = new List<FixedUpdateCallback>();
		}
		_fuFields._ex._preFixedUpdateCallbacks.Add(callback);
	}

	/// <summary>
	/// Before the next self-level fixed update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its FixedUpdate method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreFixedUpdateCallbackThreadSafe(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._preFixedUpdateCallbacks);
		lock (_fuFields._ex._preFixedUpdateCallbacks)
		{
			_fuFields._ex._preFixedUpdateCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// After the current or next self-level fixed update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its FixedUpdate method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostFixedUpdateCallback(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		FixedUpdateFields fuFields = _fuFields;
		if (fuFields._ex == null)
		{
			fuFields._ex = new FixedUpdateFieldsEx();
		}
		FixedUpdateFieldsEx ex = _fuFields._ex;
		if (ex._postFixedUpdateCallbacks == null)
		{
			ex._postFixedUpdateCallbacks = new List<FixedUpdateCallback>();
		}
		_fuFields._ex._postFixedUpdateCallbacks.Add(callback);
	}

	/// <summary>
	/// After the current or next self-level fixed update operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its FixedUpdate method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostFixedUpdateCallbackThreadSafe(FixedUpdateCallback callback)
	{
		if (!OverridesFixedUpdate)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-fixed-update callback to a component that does not override its FixedUpdate method.");
		}
		LazyInitializer.EnsureInitialized(ref _fuFields._ex);
		LazyInitializer.EnsureInitialized(ref _fuFields._ex._postFixedUpdateCallbacks);
		lock (_fuFields._ex._postFixedUpdateCallbacks)
		{
			_fuFields._ex._postFixedUpdateCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// Before the next self-level input operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Input method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePreInputCallback(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-input callback to a component that does not override its Input method.");
		}
		InputFields inputFields = _inputFields;
		if (inputFields._ex == null)
		{
			inputFields._ex = new InputFieldsEx();
		}
		InputFieldsEx ex = _inputFields._ex;
		if (ex._preInputCallbacks == null)
		{
			ex._preInputCallbacks = new List<InputCallback>();
		}
		_inputFields._ex._preInputCallbacks.Add(callback);
	}

	/// <summary>
	/// Before the next self-level input operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Input method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePreInputCallbackThreadSafe(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time pre-input callback to a component that does not override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._preInputCallbacks);
		lock (_inputFields._ex._preInputCallbacks)
		{
			_inputFields._ex._preInputCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// After the current or next self-level input operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Input method.
	/// This method is not thread-safe.
	/// </summary>
	protected void AddOneTimePostInputCallback(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-input callback to a component that does not override its Input method.");
		}
		InputFields inputFields = _inputFields;
		if (inputFields._ex == null)
		{
			inputFields._ex = new InputFieldsEx();
		}
		InputFieldsEx ex = _inputFields._ex;
		if (ex._postInputCallbacks == null)
		{
			ex._postInputCallbacks = new List<InputCallback>();
		}
		_inputFields._ex._postInputCallbacks.Add(callback);
	}

	/// <summary>
	/// After the current or next self-level input operation, calls the specified callback delegate.
	/// An exception will be thrown if this component does not override its Input method.
	/// This method is thread-safe.
	/// </summary>
	protected void AddOneTimePostInputCallbackThreadSafe(InputCallback callback)
	{
		if (!OverridesInput)
		{
			throw new InvalidOperationException("Attempting to add a one-time post-input callback to a component that does not override its Input method.");
		}
		LazyInitializer.EnsureInitialized(ref _inputFields._ex);
		LazyInitializer.EnsureInitialized(ref _inputFields._ex._postInputCallbacks);
		lock (_inputFields._ex._postInputCallbacks)
		{
			_inputFields._ex._postInputCallbacks.Add(callback);
		}
	}

	/// <summary>
	/// Called when this component was attached to a node.
	/// </summary>
	private void OnAttached()
	{
		_nodeIsActive = Node.IsActive;
		if (_nodeIsActive && SelfActive)
		{
			InvokeActivated();
		}
	}

	/// <summary>
	/// Called when this component is about to be detached from a node.
	/// </summary>
	private void OnDetaching()
	{
		if (_nodeIsActive)
		{
			_nodeIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when this component is activated.
	/// </summary>
	private void OnActivated()
	{
		DrawFieldsEx drawFields = _drawFields?._ex;
		if (drawFields != null)
		{
			if (drawFields._preSceneDrawCallbacksAdded != null)
			{
				foreach (DrawCallback callback in drawFields._preSceneDrawCallbacksAdded)
				{
					AddOneTimePreSceneDrawCallbackToRoot(callback);
				}
			}
			if (drawFields._postSceneDrawCallbacksAdded != null)
			{
				foreach (DrawCallback callback2 in drawFields._postSceneDrawCallbacksAdded)
				{
					AddOneTimePostSceneDrawCallbackToRoot(callback2);
				}
			}
		}
		UpdateFieldsEx updateFields = _updateFields?._ex;
		if (updateFields != null)
		{
			if (updateFields._preSceneUpdateCallbacksAdded != null)
			{
				foreach (UpdateCallback callback3 in updateFields._preSceneUpdateCallbacksAdded)
				{
					AddOneTimePreSceneUpdateCallbackToRoot(callback3);
				}
			}
			if (updateFields._postSceneUpdateCallbacksAdded != null)
			{
				foreach (UpdateCallback callback4 in updateFields._postSceneUpdateCallbacksAdded)
				{
					AddOneTimePostSceneUpdateCallbackToRoot(callback4);
				}
			}
		}
		FixedUpdateFieldsEx fuFields = _fuFields?._ex;
		if (fuFields != null)
		{
			if (fuFields._preSceneFixedUpdateCallbacksAdded != null)
			{
				foreach (FixedUpdateCallback callback5 in fuFields._preSceneFixedUpdateCallbacksAdded)
				{
					AddOneTimePreSceneFixedUpdateCallbackToRoot(callback5);
				}
			}
			if (fuFields._postSceneFixedUpdateCallbacksAdded != null)
			{
				foreach (FixedUpdateCallback callback6 in fuFields._postSceneFixedUpdateCallbacksAdded)
				{
					AddOneTimePostSceneFixedUpdateCallbackToRoot(callback6);
				}
			}
		}
		InputFieldsEx inputFields = _inputFields?._ex;
		if (inputFields != null)
		{
			if (inputFields._preSceneInputCallbacksAdded != null)
			{
				foreach (InputCallback callback7 in inputFields._preSceneInputCallbacksAdded)
				{
					AddOneTimePreSceneInputCallbackToRoot(callback7);
				}
			}
			if (inputFields._postSceneInputCallbacksAdded != null)
			{
				foreach (InputCallback callback8 in inputFields._postSceneInputCallbacksAdded)
				{
					AddOneTimePostSceneInputCallbackToRoot(callback8);
				}
			}
		}
		if (OverridesDraw)
		{
			if (IsRenderBounded)
			{
				SetNeedsReBound();
			}
			else if (RenderingEnabled)
			{
				RootNode.UnboundedRenderables.Add(this);
			}
		}
		if (OverridesUpdate)
		{
			ReAddUpdate();
		}
		if (OverridesFixedUpdate)
		{
			ReAddFixedUpdate();
		}
		if (OverridesInput)
		{
			ReAddInput();
		}
	}

	/// <summary>
	/// Called when this component is deactivated.
	/// </summary>
	private void OnDeactivated()
	{
		if (OverridesDraw)
		{
			if (IsRenderBounded)
			{
				_drawFields._needsReBound = 0;
				if (_drawFields._curKey.HasValue)
				{
					RootNode.BoundedRenderables.Remove(_drawFields._curKey.Value);
					_drawFields._curKey = null;
				}
			}
			else if (RootNode != null && !IsRenderBounded && RenderingEnabled)
			{
				RootNode.UnboundedRenderables.Remove(this);
			}
		}
		if (OverridesUpdate && _updateFields._curUpdateBucket.HasValue)
		{
			RootNode.Updateables.Remove(_updateFields._curUpdateBucket.Value, this);
			_updateFields._curUpdateBucket = null;
		}
		if (OverridesFixedUpdate && _fuFields._curFixedUpdateBucket.HasValue)
		{
			RootNode.FixedUpdateables.Remove(_fuFields._curFixedUpdateBucket.Value, this);
			_fuFields._curFixedUpdateBucket = null;
		}
		if (OverridesInput && _inputFields._curInputBucket.HasValue)
		{
			RootNode.Inputables.Remove(_inputFields._curInputBucket.Value, this);
			_inputFields._curInputBucket = null;
		}
	}

	/// <summary>
	/// Re-adds this component to the scene root's list of updateable objects.
	/// </summary>
	private void ReAddUpdate()
	{
		if (_updateFields._curUpdateBucket.HasValue)
		{
			RootNode.Updateables.Remove(_updateFields._curUpdateBucket.Value, this);
		}
		if (IsActive && UpdatingEnabled)
		{
			_updateFields._curUpdateBucket = UpdateBucket;
			RootNode.Updateables.Add(_updateFields._curUpdateBucket.Value, this);
		}
		else
		{
			_updateFields._curUpdateBucket = null;
		}
	}

	/// <summary>
	/// Re-adds this component to the scene root's list of fixed updateable objects.
	/// </summary>
	private void ReAddFixedUpdate()
	{
		if (_fuFields._curFixedUpdateBucket.HasValue)
		{
			RootNode.FixedUpdateables.Remove(_fuFields._curFixedUpdateBucket.Value, this);
		}
		if (IsActive && FixedUpdatingEnabled)
		{
			_fuFields._curFixedUpdateBucket = FixedUpdateBucket;
			RootNode.FixedUpdateables.Add(_fuFields._curFixedUpdateBucket.Value, this);
		}
		else
		{
			_fuFields._curFixedUpdateBucket = null;
		}
	}

	/// <summary>
	/// Re-adds this component to the scene root's list of inputable objects.
	/// </summary>
	private void ReAddInput()
	{
		if (_inputFields._curInputBucket.HasValue)
		{
			RootNode.Inputables.Remove(_inputFields._curInputBucket.Value, this);
		}
		if (IsActive && InputingEnabled)
		{
			_inputFields._curInputBucket = InputBucket;
			RootNode.Inputables.Add(_inputFields._curInputBucket.Value, this);
		}
		else
		{
			_inputFields._curInputBucket = null;
		}
	}

	/// <summary>
	/// Sets a flag that indicates that this component needs to be re-bounded. Adds a callback to the scene root
	/// to do the re-bound if the flag is not already set. Does NOT set the flag if there is no scene root.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is not thread-safe.
	/// </summary>
	protected void SetNeedsReBound()
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to set needs-re-bound of a component that does not override its Draw method.");
		}
		if (!IsRenderBounded)
		{
			throw new InvalidOperationException("Attempting to set needs-re-bound of a component that does not override its GetRenderBounds method.");
		}
		if (RootNode != null && _drawFields._needsReBound == 0)
		{
			_drawFields._needsReBound = 1;
			DrawFields drawFields = _drawFields;
			if (drawFields._reBoundCallback == null)
			{
				drawFields._reBoundCallback = ReBound;
			}
			AddOneTimePreSceneDrawCallback(_drawFields._reBoundCallback);
		}
	}

	/// <summary>
	/// Sets a flag that indicates that this component needs to be re-bounded. Adds a callback to the scene root
	/// to do the re-bound if the flag is not already set. Does NOT set the flag if there is no scene root.
	/// An exception will be thrown if this component does not override its Draw method.
	/// This method is thread-safe.
	/// </summary>
	protected void SetNeedsReBoundThreadSafe()
	{
		if (!OverridesDraw)
		{
			throw new InvalidOperationException("Attempting to set needs-re-bound of a component that does not override its Draw method.");
		}
		if (!IsRenderBounded)
		{
			throw new InvalidOperationException("Attempting to set needs-re-bound of a component that does not override its GetRenderBounds method.");
		}
		if (RootNode != null && Interlocked.CompareExchange(ref _drawFields._needsReBound, 1, 0) == 0)
		{
			EnsureInitialized<DrawCallback>(ref _drawFields._reBoundCallback, this, (SceneComponent self) => self.ReBound);
			AddOneTimePreSceneDrawCallbackThreadSafe(_drawFields._reBoundCallback);
		}
	}

	/// <summary>
	/// Recomputes this component's bounds and modifies its position within the SceneRoot's BoundedRenderables container.
	/// </summary>
	private void ReBound(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		DrawFields fields = _drawFields;
		if (fields._needsReBound != 1)
		{
			return;
		}
		Rect? newBounds = ((!IsActive || !RenderingEnabled) ? ((Rect?)null) : GetRenderBounds(viewport, camera, root, viewRect));
		if (fields._curKey.HasValue)
		{
			if (newBounds.HasValue)
			{
				RootNode.BoundedRenderables.Move(fields._curKey.Value, newBounds.Value, RenderLayer);
			}
			else
			{
				RootNode.BoundedRenderables.Remove(fields._curKey.Value);
				fields._curKey = null;
			}
		}
		else if (newBounds.HasValue)
		{
			fields._curKey = RootNode.BoundedRenderables.AddGetKey(this, newBounds.Value, RenderLayer);
		}
		fields._needsReBound = 0;
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected virtual Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		throw new InvalidOperationException("The GetRenderBounds method has not been overridden in the derived class.");
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected virtual SceneComponent GetClone(IDictionary<object, object> clones)
	{
		throw new NotSupportedException("Cloning components of type '" + GetType().Name + "' is not supported.");
	}

	/// <summary>
	/// Returns the OverrideInfo object for the type of this component.
	/// </summary>
	private OverrideInfo GetOverrideInfo()
	{
		Type type = GetType();
		lock (s_overrideInfos)
		{
			if (!s_overrideInfos.TryGetValue(type, out OverrideInfo info))
			{
				s_overrideInfos.Add(type, info = CreateOverrideInfo());
			}
			return info;
		}
	}

	/// <summary>
	/// Creates the OverrideInfo object for the type of this component.
	/// </summary>
	private OverrideInfo CreateOverrideInfo()
	{
		DrawDelegate dd = Draw;
		UpdateDelegate ud = Update;
		FixedUpdateDelegate fud = FixedUpdate;
		InputDelegate id = Input;
		GetRenderBoundsDelegate grbd = GetRenderBounds;
		OverrideInfo overrideInfo = new OverrideInfo();
		overrideInfo.OverridesDraw = dd.Method.DeclaringType != typeof(SceneComponent);
		overrideInfo.OverridesUpdate = ud.Method.DeclaringType != typeof(SceneComponent);
		overrideInfo.OverridesFixedUpdate = fud.Method.DeclaringType != typeof(SceneComponent);
		overrideInfo.OverridesInput = id.Method.DeclaringType != typeof(SceneComponent);
		overrideInfo.OverridesGetRenderBounds = grbd.Method.DeclaringType != typeof(SceneComponent);
		OverrideInfo ret = overrideInfo;
		if (ret.OverridesGetRenderBounds && !ret.OverridesDraw)
		{
			throw new InvalidOperationException("Scene component type '" + GetType().Name + "' overrides GetRenderBounds() without overriding Draw().");
		}
		return ret;
	}

	/// <summary>
	/// Called when this SceneComponent is about to be attached to a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected virtual void OnComponentAttaching(SceneNode node)
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been attached to a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentAttached(SceneNode node)
	{
	}

	/// <summary>
	/// Called when this SceneComponent is about to be detached from a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected virtual void OnComponentDetaching(SceneNode node)
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been detached from a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDetached(SceneNode node)
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentActivated()
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDeactivated()
	{
	}

	/// <summary>
	/// Invokes the Attaching event.
	/// </summary>
	internal void InvokeAttaching(SceneNode node)
	{
		_events.Get<EventHandler<NodeEventArgs>>(E_ATTACHING)?.Invoke(this, new NodeEventArgs(node));
		OnComponentAttaching(node);
	}

	/// <summary>
	/// Invokes the Attached event.
	/// </summary>
	internal void InvokeAttached(SceneNode node)
	{
		OnAttached();
		OnComponentAttached(node);
		_events.Get<EventHandler<NodeEventArgs>>(E_ATTACHED)?.Invoke(this, new NodeEventArgs(node));
	}

	/// <summary>
	/// Invokes the Detaching event.
	/// </summary>
	internal void InvokeDetaching(SceneNode node)
	{
		_events.Get<EventHandler<NodeEventArgs>>(E_DETACHING)?.Invoke(this, new NodeEventArgs(node));
		OnComponentDetaching(node);
		OnDetaching();
	}

	/// <summary>
	/// Invokes the Detached event.
	/// </summary>
	internal void InvokeDetached(SceneNode node)
	{
		OnComponentDetached(node);
		_events.Get<EventHandler<NodeEventArgs>>(E_DETACHED)?.Invoke(this, new NodeEventArgs(node));
	}

	/// <summary>
	/// Called when the attached node has become activated.
	/// </summary>
	internal void OnNodeActivated()
	{
		if (!_nodeIsActive)
		{
			_nodeIsActive = true;
			if (SelfActive)
			{
				InvokeActivated();
			}
		}
	}

	/// <summary>
	/// Called when the attached node has become deactivated.
	/// </summary>
	internal void OnNodeDeactivated()
	{
		if (_nodeIsActive)
		{
			_nodeIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Invokes the Activated event.
	/// </summary>
	private void InvokeActivated()
	{
		OnActivated();
		OnComponentActivated();
		_events.Get<EventHandler<EventArgs>>(E_ACTIVATED)?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Deactivated event.
	/// </summary>
	private void InvokeDeactivated()
	{
		OnDeactivated();
		OnComponentDeactivated();
		_events.Get<EventHandler<EventArgs>>(E_DEACTIVATED)?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Ensures that the specified value is initialized.
	/// </summary>
	protected static void EnsureInitialized<T>([NotNull] ref T? target, SceneComponent component, Func<SceneComponent, T> valueFactory) where T : class
	{
		if (Volatile.Read(in target) == null)
		{
			T value = valueFactory(component);
			Interlocked.CompareExchange(ref target, value, null);
		}
	}
}
