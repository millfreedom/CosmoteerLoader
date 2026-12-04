using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;

namespace Halfling.Scene2D;

/// <summary>
/// A node in the scene which has a parent, zero or more children, set of arbitrary properties,
/// and a set of components that provide behavior.
/// </summary>
/// <remarks>
/// Reading the state of the scene graph is always thread safe as long as there are no concurrent modifying threads.
/// Subscribing to and unsubscribing from events also thread-safe.
/// </remarks>
[ReflectiveEditing(Explicit = true)]
public class SceneNode : ICloneable<SceneNode>, ICloneable, IComplexCloneable<SceneNode>, IDisposable
{
	/// <summary>
	/// A proxy collection for the children of a node.
	/// </summary>
	public class NodeChildren : ListBase<SceneNode>
	{
		private readonly SceneNode _node;

		/// <summary>
		/// Gets the number of children currently of the node.
		/// </summary>
		public override int Count => _node._children.Count;

		/// <summary>
		/// Gets or sets the child at the specified index.
		/// </summary>
		public override SceneNode this[int index]
		{
			get
			{
				return _node._children[index];
			}
			set
			{
				RemoveAt(index);
				Insert(index, value);
			}
		}

		/// <summary>
		/// Invoked when a node is added as a child of the node.
		/// </summary>
		public event EventHandler<NodeEventArgs> Added
		{
			add
			{
				SceneNode node = _node;
				node._childAddedEvent = (EventHandler<NodeEventArgs>)Delegate.Combine(node._childAddedEvent, value);
			}
			remove
			{
				SceneNode node = _node;
				node._childAddedEvent = (EventHandler<NodeEventArgs>)Delegate.Remove(node._childAddedEvent, value);
			}
		}

		/// <summary>
		/// Invoked when a node is removed as a child of the node.
		/// </summary>
		public event EventHandler<NodeEventArgs> Removed
		{
			add
			{
				SceneNode node = _node;
				node._childRemovedEvent = (EventHandler<NodeEventArgs>)Delegate.Combine(node._childRemovedEvent, value);
			}
			remove
			{
				SceneNode node = _node;
				node._childRemovedEvent = (EventHandler<NodeEventArgs>)Delegate.Remove(node._childRemovedEvent, value);
			}
		}

		/// <summary>
		/// Creates a new NodeChildren that acts as a proxy for the children of the specified node.
		/// </summary>
		public NodeChildren(SceneNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			_node = node;
		}

		/// <summary>
		/// Removes all children from this node.
		/// </summary>
		public override void Clear()
		{
			while (Count > 0)
			{
				RemoveAt(Count - 1);
			}
		}

		/// <summary>
		/// Adds the specified node at the specified index.
		/// </summary>
		public override void Insert(int index, SceneNode child)
		{
			if (child == null)
			{
				throw new ArgumentNullException("child");
			}
			if (child._parent != null)
			{
				throw new InvalidOperationException("The specified child must first be removed from its parent before being added to a new OTParentNode.");
			}
			child.Parenting?.Invoke(child, new NodeEventArgs(_node));
			_node._children.Insert(index, child);
			child._parent = _node;
			child.SetRootRecursive(_node.Root);
			child.OnParented();
			child.Parented?.Invoke(child, new NodeEventArgs(_node));
			_node._childAddedEvent?.Invoke(_node, new NodeEventArgs(child));
		}

		/// <summary>
		/// Removes the child at the specified index.
		/// </summary>
		public override void RemoveAt(int index)
		{
			SceneNode child = _node._children[index];
			child.Unparenting?.Invoke(child, new NodeEventArgs(_node));
			child.OnUnparenting();
			_node._children.RemoveAt(index);
			child._parent = null;
			child.SetRootRecursive(null);
			child.Unparented?.Invoke(child, new NodeEventArgs(_node));
			_node._childRemovedEvent?.Invoke(_node, new NodeEventArgs(child));
		}
	}

	/// <summary>
	/// A proxy collection for the components attached to a node.
	/// </summary>
	public class NodeComponents : CollectionBase<SceneComponent>
	{
		private readonly SceneNode _node;

		/// <summary>
		/// Gets the number of components attached to the node.
		/// </summary>
		public override int Count => _node._components.Count;

		/// <summary>
		/// Invoked when a component is attached to the node.
		/// </summary>
		public event EventHandler<ComponentEventArgs> Added
		{
			add
			{
				SceneNode node = _node;
				node._componentAddedEvent = (EventHandler<ComponentEventArgs>)Delegate.Combine(node._componentAddedEvent, value);
			}
			remove
			{
				SceneNode node = _node;
				node._componentAddedEvent = (EventHandler<ComponentEventArgs>)Delegate.Remove(node._componentAddedEvent, value);
			}
		}

		/// <summary>
		/// Invoked when a component is detached from the node.
		/// </summary>
		public event EventHandler<ComponentEventArgs> Removed
		{
			add
			{
				SceneNode node = _node;
				node._componentRemovedEvent = (EventHandler<ComponentEventArgs>)Delegate.Combine(node._componentRemovedEvent, value);
			}
			remove
			{
				SceneNode node = _node;
				node._componentRemovedEvent = (EventHandler<ComponentEventArgs>)Delegate.Remove(node._componentRemovedEvent, value);
			}
		}

		/// <summary>
		/// Creates a new NodeComponents that acts as a proxy for the components in the specified node.
		/// </summary>
		public NodeComponents(SceneNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			_node = node;
		}

		/// <summary>
		/// Attaches the specified component to the node.
		/// The component may not already be attached to a node.
		/// </summary>
		public override void Add(SceneComponent component)
		{
			if (component == null)
			{
				throw new ArgumentNullException("component");
			}
			if (component.Node != null)
			{
				throw new InvalidOperationException("The specified component is already attached to a node.");
			}
			component.InvokeAttaching(_node);
			_node._components.Add(component);
			component._node = _node;
			component.InvokeAttached(_node);
			_node._componentAddedEvent?.Invoke(_node, new ComponentEventArgs(component));
		}

		/// <summary>
		/// Removes all components from the node.
		/// </summary>
		public override void Clear()
		{
			while (Count > 0)
			{
				Remove(this.First());
			}
		}

		/// <summary>
		/// Removes the specified component from the node.
		/// </summary>
		/// <returns>True if the component was attached to the node; otherwise false.</returns>
		public override bool Remove(SceneComponent component)
		{
			if (component == null)
			{
				throw new ArgumentNullException("component");
			}
			if (component.Node != _node)
			{
				return false;
			}
			component.InvokeDetaching(_node);
			component._node = null;
			_node._components.Remove(component);
			component.InvokeDetached(_node);
			_node._componentRemovedEvent?.Invoke(_node, new ComponentEventArgs(component));
			return true;
		}

		/// <summary>
		/// Returns an enumerator that iterates through the components attached to the node.
		/// </summary>
		public override IEnumerator<SceneComponent> GetEnumerator()
		{
			return _node._components.GetEnumerator();
		}

		/// <summary>
		/// Returns an attached component of the specified type.
		/// </summary>
		public SceneComponent Get(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (type.IsInstanceOfType(c))
				{
					return c;
				}
			}
			throw new InvalidOperationException($"There are no scene components of type {type}.");
		}

		/// <summary>
		/// Returns an attached component of the specified type.
		/// </summary>
		public T Get<T>() where T : SceneComponent
		{
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (c is T c2)
				{
					return c2;
				}
			}
			throw new InvalidOperationException($"There are no scene components of type {typeof(T)}.");
		}

		/// <summary>
		/// Attempts to retrieve an attached component of the specified type.
		/// </summary>
		/// <param name="component">This out parameter will be set to the found component or null if no component was found.</param>
		/// <returns>Whether or not a component of the specified type was found.</returns>
		public bool TryGet(Type type, [MaybeNullWhen(false)] out SceneComponent component)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (type.IsInstanceOfType(c))
				{
					component = c;
					return true;
				}
			}
			component = null;
			return false;
		}

		/// <summary>
		/// Attempts to retrieve an attached component of the specified type.
		/// </summary>
		/// <param name="component">This out parameter will be set to the found component or null if no component was found.</param>
		/// <returns>Whether or not a component of the specified type was found.</returns>
		public bool TryGet<T>([MaybeNullWhen(false)] out T component) where T : SceneComponent
		{
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (c is T c2)
				{
					component = c2;
					return true;
				}
			}
			component = null;
			return false;
		}

		/// <summary>
		/// Returns whether the node has attached a component of the specified type.
		/// </summary>
		public bool Has(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (type.IsInstanceOfType(c))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether the node has attached a component of the specified type.
		/// </summary>
		public bool Has<T>() where T : SceneComponent
		{
			int count = _node._components.Count;
			for (int i = 0; i < count; i++)
			{
				SceneComponent c = _node._components[i];
				if (c is T)
				{
					return true;
				}
			}
			return false;
		}
	}

	private static readonly SceneNode EMPTY_NODE = new SceneNode();

	private SceneNode? _parent;

	internal SceneRoot? _root;

	private readonly List<SceneNode> _children = new List<SceneNode>();

	private EventHandler<NodeEventArgs>? _childAddedEvent;

	private EventHandler<NodeEventArgs>? _childRemovedEvent;

	private readonly List<SceneComponent> _components = new List<SceneComponent>();

	private EventHandler<ComponentEventArgs>? _componentAddedEvent;

	private EventHandler<ComponentEventArgs>? _componentRemovedEvent;

	private readonly Lock _cacheLock = new Lock();

	private Matrix _cachedLocalTransform;

	private bool _hasCachedLocalTransform;

	private Matrix _cachedInverseLocalTransform;

	private bool _hasCachedInverseLocalTransform;

	private Matrix _cachedWorldTransform;

	private bool _hasCachedWorldTransform;

	private Matrix _cachedInverseWorldTransform;

	private bool _hasCachedInverseWorldTransform;

	private bool _parentIsActive;

	private Vector2 p_location = Vector2.Zero;

	private Direction p_rotation = new Direction(0f);

	private Vector2 p_scale = Vector2.One;

	/// <summary>
	/// Gets or sets the name of this node. Has no effect on the scene graph.
	/// </summary>
	[Editable]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the parent of this node, or null if it has no OTParentNode.
	/// </summary>
	[Editable]
	public virtual SceneNode? Parent
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _parent;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (_parent != value)
			{
				_parent?.Children.Remove(this);
				value?.Children.Add(this);
			}
		}
	}

	/// <summary>
	/// Gets the root node of the entire scene.
	/// </summary>
	[Editable]
	public SceneRoot? Root => _root;

	/// <summary>
	/// Gets the children currently of this node.
	/// </summary>
	[Editable]
	public NodeChildren Children { get; }

	/// <summary>
	/// Iterates through all of the descendants of this node in depth-first order, including this node.
	/// </summary>
	[Editable]
	public IEnumerable<SceneNode> Descendants
	{
		get
		{
			yield return this;
			foreach (SceneNode child in _children)
			{
				foreach (SceneNode descendant in child.Descendants)
				{
					yield return descendant;
				}
			}
		}
	}

	/// <summary>
	/// Gets the components currently attached to this node.
	/// </summary>
	[Editable]
	public NodeComponents Components { get; }

	/// <summary>
	/// Iterates through all of the components of descendants of this node in depth-first order, including this node.
	/// </summary>
	[Editable]
	public IEnumerable<SceneComponent> DescendantComponents
	{
		get
		{
			foreach (SceneNode descendent in Descendants)
			{
				foreach (SceneComponent component in descendent.Components)
				{
					yield return component;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the location of this node relative to its parent.
	/// </summary>
	[Editable]
	public Vector2 Location
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return p_location;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (!value.Equals(in p_location))
			{
				p_location = value;
				DoLocalTransformChanged();
			}
		}
	}

	/// <summary>
	/// Gets or sets the location of this node in world-space.
	/// </summary>
	public Vector2 WorldLocation
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Parent?.TransformPointToWorld(Location) ?? Location;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Location = Parent?.TransformPointFromWorld(value) ?? value;
		}
	}

	/// <summary>
	/// Gets or sets the X coordinate of this node relative to its parent.
	/// </summary>
	public float X
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Location.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Location = new Vector2(value, Location.Y);
		}
	}

	/// <summary>
	/// Gets or sets the X coordinate of this node in world-space.
	/// </summary>
	public float WorldX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return WorldLocation.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			WorldLocation = new Vector2(value, WorldLocation.Y);
		}
	}

	/// <summary>
	/// Gets or sets the Y coordinate of this node relative to its parent.
	/// </summary>
	public float Y
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Location.Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Location = new Vector2(Location.X, value);
		}
	}

	/// <summary>
	/// Gets or sets the Y coordinate of this node in world-space.
	/// </summary>
	public float WorldY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return WorldLocation.Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			WorldLocation = new Vector2(WorldLocation.X, value);
		}
	}

	/// <summary>
	/// Gets or sets the rotation of this node relative to its parent.
	/// </summary>
	[Editable]
	public Direction Rotation
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return p_rotation;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (!value.Equals(p_rotation))
			{
				p_rotation = value;
				DoLocalTransformChanged();
			}
		}
	}

	/// <summary>
	/// Gets or sets the rotation of this node in world space.
	/// </summary>
	public Direction WorldRotation
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Parent?.TransformRotationToWorld(Rotation) ?? Rotation;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Rotation = Parent?.TransformRotationFromWorld(value) ?? value;
		}
	}

	/// <summary>
	/// Gets or sets the scale of this node relative to its parent.
	/// </summary>
	[Editable]
	public Vector2 Scale
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return p_scale;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			if (!value.Equals(in p_scale))
			{
				p_scale = value;
				DoLocalTransformChanged();
			}
		}
	}

	/// <summary>
	/// Gets or sets the scale of this node in world space.
	/// This property may get and set odd results if any of its parents'
	/// scales are non-uniform and any of its parents' have non-zero rotations.
	/// </summary>
	public Vector2 WorldScale
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Parent?.TransformScaleToWorld(Scale) ?? Scale;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Scale = Parent?.TransformScaleFromWorld(value) ?? value;
		}
	}

	/// <summary>
	/// Gets or sets the width of this node relative to its parent.
	/// </summary>
	public float Width
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Scale.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Scale = new Vector2(value, Scale.Y);
		}
	}

	/// <summary>
	/// Gets or sets the width of this node in world space.
	/// This property may get and set odd results if any of its parents'
	/// scales are non-uniform and any of its parents' have non-zero rotations.
	/// </summary>
	public float WorldWidth
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return WorldScale.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			WorldScale = new Vector2(value, WorldScale.Y);
		}
	}

	/// <summary>
	/// Gets or sets the height of this node relative to its parent.
	/// </summary>
	public float Height
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Scale.Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Scale = new Vector2(Scale.X, value);
		}
	}

	/// <summary>
	/// Gets or sets the height of this node in world space.
	/// This property may get and set odd results if any of its parents'
	/// scales are non-uniform and any of its parents' have non-zero rotations.
	/// </summary>
	public float WorldHeight
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return WorldScale.Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			WorldScale = new Vector2(WorldScale.X, value);
		}
	}

	/// <summary>
	/// Gets or sets the scale of this node relative to its parent as the same value in each dimension.
	/// An exception will be thrown if this property is got but the scale is not uniform.
	/// </summary>
	public float UniformScale
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			Vector2 scale = Scale;
			if (!scale.X.Equals(scale.Y))
			{
				throw new InvalidOperationException("Cannot get the uniform scale because the scale is not uniform.");
			}
			return scale.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Scale = new Vector2(value, value);
		}
	}

	/// <summary>
	/// Gets or sets the scale of this node in world space as the same value in each dimension.
	/// An exception will be thrown if this property is got but the scale is not uniform.
	/// </summary>
	public float WorldUniformScale
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			Vector2 scale = WorldScale;
			if (!scale.X.Equals(scale.Y))
			{
				throw new InvalidOperationException("Cannot get the uniform scale because the scale is not uniform.");
			}
			return scale.X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			WorldScale = new Vector2(value, value);
		}
	}

	/// <summary>
	/// Gets the transformation Matrix used to transform local coordinates to parent coordinates.
	/// </summary>
	public Matrix LocalTransform
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			UpdateCachedLocalTransform();
			return _cachedLocalTransform;
		}
	}

	/// <summary>
	/// Gets the transformation Matrix used to transform parent coordinates to local coordinates.
	/// </summary>
	public Matrix InverseLocalTransform
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			UpdateCachedInverseLocalTransform();
			return _cachedInverseLocalTransform;
		}
	}

	/// <summary>
	/// Gets the transformation Matrix used to transform local coordinates to world coordinates.
	/// </summary>
	public Matrix WorldTransform
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			UpdateCachedWorldTransform();
			return _cachedWorldTransform;
		}
	}

	/// <summary>
	/// Gets the transformation Matrix used to transform world coordinates to local coordinates.
	/// </summary>
	public Matrix InverseWorldTransform
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			UpdateCachedInverseWorldTransform();
			return _cachedInverseWorldTransform;
		}
	}

	/// <summary>
	/// Gets whether this node is currently active, which is only true
	/// if its SelfActive property is true, it has a parent, and its OTParentNode's IsActive property is true.
	/// </summary>
	[Editable]
	[MemberNotNullWhen(true, "Root")]
	public virtual bool IsActive
	{
		[MemberNotNullWhen(true, "Root")]
		get
		{
			if (_parentIsActive && SelfActive)
			{
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether this particular node is active. This node's IsActive property
	/// will only be true if its SelfActive property is true, it has a parent,
	/// and its parent's IsActive property is true.
	/// </summary>
	[Editable]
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
			if (_parentIsActive)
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
	/// Invoked when this node is about to be added as a child of another node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Parenting;

	/// <summary>
	/// Invoked when this node has been added as a child of another node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Parented;

	/// <summary>
	/// Invoked when this node is about to be removed as a child of another node.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Unparenting;

	/// <summary>
	/// Invoked when this node has been removed as a child of another from.
	/// </summary>
	public event EventHandler<NodeEventArgs>? Unparented;

	/// <summary>
	/// Invoked when this node becomes parented directly or indirectly to a SceneRoot.
	/// </summary>
	public event EventHandler<RootEventArgs>? Rooted;

	/// <summary>
	/// Invoked when this node becomes unparented directly or indirectly from a SceneRoot.
	/// </summary>
	public event EventHandler<RootEventArgs>? Unrooting;

	/// <summary>
	/// Invoked when this node's local transform has changed.
	/// </summary>
	public event EventHandler<EventArgs>? LocalTransformChanged;

	/// <summary>
	/// Invoked when this node's world transform has changed.
	/// </summary>
	public event EventHandler<EventArgs>? WorldTransformChanged;

	/// <summary>
	/// Invoked when this node's IsActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? Activated;

	/// <summary>
	/// Invoked when this node's IsActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated;

	/// <summary>
	/// Creates a new, empty SceneNode.
	/// </summary>
	/// <param name="name">The name of this node. Has no effect on the scene graph.</param>
	public SceneNode(string? name = "unnamed node")
	{
		Name = name;
		Children = new NodeChildren(this);
		Components = new NodeComponents(this);
		_parentIsActive = GetInitParentIsActive();
	}

	/// <summary>
	/// Disposes any unmanaged resources allocated by this node, its child nodes, and their components.
	/// </summary>
	public virtual void Dispose()
	{
		foreach (SceneNode child in Children)
		{
			child.Dispose();
		}
		foreach (SceneComponent c in Components)
		{
			(c as IDisposable)?.Dispose();
		}
	}

	/// <summary>
	/// Returns the location of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned location should be relative,
	/// or null to return the location relative to the parent.
	/// </param>
	public Vector2 GetLocation(SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			return relativeTo.TransformPointFrom(Vector2.Zero, this);
		}
		return Location;
	}

	/// <summary>
	/// Returns the X coordinate of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned X coordinate should be relative,
	/// or null to return the X coordinate relative to the parent.
	/// </param>
	public float GetX(SceneNode? relativeTo = null)
	{
		return GetLocation(relativeTo).X;
	}

	/// <summary>
	/// Returns the Y coordinate of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned Y coordinate should be relative,
	/// or null to return the Y coordinate relative to the parent.
	/// </param>
	public float GetY(SceneNode? relativeTo = null)
	{
		return GetLocation(relativeTo).Y;
	}

	/// <summary>
	/// Returns the rotation of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned rotation should be relative,
	/// or null to return the rotation relative to the parent.
	/// </param>
	public Direction GetRotation(SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			return relativeTo.TransformRotationFrom((Direction)0f, this);
		}
		return Rotation;
	}

	/// <summary>
	/// Returns the scale of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned scale should be relative,
	/// or null to return the scale relative to the parent.
	/// </param>
	public Vector2 GetScale(SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			return relativeTo.TransformScaleFrom(Vector2.One, this);
		}
		return Scale;
	}

	/// <summary>
	/// Returns the width of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned width should be relative,
	/// or null to return the width relative to the parent.
	/// </param>
	public float GetWidth(SceneNode? relativeTo = null)
	{
		return GetScale(relativeTo).X;
	}

	/// <summary>
	/// Returns the height of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the returned height should be relative,
	/// or null to return the height relative to the parent.
	/// </param>
	public float GetHeight(SceneNode? relativeTo = null)
	{
		return GetScale(relativeTo).Y;
	}

	/// <summary>
	/// Simultaneously sets the Location and Rotation of this SceneNode.
	/// This is faster than setting Location and Rotation individually.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the location and rotation are relative, or null to set them relative
	/// to the parent.
	/// </param>
	public void SetTransform(Vector2 location, Direction rotation, SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			SceneNode transformNode = Parent ?? EMPTY_NODE;
			location = transformNode.TransformPointFrom(location, relativeTo);
			rotation = transformNode.TransformRotationFrom(rotation, relativeTo);
		}
		if (!location.Equals(in p_location) || !rotation.Equals(p_rotation))
		{
			p_location = location;
			p_rotation = rotation;
			DoLocalTransformChanged();
		}
	}

	/// <summary>
	/// Simultaneously sets the Location, Rotation, and Scale of this SceneNode.
	/// This is faster than setting Location, Rotation, and Scale individually.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the location, rotation, and scale are relative, or null to set them relative
	/// to the parent.
	/// </param>
	public void SetTransform(Vector2 location, Direction rotation, Vector2 scale, SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			SceneNode transformNode = Parent ?? EMPTY_NODE;
			location = transformNode.TransformPointFrom(location, relativeTo);
			rotation = transformNode.TransformRotationFrom(rotation, relativeTo);
			scale = transformNode.TransformScaleFrom(scale, relativeTo);
		}
		if (!location.Equals(in p_location) || !rotation.Equals(p_rotation) || !scale.Equals(in p_scale))
		{
			p_location = location;
			p_rotation = rotation;
			p_scale = scale;
			DoLocalTransformChanged();
		}
	}

	/// <summary>
	/// Simultaneously sets the Location, Rotation, and UniformScale of this SceneNode.
	/// This is faster than setting Location, Rotation, and UniformScale individually.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the location, rotation, and uniform scale are relative, or null to set them relative
	/// to the parent.
	/// </param>
	public void SetTransform(Vector2 location, Direction rotation, float uniformScale, SceneNode? relativeTo = null)
	{
		SetTransform(location, rotation, new Vector2(uniformScale, uniformScale), relativeTo);
	}

	/// <summary>
	/// Sets the location of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the location is relative, or null to set the location relative
	/// to the parent.
	/// </param>
	public void SetLocation(Vector2 location, SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			Location = (Parent ?? EMPTY_NODE).TransformPointFrom(location, relativeTo);
		}
		else
		{
			Location = location;
		}
	}

	/// <summary>
	/// Sets the location of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the location is relative, or null to set the location relative
	/// to the parent.
	/// </param>
	public void SetLocation(float x, float y, SceneNode? relativeTo = null)
	{
		SetLocation(new Vector2(x, y), relativeTo);
	}

	/// <summary>
	/// Sets the X coordinate of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the X coordinate is relative, or null to set the X coordinate
	/// relative to the parent.
	/// </param>
	public void SetX(float x, SceneNode? relativeTo = null)
	{
		SetLocation(x, GetY(relativeTo), relativeTo);
	}

	/// <summary>
	/// Sets the Y coordinate of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the Y coordinate is relative, or null to set the Y coordinate
	/// relative to the parent.
	/// </param>
	public void SetY(float y, SceneNode? relativeTo = null)
	{
		SetLocation(GetX(relativeTo), y, relativeTo);
	}

	/// <summary>
	/// Sets the rotation of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the rotation is relative, or null to set the rotation
	/// relative to the parent.
	/// </param>
	public void SetRotation(Direction rotation, SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			Rotation = (Parent ?? EMPTY_NODE).TransformRotationFrom(rotation, relativeTo);
		}
		else
		{
			Rotation = rotation;
		}
	}

	/// <summary>
	/// Sets the scale of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the scale is relative, or null to set the scale relative
	/// to the parent.
	/// </param>
	public void SetScale(Vector2 scale, SceneNode? relativeTo = null)
	{
		if (relativeTo != null && relativeTo != Parent)
		{
			Scale = (Parent ?? EMPTY_NODE).TransformScaleFrom(scale, relativeTo);
		}
		else
		{
			Scale = scale;
		}
	}

	/// <summary>
	/// Sets the scale of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the scale is relative, or null to set the scale relative
	/// to the parent.
	/// </param>
	public void SetScale(float width, float height, SceneNode? relativeTo = null)
	{
		SetScale(new Vector2(width, height), relativeTo);
	}

	/// <summary>
	/// Sets the width of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the width is relative, or null to set the width relative
	/// to the parent.
	/// </param>
	public void SetWidth(float width, SceneNode? relativeTo = null)
	{
		SetScale(width, GetHeight(relativeTo), relativeTo);
	}

	/// <summary>
	/// Sets the height of this node, possibly relative to a specified node.
	/// </summary>
	/// <param name="relativeTo">
	/// The node to which the height is relative, or null to set the height relative
	/// to the parent.
	/// </param>
	public void SetHeight(float height, SceneNode? relativeTo = null)
	{
		SetScale(GetWidth(relativeTo), height, relativeTo);
	}

	/// <summary>
	/// Sets the rotation of this node such that it "looks at" the specified node.
	/// </summary>
	/// <param name="offset">
	/// The angular value that will be added to the orientation after it is set to look
	/// directly at the specified node.
	/// </param>
	public void LookAt(SceneNode node, Angle offset = default(Angle))
	{
		Vector2 relLoc = node.GetLocation(Parent ?? EMPTY_NODE);
		Rotation = Location.DirectionTo(in relLoc) + offset;
	}

	/// <summary>
	/// Transforms the specified point from local coordinates to world coordinates.
	/// </summary>
	public Vector2 TransformPointToWorld(Vector2 point)
	{
		UpdateCachedWorldTransform();
		return _cachedWorldTransform.TransformPoint(in point);
	}

	/// <summary>
	/// Transforms the specified point from world coordinates to local coordinates.
	/// </summary>
	public Vector2 TransformPointFromWorld(Vector2 point)
	{
		UpdateCachedInverseWorldTransform();
		return _cachedInverseWorldTransform.TransformPoint(in point);
	}

	/// <summary>
	/// Assuming that the specified point is in the coordinate system of the specified node,
	/// transforms that point into the coordinate system of this node and returns the result.
	/// </summary>
	public Vector2 TransformPointFrom(Vector2 point, SceneNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node == this)
		{
			return point;
		}
		return TransformPointFromWorld(node.TransformPointToWorld(point));
	}

	/// <summary>
	/// Transforms the specified shape from local coordinates to world coordinates.
	/// </summary>
	public T TransformShapeToWorld<T>(T shape) where T : IShape
	{
		UpdateCachedWorldTransform();
		return _cachedWorldTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified shape from world coordinates to local coordinates.
	/// </summary>
	public T TransformShapeFromWorld<T>(T shape) where T : IShape
	{
		UpdateCachedInverseWorldTransform();
		return _cachedInverseWorldTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Assuming that the specified shape is in the coordinate system of the specified node,
	/// transforms that shape into the coordinate system of this node and returns the result.
	/// </summary>
	public T TransformShapeFrom<T>(T shape, SceneNode node) where T : IShape
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node == this)
		{
			return shape;
		}
		return TransformShapeFromWorld(node.TransformShapeToWorld(shape));
	}

	/// <summary>
	/// Transforms the specified offset from local coordinates to world coordinates.
	/// This method is different than TransformPointToWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformOffsetToWorld(Vector2 offset)
	{
		UpdateCachedWorldTransform();
		return _cachedWorldTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Transforms the specified offset from world coordinates to local coordinates.
	/// This method is different than TransformPointFromWorld in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformOffsetFromWorld(Vector2 offset)
	{
		UpdateCachedInverseWorldTransform();
		return _cachedInverseWorldTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Assuming that the specified offset is in the coordinate system of the specified node,
	/// transforms that vector into the coordinate system of this node and returns the result.
	/// This method is different than TransformPointFrom in that it treats the vector
	/// as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformOffsetFrom(Vector2 offset, SceneNode node)
	{
		if (node == this)
		{
			return offset;
		}
		return TransformOffsetFromWorld(node.TransformOffsetToWorld(offset));
	}

	/// <summary>
	/// Transforms the specified rotation from local angles to world angles.
	/// </summary>
	public Direction TransformRotationToWorld(Direction rotation)
	{
		return rotation + GetCumulativeRotation();
	}

	/// <summary>
	/// Transforms the specified rotation from world angles to local angles.
	/// </summary>
	public Direction TransformRotationFromWorld(Direction rotation)
	{
		return rotation - GetCumulativeRotation();
	}

	/// <summary>
	/// Assuming that the specified rotation is in the coordinate system of the specified node,
	/// transforms that rotation into the coordinate system of this node and returns the result.
	/// </summary>
	public Direction TransformRotationFrom(Direction rotation, SceneNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node == this)
		{
			return rotation;
		}
		return TransformRotationFromWorld(node.TransformRotationToWorld(rotation));
	}

	/// <summary>
	/// Transforms the specified scale for world scale to local scale.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public Vector2 TransformScaleToWorld(Vector2 scale)
	{
		return scale * GetCumulativeScaling();
	}

	/// <summary>
	/// Transforms the specified scale for world scale to local scale.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public float TransformScaleToWorld(float scale)
	{
		return scale * GetCumulativeScaling().X;
	}

	/// <summary>
	/// Transforms the specified scale for local scale to world scale.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public Vector2 TransformScaleFromWorld(Vector2 scale)
	{
		return scale / GetCumulativeScaling();
	}

	/// <summary>
	/// Transforms the specified scale for local scale to world scale.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public float TransformScaleFromWorld(float scale)
	{
		return scale / GetCumulativeScaling().X;
	}

	/// <summary>
	/// Assuming that the specified scale is in the coordinate system of the specified node,
	/// transforms that scale into the coordinate system of this node and returns the result.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public Vector2 TransformScaleFrom(Vector2 scale, SceneNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node != this)
		{
			return scale * node.GetCumulativeScaling() / GetCumulativeScaling();
		}
		return scale;
	}

	/// <summary>
	/// Assuming that the specified scale is in the coordinate system of the specified node,
	/// transforms that scale into the coordinate system of this node and returns the result.
	/// The returned scale may be unusual if any involved nodes have non-uniform scales and any have differing orientations.
	/// </summary>
	public float TransformScaleFrom(float scale, SceneNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node != this)
		{
			float transformed = scale * node.GetCumulativeScaling().X;
			return transformed / GetCumulativeScaling().X;
		}
		return scale;
	}

	/// <summary>
	/// Returns the string representation of this node.
	/// </summary>
	public override string ToString()
	{
		return "{" + Name + "}";
	}

	/// <summary>
	/// Creates a new SceneNode that is a copy of this OTNode including all its components, descendants, and descendant components.
	/// The resulting node will not be parented to any node but will otherwise be identical.
	/// </summary>
	public virtual SceneNode Clone()
	{
		Dictionary<object, object> clones = new Dictionary<object, object>();
		return Clone(clones);
	}

	/// <summary>
	/// Creates a new SceneNode that is a copy of this OTNode including all its components, descendants, and descendant components.
	/// The resulting node will not be parented to any node but will otherwise be identical.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	public SceneNode Clone(IDictionary<object, object> clones)
	{
		if (clones == null)
		{
			throw new ArgumentNullException("clones");
		}
		if (clones.TryGetValue(this, out object existingClone))
		{
			return (SceneNode)existingClone;
		}
		SceneNode node = GetNewCloneableInstance();
		clones.Add(this, node);
		node.Name = Name;
		node.Location = Location;
		node.Rotation = Rotation;
		node.Scale = Scale;
		node.SelfActive = SelfActive;
		foreach (SceneComponent c in Components)
		{
			node.Components.Add(c.Clone(clones));
		}
		foreach (SceneNode n in Children)
		{
			node.Children.Add(n.Clone(clones));
		}
		return node;
	}

	/// <summary>
	/// Creates a new SceneNode that is a copy of this OTNode including all its components, descendants, and descendant components.
	/// The resulting node will not be parented to any node but will otherwise be identical.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a new empty SceneNode and parents it to this node, returning the new child.
	/// </summary>
	public SceneNode InstantiateChild(string name = "unnamed node", Vector2 location = default(Vector2), Direction rotation = default(Direction))
	{
		return new SceneNode(name)
		{
			Parent = this,
			Location = location,
			Rotation = rotation
		};
	}

	/// <summary>
	/// Instantiates a new child of this node by first cloning the specified prototype node and then parenting the clone to this node.
	/// </summary>
	public SceneNode InstantiateChild(SceneNode prototype)
	{
		if (prototype == null)
		{
			throw new ArgumentNullException("prototype");
		}
		SceneNode node = prototype.Clone();
		node.Parent = this;
		return node;
	}

	/// <summary>
	/// Instantiates a new child of this node by first cloning the specified prototype node and then parenting the clone to this node.
	/// </summary>
	public SceneNode InstantiateChild(SceneNode prototype, Vector2 location, Direction rotation)
	{
		if (prototype == null)
		{
			throw new ArgumentNullException("prototype");
		}
		SceneNode node = prototype.Clone();
		node.Parent = this;
		node.Location = location;
		node.Rotation = rotation;
		return node;
	}

	/// <summary>
	/// Sets the root of this node and all descendants.
	/// </summary>
	private void SetRootRecursive(SceneRoot? root)
	{
		if (_root == root)
		{
			return;
		}
		if (_root != null)
		{
			Unrooting?.Invoke(this, new RootEventArgs(_root));
		}
		_root = root;
		if (_root != null)
		{
			Rooted?.Invoke(this, new RootEventArgs(_root));
		}
		foreach (SceneNode child in _children)
		{
			child.SetRootRecursive(root);
		}
	}

	/// <summary>
	/// Computes a child's world transform depending on its local transform and our world transform.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected Matrix GetChildWorldTransform(Matrix childLocalTransform)
	{
		UpdateCachedWorldTransform();
		return _cachedWorldTransform * childLocalTransform;
	}

	/// <summary>
	/// Computes a child's inverse world transform depending on its local transform and our world transform.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected Matrix GetChildInverseWorldTransform(Matrix childInverseLocalTransform)
	{
		UpdateCachedInverseWorldTransform();
		return childInverseLocalTransform * _cachedInverseWorldTransform;
	}

	/// <summary>
	/// Updates the value of the _cachedLocalTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedLocalTransform()
	{
		if (_hasCachedLocalTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedLocalTransform)
			{
				_cachedLocalTransform = Matrix.Transformation2D(Scale, Rotation, Location);
				_hasCachedLocalTransform = true;
			}
		}
	}

	/// <summary>
	/// Updates the value of the _cachedInverseLocalTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedInverseLocalTransform()
	{
		if (_hasCachedInverseLocalTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedInverseLocalTransform)
			{
				_cachedInverseLocalTransform = Matrix.InverseTransformation2D(Scale, Rotation, Location);
				_hasCachedInverseLocalTransform = true;
			}
		}
	}

	/// <summary>
	/// Updates the value of the _cachedWorldTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedWorldTransform()
	{
		if (_hasCachedWorldTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedWorldTransform)
			{
				UpdateCachedLocalTransform();
				_cachedWorldTransform = _parent?.GetChildWorldTransform(_cachedLocalTransform) ?? _cachedLocalTransform;
				_hasCachedWorldTransform = true;
			}
		}
	}

	/// <summary>
	/// Updates the value of the _cachedInverseWorldTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedInverseWorldTransform()
	{
		if (_hasCachedInverseWorldTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedInverseWorldTransform)
			{
				UpdateCachedInverseLocalTransform();
				_cachedInverseWorldTransform = _parent?.GetChildInverseWorldTransform(_cachedInverseLocalTransform) ?? _cachedInverseLocalTransform;
				_hasCachedInverseWorldTransform = true;
			}
		}
	}

	/// <summary>
	/// Returns the total rotation needed to transform local rotations to world rotations.
	/// </summary>
	private float GetCumulativeRotation()
	{
		float ret = Rotation;
		if (Parent != null)
		{
			ret += Parent.GetCumulativeRotation();
		}
		return ret;
	}

	/// <summary>
	/// Returns the total scaling needed to transform local scales to world scales.
	/// </summary>
	private Vector2 GetCumulativeScaling()
	{
		Vector2 ret = Scale;
		if (Parent != null)
		{
			ret *= Parent.GetCumulativeScaling();
		}
		return ret;
	}

	/// <summary>
	/// Called after this node is attached to a parent.
	/// </summary>
	private void OnParented()
	{
		DoWorldTransformChanged();
		_parentIsActive = _parent.IsActive;
		if (_parentIsActive && SelfActive)
		{
			InvokeActivated();
		}
	}

	/// <summary>
	/// Called immediately before this node is detached from a parent.
	/// </summary>
	private void OnUnparenting()
	{
		if (_parentIsActive)
		{
			_parentIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when this node's parent's world transform has changed.
	/// </summary>
	private void OnParentWorldTransformChanged()
	{
		DoWorldTransformChanged();
	}

	/// <summary>
	/// Called when this node's parent has become activated.
	/// </summary>
	private void OnParentActivated()
	{
		if (!_parentIsActive)
		{
			_parentIsActive = true;
			if (SelfActive)
			{
				InvokeActivated();
			}
		}
	}

	/// <summary>
	/// Called when this node's parent has become deactivated.
	/// </summary>
	private void OnParentDeactivated()
	{
		if (_parentIsActive)
		{
			_parentIsActive = false;
			if (SelfActive)
			{
				InvokeDeactivated();
			}
		}
	}

	/// <summary>
	/// Should be be called whenever an action changes this node's local transformation.
	/// This automatically calls DoWorldTransformChanged().
	/// </summary>
	private void DoLocalTransformChanged()
	{
		_hasCachedLocalTransform = false;
		_hasCachedInverseLocalTransform = false;
		LocalTransformChanged?.Invoke(this, EventArgs.Empty);
		DoWorldTransformChanged();
	}

	/// <summary>
	/// Should be called whenever an action changes this node's world transformation.
	/// This assumes that any modifications to the local transform have already been dealt with.
	/// </summary>
	private void DoWorldTransformChanged()
	{
		_hasCachedWorldTransform = false;
		_hasCachedInverseWorldTransform = false;
		int childCount = _children.Count;
		for (int i = 0; i < childCount; i++)
		{
			_children[i].OnParentWorldTransformChanged();
		}
		WorldTransformChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Gets the initial state for the _parentIsActive field.
	/// </summary>
	protected virtual bool GetInitParentIsActive()
	{
		return false;
	}

	/// <summary>
	/// Returns a new instance of this SceneNode whose properties, components, and children may be set to copy this SceneNode.
	/// </summary>
	protected virtual SceneNode GetNewCloneableInstance()
	{
		return new SceneNode();
	}

	/// <summary>
	/// Invokes the Activated event and calls OnNodeActivated on all components.
	/// </summary>
	private void InvokeActivated()
	{
		int componentCount = _components.Count;
		for (int i = 0; i < componentCount; i++)
		{
			_components[i].OnNodeActivated();
		}
		int childCount = _children.Count;
		for (int j = 0; j < childCount; j++)
		{
			_children[j].OnParentActivated();
		}
		Activated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Deactivated event and calls OnNodeDeactivated on all components.
	/// </summary>
	private void InvokeDeactivated()
	{
		int componentCount = _components.Count;
		for (int i = 0; i < componentCount; i++)
		{
			_components[i].OnNodeDeactivated();
		}
		int childCount = _children.Count;
		for (int j = 0; j < childCount; j++)
		{
			_children[j].OnParentDeactivated();
		}
		Deactivated?.Invoke(this, EventArgs.Empty);
	}
}
