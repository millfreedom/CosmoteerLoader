using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components;
using Halfling.Gui.Components.Animation;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Masking;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Components.Triggers;
using Halfling.Input;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Gui;

/// <summary>
/// The base class for all GUI widgets. Manages the position of a widget and all of the components attached.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class Widget : IChildWidget, IRectProvider, IWidgetStatus, IFrameEvents, IActiveStateToggled
{
	/// <summary>
	/// A proxy collection for the components attached to a widget.
	/// </summary>
	public class WidgetComponents : ListBase<WidgetComponent>
	{
		private readonly Widget _widget;

		/// <summary>
		/// Gets or sets the WidgetComponent at the specified index.
		/// </summary>
		public override WidgetComponent this[int index]
		{
			get
			{
				return _widget._components[index];
			}
			set
			{
				_widget._components[index] = value;
			}
		}

		/// <summary>
		/// Gets the number of components attached to the widget.
		/// </summary>
		public override int Count => _widget._components.Count;

		/// <summary>
		/// Invoked when a WidgetComponent is attached to the widget.
		/// </summary>
		public event EventHandler<WidgetComponentEventArgs> Added
		{
			add
			{
				Widget widget = _widget;
				widget._componentAddedEvent = (EventHandler<WidgetComponentEventArgs>)Delegate.Combine(widget._componentAddedEvent, value);
			}
			remove
			{
				Widget widget = _widget;
				widget._componentAddedEvent = (EventHandler<WidgetComponentEventArgs>)Delegate.Remove(widget._componentAddedEvent, value);
			}
		}

		/// <summary>
		/// Invoked when a WidgetComponent is detached from the widget.
		/// </summary>
		public event EventHandler<WidgetComponentEventArgs> Removed
		{
			add
			{
				Widget widget = _widget;
				widget._componentRemovedEvent = (EventHandler<WidgetComponentEventArgs>)Delegate.Combine(widget._componentRemovedEvent, value);
			}
			remove
			{
				Widget widget = _widget;
				widget._componentRemovedEvent = (EventHandler<WidgetComponentEventArgs>)Delegate.Remove(widget._componentRemovedEvent, value);
			}
		}

		/// <summary>
		/// Creates a new WidgetComponents that acts as a proxy for the components in the specified widget.
		/// </summary>
		public WidgetComponents(Widget widget)
		{
			if (widget == null)
			{
				throw new ArgumentNullException("widget");
			}
			_widget = widget;
		}

		/// <summary>
		/// Attaches the specified WidgetComponent to the node at the specified index.
		/// The WidgetComponent may not already be attached to a node.
		/// </summary>
		public override void Insert(int index, WidgetComponent component)
		{
			if (component == null)
			{
				throw new ArgumentNullException("component");
			}
			if (component.Widget != null)
			{
				throw new InvalidOperationException("The specified WidgetComponent is already attached to a widget.");
			}
			component.InvokeAttaching(_widget);
			_widget._components.Insert(index, component);
			_widget._renderNode.Insert(index, component._renderNode);
			component._widget = _widget;
			component.InvokeAttached(_widget);
			_widget._componentAddedEvent?.Invoke(_widget, new WidgetComponentEventArgs(component));
		}

		/// <summary>
		/// Removes the WidgetComponent at the specified index from the widget.
		/// </summary>
		public override void RemoveAt(int index)
		{
			WidgetComponent component = _widget._components[index];
			component.InvokeDetaching(_widget);
			component._widget = null;
			_widget._components.RemoveAt(index);
			_widget._renderNode.RemoveAt(index);
			component.InvokeDetached(_widget);
			_widget._componentRemovedEvent?.Invoke(_widget, new WidgetComponentEventArgs(component));
		}

		/// <summary>
		/// Removes all components from the widget.
		/// </summary>
		public override void Clear()
		{
			while (Count > 0)
			{
				RemoveAt(Count - 1);
			}
		}

		/// <summary>
		/// Returns an enumerator that iterates through the components attached to the widget.
		/// </summary>
		public override IEnumerator<WidgetComponent> GetEnumerator()
		{
			return _widget._components.GetEnumerator();
		}

		/// <summary>
		/// Returns an attached WidgetComponent of the specified type.
		/// </summary>
		public WidgetComponent Get(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			return _widget._components.First(type.IsInstanceOfType);
		}

		/// <summary>
		/// Returns an attached WidgetComponent of the specified type.
		/// </summary>
		public T Get<T>() where T : WidgetComponent
		{
			return (T)_widget._components.First((WidgetComponent c) => c is T);
		}

		/// <summary>
		/// Returns all of the attached WidgetComponents of the specified type.
		/// </summary>
		public IEnumerable<WidgetComponent> GetAll(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			return _widget._components.Where(type.IsInstanceOfType);
		}

		/// <summary>
		/// Returns all of the attached WidgetComponents of the specified type.
		/// </summary>
		public IEnumerable<T> GetAll<T>() where T : WidgetComponent
		{
			return _widget._components.OfType<T>();
		}

		/// <summary>
		/// Attempts to retrieve an attached WidgetComponent of the specified type.
		/// </summary>
		/// <param name="component">This out parameter will be set to the found WidgetComponent or null if no WidgetComponent was found.</param>
		/// <returns>Whether or not a WidgetComponent of the specified type was found.</returns>
		public bool TryGet(Type type, [MaybeNullWhen(false)] out WidgetComponent component)
		{
			component = _widget._components.Find(type.IsInstanceOfType);
			return component != null;
		}

		/// <summary>
		/// Attempts to retrieve an attached WidgetComponent of the specified type.
		/// </summary>
		/// <param name="component">This out parameter will be set to the found WidgetComponent or null if no WidgetComponent was found.</param>
		/// <returns>Whether or not a WidgetComponent of the specified type was found.</returns>
		public bool TryGet<T>([MaybeNullWhen(false)] out T component) where T : WidgetComponent
		{
			component = (T)_widget._components.Find((WidgetComponent c) => c is T);
			return component != null;
		}

		/// <summary>
		/// Returns whether the widget has attached a WidgetComponent of the specified type.
		/// </summary>
		public bool Has(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException("type");
			}
			return _widget._components.Exists(type.IsInstanceOfType);
		}

		/// <summary>
		/// Returns whether the widget has attached a WidgetComponent of the specified type.
		/// </summary>
		public bool Has<T>() where T : WidgetComponent
		{
			return _widget._components.Exists((WidgetComponent c) => c is T);
		}
	}

	/// <summary>
	/// Exposes settings that allow the rendering of a Widget to be customized.
	/// </summary>
	public class WidgetRenderSettings
	{
		private readonly Widget _widget;

		private bool _needsRefreshTransform;

		private float p_rotation;

		/// <summary>
		/// Gets or sets the location offset by which the render geometry of the widget and any child widgets will be translated.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public Vector2 LocationOffset
		{
			get;
			set
			{
				if (!value.Equals(in field))
				{
					field = value;
					SetNeedsRefreshTransform();
					_widget.HasIdentityTransform = LocationOffset == Vector2.Zero && ScaleFactor == Vector2.One && Rotation == Angle.Zero;
				}
			}
		}

		/// <summary>
		/// Gets or sets the scale factor by which the render geometry of the widget and any child widgets will be multiplied.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public Vector2 ScaleFactor
		{
			get;
			set
			{
				if (!value.Equals(in field))
				{
					field = value;
					SetNeedsRefreshTransform();
					_widget.HasIdentityTransform = LocationOffset == Vector2.Zero && ScaleFactor == Vector2.One && Rotation == Angle.Zero;
				}
			}
		} = Vector2.One;

		/// <summary>
		/// Gets or sets the angle by which the render geometry of the widget and any child widgets will be rotated.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public Angle Rotation
		{
			get
			{
				return p_rotation;
			}
			set
			{
				if (!value.Equals(p_rotation))
				{
					p_rotation = value;
					SetNeedsRefreshTransform();
					_widget.HasIdentityTransform = LocationOffset == Vector2.Zero && ScaleFactor == Vector2.One && Rotation == Angle.Zero;
				}
			}
		}

		/// <summary>
		/// Gets or sets the anchor point around which the ScaleFactor and Rotation properties will scale and rotate the widget.
		/// The anchor point is a normalized, Widget-relative location with each dimension in the range of [0,1].
		/// The default value is (0.5, 0.5); i.e., the center of the widget.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public Vector2 TransformAnchor
		{
			get;
			set
			{
				if (!value.Equals(in field))
				{
					field = value;
					SetNeedsRefreshTransform();
				}
			}
		} = new Vector2(0.5f, 0.5f);

		/// <summary>
		/// Gets or sets the color by which the colors of the widget and any child widgets will be component-wise multiplied.
		/// If both a parent widget and a descendant widget specify non-white color scales, then the color scales
		/// will be component-wise multiplied together.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public Color ColorScale
		{
			get
			{
				return _widget._renderNode.ColorScale;
			}
			set
			{
				_widget._renderNode.ColorScale = value;
			}
		}

		/// <summary>
		/// Gets or sets how this widget (and possibly its sub-tree as well) should be optimized for performance.
		/// This property will be copied by the CopySettingsFrom() method.
		/// </summary>
		public RenderPerformanceMode PerformanceMode
		{
			get
			{
				return _widget._renderNode.PerformanceMode;
			}
			set
			{
				_widget._renderNode.PerformanceMode = value;
			}
		}

		/// <summary>
		/// Gets or sets the clipping rect outside of which this widget and any child widgets should not be rendered.
		/// </summary>
		public Rect? Clipper
		{
			get
			{
				return _widget._renderNode.Clipper;
			}
			set
			{
				_widget._renderNode.Clipper = value;
			}
		}

		/// <summary>
		/// Creates a new WidgetRenderSettings for the specified Widget.
		/// </summary>
		public WidgetRenderSettings(Widget widget)
		{
			if (widget == null)
			{
				throw new ArgumentNullException("widget");
			}
			_widget = widget;
			_widget.ScreenRectChanged += OnWidgetScreenRectChanged;
			_widget.RootChanged += OnWidgetRootChanged;
		}

		/// <summary>
		/// Copies settings from the specified WidgetRenderSettings.
		/// </summary>
		public void CopySettingsFrom(WidgetRenderSettings other)
		{
			if (other == null)
			{
				throw new ArgumentNullException("other");
			}
			LocationOffset = other.LocationOffset;
			ScaleFactor = other.ScaleFactor;
			Rotation = other.Rotation;
			TransformAnchor = other.TransformAnchor;
			ColorScale = other.ColorScale;
			PerformanceMode = other.PerformanceMode;
			Clipper = other.Clipper;
		}

		/// <summary>
		/// Called when the widget's screen rect has changed.
		/// </summary>
		private void OnWidgetScreenRectChanged(object? sender, RectEventArgs e)
		{
			SetNeedsRefreshTransform();
		}

		/// <summary>
		/// Called when the widget's root node has changed.
		/// </summary>
		private void OnWidgetRootChanged(object? sender, EventArgs e)
		{
			if (_needsRefreshTransform)
			{
				_widget.Root?.AddOneTimePreDrawCallback(RefreshRenderNodeTransform, 600);
			}
		}

		/// <summary>
		/// Sets a flag and registers a callback that will re-calculate the render node's transform.
		/// </summary>
		private void SetNeedsRefreshTransform()
		{
			if (!_needsRefreshTransform)
			{
				_needsRefreshTransform = true;
				_widget.Root?.AddOneTimePreDrawCallback(RefreshRenderNodeTransform, 600);
			}
		}

		/// <summary>
		/// Refreshes the widget's render node's transform.
		/// </summary>
		private void RefreshRenderNodeTransform(IGuiRoot root)
		{
			if (root == _widget.Root)
			{
				_needsRefreshTransform = false;
				Rect screenRect = _widget.ScreenRect;
				Vector2 anchor = new Vector2(screenRect.X + screenRect.Width * TransformAnchor.X, screenRect.Y + screenRect.Height * TransformAnchor.Y);
				Matrix translate = Matrix.Translation(in anchor);
				Matrix transform = Matrix.Transformation2D(ScaleFactor, Rotation, LocationOffset);
				Matrix translateBack = Matrix.Translation(-anchor);
				_widget._renderNode.Transform = translate * transform * translateBack;
			}
		}
	}

	private Rect _screenRect;

	private Rect _screenAnchorRect;

	private Rect _localRect;

	private Rect _localAnchorRect;

	private bool _parentIsActive;

	private bool _parentInputActive;

	private bool _parentRenderingActive;

	private readonly List<WidgetComponent> _components = new List<WidgetComponent>();

	private readonly InternalNode _renderNode;

	private EventHandler<WidgetComponentEventArgs>? _componentAddedEvent;

	private EventHandler<WidgetComponentEventArgs>? _componentRemovedEvent;

	private Dictionary<IInputButton, EventHandler<InputButtonEventArgs>>? _mouseButtonPressedHandlers;

	private Dictionary<IInputButton, EventHandler<InputButtonEventArgs>>? _mouseButtonReleasedHandlers;

	private bool _isCopyingSettings;

	private EventHandler<EventArgs>? e_beforeDraw;

	private EventHandler<EventArgs>? e_beforeDrawDescendants;

	private EventHandler<EventArgs>? e_afterDraw;

	private EventHandler<EventArgs>? e_afterDrawDescendants;

	private EventHandler<EventArgs>? e_beforeInput;

	private EventHandler<EventArgs>? e_beforeInputDescendants;

	private EventHandler<EventArgs>? e_afterInput;

	private EventHandler<EventArgs>? e_afterInputDescendants;

	/// <summary>
	/// When creating a new Widget via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static Widget Default
	{
		get
		{
			if (field == null)
			{
				field = new Widget(null);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets or sets the default InputButton that will be used as the default way of interacting with default widgets
	/// and components.
	/// </summary>
	public static IInputButton GlobalDefaultInteractionButton
	{
		get;
		set
		{
			field = value ?? throw new ArgumentNullException("value");
		}
	} = App.Mouse.LeftButton;

	/// <summary>
	/// Gets or sets the name of this Widget.
	/// This property has no effect within the Halfling GUI library, but may be useful to the user program or for debugging purposes.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string? Name
	{
		get;
		set
		{
			field = value;
			_renderNode.Name = GetType().Name + "._renderNode(" + value + ")";
		}
	}

	/// <summary>
	/// Gets the current parent of this Widget, or null if it does not have a OTParentNode.
	/// </summary>
	public IWidgetParent? Parent { get; private set; }

	/// <summary>
	/// Gets the current GuiRoot object in which this Widget is located, or null if there is no GuiRoot.
	/// </summary>
	public IGuiRoot? Root { get; private set; }

	/// <summary>
	/// Gets or sets the screen-relative rectangle position of this Widget in pixel coordinates.
	/// </summary>
	public Rect ScreenRect
	{
		get
		{
			return _screenRect;
		}
		set
		{
			if (Parent == null)
			{
				throw new InvalidOperationException("Cannot set the screen-relative rect when the Widget has no parent.");
			}
			Rect = Rect.FromEdges(value.Left - _screenAnchorRect.Left, value.Top - _screenAnchorRect.Top, value.Right - _screenAnchorRect.Right, value.Bottom - _screenAnchorRect.Bottom);
		}
	}

	public Vector2 MaxScreenSize
	{
		get
		{
			Vector2 maxSize = ScreenRect.Size;
			if (AutoSize.AutoWidthMode == AutoSizeMode.Enable)
			{
				maxSize.X = ((AutoSize.Bounds != null) ? Mathx.Min(AutoSize.MaxScreenWidth, AutoSize.Bounds.MaxScreenSize.X) : AutoSize.MaxScreenWidth);
			}
			if (AutoSize.AutoHeightMode == AutoSizeMode.Enable)
			{
				maxSize.Y = ((AutoSize.Bounds != null) ? Mathx.Min(AutoSize.MaxScreenHeight, AutoSize.Bounds.MaxScreenSize.Y) : AutoSize.MaxScreenHeight);
			}
			return maxSize;
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle in which this Widget is anchored.
	/// </summary>
	public Rect ScreenAnchorRect => _screenAnchorRect;

	/// <summary>
	/// Gets or sets the parent-relative rectangle position of this Widget in pixel coordinates.
	/// </summary>
	public Rect LocalRect
	{
		get
		{
			return _localRect;
		}
		set
		{
			if (Parent == null)
			{
				throw new InvalidOperationException("Cannot set the local-relative rect when the Widget has no parent.");
			}
			Rect = Rect.FromEdges(value.Left - _localAnchorRect.Left, value.Top - _localAnchorRect.Top, value.Right - _localAnchorRect.Right, value.Bottom - _localAnchorRect.Bottom);
		}
	}

	/// <summary>
	/// Gets the parent-relative rectangle in which this Widget is anchored.
	/// </summary>
	public Rect LocalAnchorRect => _localAnchorRect;

	/// <summary>
	/// Gets or sets the rect in the parent to which this Widget is anchored.
	/// Use the AnchorPresets static class for a list of pre-defined anchor rects.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	/// <remarks>
	/// The coordinates of the AnchorRect are normalized between 0 and 1. For example,
	/// an x value of 0.0 indicates the left-most edge of the parent, a value of 0.5
	/// indicates the center of the parent, and a value of 1.0 indicates the right-most
	/// edge of the parent.
	///
	/// The coordinates of each Left, Right, Top, and Bottom edge of Rect are pixel-offsets
	/// from the corresponding edge of AnchorRect.
	/// </remarks>
	[Serialize(Optional = true, OverrideSerializer = typeof(AnchorPresets.Serializer), OverrideDeserializer = typeof(AnchorPresets.Serializer))]
	public Rect AnchorRect
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				RefreshRects();
			}
		}
	}

	/// <summary>
	/// Gets or sets the rectangular position of this Widget relative to AnchorRect in pixel coordinates.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Rect Rect
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				RefreshRects();
			}
		}
	}

	/// <summary>
	/// Gets or sets the location of the upper-left of this Widget relative to the upper-left corner of AnchorRect in pixel coordinates.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public Vector2 Location
	{
		get
		{
			return Rect.Location;
		}
		set
		{
			Rect = new Rect(in value, Rect.Size);
		}
	}

	/// <summary>
	/// Gets or sets the size of this Widget assuming that the size of AnchorRect is zero.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public Vector2 Size
	{
		get
		{
			return Rect.Size;
		}
		set
		{
			Rect = new Rect(Rect.Location, in value);
		}
	}

	/// <summary>
	/// Gets or sets the x-coordinate of the left edge of this Widget relative to the left edge of AnchorRect in pixel coordinates.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float X
	{
		get
		{
			return Rect.X;
		}
		set
		{
			Rect r = Rect;
			Rect = new Rect(value, r.Y, r.Width, r.Height);
		}
	}

	/// <summary>
	/// Gets or sets the y-coordinate of the top of this Widget relative to the top edge of AnchorRect in pixel coordinates.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Y
	{
		get
		{
			return Rect.Y;
		}
		set
		{
			Rect r = Rect;
			Rect = new Rect(r.X, value, r.Width, r.Height);
		}
	}

	/// <summary>
	/// Gets or sets the width of this Widget in pixel coordinates assuming that the widget of AnchorRect is zero.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Width
	{
		get
		{
			return Rect.Width;
		}
		set
		{
			Rect r = Rect;
			Rect = new Rect(r.X, r.Y, value, r.Height);
		}
	}

	/// <summary>
	/// Gets or sets the height of this Widget in pixel coordinates assuming that the height of AnchorRect is zero.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Height
	{
		get
		{
			return Rect.Height;
		}
		set
		{
			Rect r = Rect;
			Rect = new Rect(r.X, r.Y, r.Width, value);
		}
	}

	/// <summary>
	/// Gets or sets the left edge of this widget relative to the left edge of AnchorRect in pixel coordinates.
	/// The position of the right edge will remain unmodified.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Left
	{
		get
		{
			return Rect.Left;
		}
		set
		{
			Rect r = Rect;
			r.Left = value;
			Rect = r;
		}
	}

	/// <summary>
	/// Gets or sets the right edge of this widget relative to the right edge of AnchorRect in pixel coordinates.
	/// The position of the left edge will remain unmodified.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Right
	{
		get
		{
			return Rect.Right;
		}
		set
		{
			Rect r = Rect;
			r.Right = value;
			Rect = r;
		}
	}

	/// <summary>
	/// Gets or sets the top edge of this widget relative to the top edge of AnchorRect in pixel coordinates.
	/// The position of the bottom edge will remain unmodified.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Top
	{
		get
		{
			return Rect.Top;
		}
		set
		{
			Rect r = Rect;
			r.Top = value;
			Rect = r;
		}
	}

	/// <summary>
	/// Gets or sets the bottom edge of this widget relative to the bottom edge of AnchorRect in pixel coordinates.
	/// The position of the top edge will remain unmodified.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float Bottom
	{
		get
		{
			return Rect.Bottom;
		}
		set
		{
			Rect r = Rect;
			r.Bottom = value;
			Rect = r;
		}
	}

	/// <summary>
	/// Sets the rectangular position of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public Rect PercentileRect
	{
		set
		{
			Rect = Rect.Zero;
			AnchorRect = new Rect(value.X / 100f, value.Y / 100f, value.Width / 100f, value.Height / 100f);
		}
	}

	/// <summary>
	/// Sets the upper-left corner of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public Vector2 PercentileLocation
	{
		set
		{
			Rect = new Rect(in Vector2.Zero, Rect.Size);
			AnchorRect = new Rect(value / 100f, AnchorRect.Size);
		}
	}

	/// <summary>
	/// Sets the size of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public Vector2 PercentileSize
	{
		set
		{
			Rect = new Rect(Rect.Location, in Vector2.Zero);
			AnchorRect = new Rect(AnchorRect.Location, value / 100f);
		}
	}

	/// <summary>
	/// Sets the x-coordinate of the left edge of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileX
	{
		set
		{
			Rect = new Rect(0f, Rect.Y, Rect.Width, Rect.Height);
			AnchorRect = new Rect(value / 100f, AnchorRect.Y, AnchorRect.Width, AnchorRect.Height);
		}
	}

	/// <summary>
	/// Sets the y-coordinate of the top edge of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileY
	{
		set
		{
			Rect = new Rect(Rect.X, 0f, Rect.Width, Rect.Height);
			AnchorRect = new Rect(AnchorRect.X, value / 100f, AnchorRect.Width, AnchorRect.Height);
		}
	}

	/// <summary>
	/// Sets the width of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileWidth
	{
		set
		{
			Rect = new Rect(Rect.X, Rect.Y, 0f, Rect.Height);
			AnchorRect = new Rect(AnchorRect.X, AnchorRect.Y, value / 100f, AnchorRect.Height);
		}
	}

	/// <summary>
	/// Sets the height of this Widget as a 0-100 percentage of its parent.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileHeight
	{
		set
		{
			Rect = new Rect(Rect.X, Rect.Y, Rect.Width, 0f);
			AnchorRect = new Rect(AnchorRect.X, AnchorRect.Y, AnchorRect.Width, value / 100f);
		}
	}

	/// <summary>
	/// Sets the left edge of this Widget as a 0-100 percentage of its parent without modifying the right edge.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileLeft
	{
		set
		{
			Rect = Rect.FromEdges(0f, Rect.Top, Rect.Right, Rect.Bottom);
			AnchorRect = Rect.FromEdges(value / 100f, AnchorRect.Top, AnchorRect.Right, AnchorRect.Bottom);
		}
	}

	/// <summary>
	/// Sets the left edge of this Widget as a 0-100 percentage of its parent without modifying the left edge.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileRight
	{
		set
		{
			Rect = Rect.FromEdges(Rect.Left, Rect.Top, 0f, Rect.Bottom);
			AnchorRect = Rect.FromEdges(AnchorRect.Left, AnchorRect.Top, value / 100f, AnchorRect.Bottom);
		}
	}

	/// <summary>
	/// Sets the top edge of this Widget as a 0-100 percentage of its parent without modifying the bottom edge.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileTop
	{
		set
		{
			Rect = Rect.FromEdges(Rect.Left, 0f, Rect.Right, Rect.Bottom);
			AnchorRect = Rect.FromEdges(AnchorRect.Left, value / 100f, AnchorRect.Right, AnchorRect.Bottom);
		}
	}

	/// <summary>
	/// Sets the bottom edge of this Widget as a 0-100 percentage of its parent without modifying the top edge.
	/// Modifies the Rect and AnchorRect properties as needed.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float PercentileBottom
	{
		set
		{
			Rect = Rect.FromEdges(Rect.Left, Rect.Top, Rect.Right, Rect.Bottom);
			AnchorRect = Rect.FromEdges(AnchorRect.Left, AnchorRect.Top, AnchorRect.Bottom, value / 100f);
		}
	}

	/// <summary>
	/// Gets whether this Widget is currently active, which is only true if its
	/// SelfActive property is true, it has a parent, and its parent's IsActive property is true.
	/// </summary>
	[MemberNotNullWhen(true, "Parent")]
	[MemberNotNullWhen(true, "Root")]
	public bool IsActive
	{
		[MemberNotNullWhen(true, "Parent")]
		[MemberNotNullWhen(true, "Root")]
		get
		{
			if (_parentIsActive)
			{
				return SelfActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether this particular Widget is active. This Widget's IsActive
	/// property will only be true if its SelfActive property is true, it has a parent,
	/// and its parent's IsActive property is true.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Alias = "Active")]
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
			if (value)
			{
				IsSelfRenderingActive = true;
				SelfActivated?.Invoke(this, EventArgs.Empty);
				if (_parentIsActive)
				{
					Activated?.Invoke(this, EventArgs.Empty);
				}
			}
			else
			{
				if (_parentIsActive)
				{
					Deactivated?.Invoke(this, EventArgs.Empty);
				}
				SelfDeactivated?.Invoke(this, EventArgs.Empty);
				AttemptToDisableRenderNode();
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets whether this object is active.
	/// </summary>
	bool IActiveStateToggled.Active
	{
		get
		{
			return SelfActive;
		}
		set
		{
			SelfActive = value;
		}
	}

	/// <summary>
	/// Gets whether this Widget will respond to user input when it is active, which is only true if its
	/// SelfInputActive property is true, it has a parent, and its parent's IsInputActive property is true.
	/// </summary>
	public bool IsInputActive
	{
		get
		{
			if (_parentInputActive)
			{
				return SelfInputActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets whether this particular Widget is itself set to respond to user input. This Widget's
	/// IsInputActive property will only be true its SelfInputActive property is true,
	/// it has a parent, and its parent's IsInputActive property is true.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool SelfInputActive
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (value)
			{
				SelfInputActivated?.Invoke(this, EventArgs.Empty);
				if (_parentInputActive)
				{
					InputActivated?.Invoke(this, EventArgs.Empty);
				}
			}
			else
			{
				if (_parentInputActive)
				{
					InputDeactivated?.Invoke(this, EventArgs.Empty);
				}
				SelfInputDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	} = true;

	/// <summary>
	/// Gets whether this Widget's rendering is currently active, which is only
	/// true if its SelfRendering property is true, it has a parent, and its parent's rendering is active.
	/// </summary>
	public bool IsRenderingActive
	{
		get
		{
			if (_parentRenderingActive)
			{
				return IsSelfRenderingActive;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this Widget will render itself assuming its parent renders *itself*.
	/// This typically matches the value of the SelfActive property, but in some cases
	/// rendering may remain active even when a Widget is deactivated due to components
	/// or animations that keep rendering active.
	/// </summary>
	public bool IsSelfRenderingActive
	{
		get
		{
			return _renderNode.IsEnabled;
		}
		private set
		{
			if (value == _renderNode.IsEnabled)
			{
				return;
			}
			_renderNode.IsEnabled = value;
			if (_parentRenderingActive)
			{
				if (value)
				{
					RenderingActivated?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					RenderingDeactivated?.Invoke(this, EventArgs.Empty);
				}
			}
			if (value)
			{
				SelfRenderingActivated?.Invoke(this, EventArgs.Empty);
			}
			else
			{
				SelfRenderingDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether this RenderSetting current has no transform changes.
	/// </summary>
	public bool HasIdentityTransform
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				HasIdentityTransformChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	} = true;

	/// <summary>
	/// Gets whether the mouse cursor is currently over this widget.
	/// </summary>
	public bool IsMouseOver { get; private set; }

	/// <summary>
	/// Gets the components currently attached to this Widget.
	/// </summary>
	public WidgetComponents Components { get; }

	/// <summary>
	/// Gets or sets which edge of its parent this widget will be docked to when placed in a WidgetDockedChildren list.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public DockMode DockMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				DockModeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this widget will be ignored during automatic widget layout.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IgnoreInLayout
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				IgnoreInLayoutChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this widget blocks user input to widgets underneath it.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public InputBlockMode InputBlockMode { get; set; }

	/// <summary>
	/// Gets or sets the settings that control how this Widget will be rendered.
	/// Settings specified here will be inherited by all child components and widgets.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetRenderSettings RenderSettings { get; }

	/// <summary>
	/// Gets the settings for the component that toggles which of the other components are active according to the state of this widget.
	/// </summary>
	public ActiveStateToggleCollection ComponentToggles { get; } = new ActiveStateToggleCollection();

	/// <summary>
	/// Gets the object that controls how this widget is animated.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetAnimator Animator { get; }

	/// <summary>
	/// Gets the collection of triggers attached to this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method,
	/// which in turn will cause all of the stored triggers to be cloned and copied into the new WidgetTriggerManager.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTriggerManager Triggers { get; }

	/// <summary>
	/// Gets or sets the settings for displaying mouse-over tool tips for this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetToolTips ToolTips { get; }

	/// <summary>
	/// Gets or sets the object that displays tool tips for this widget and any child widgets that
	/// don't themselves have a ToolTipDisplay set.
	/// </summary>
	[Serialize(Optional = true)]
	public IToolTipDisplay? ToolTipDisplay { get; set; }

	/// <summary>
	/// Gets or sets the settings for how this widget is automatically sized.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetAutoSizeController AutoSize { get; }

	/// <summary>
	/// Gets or sets the function used to determine whether a mouse cursor is "inside of" this Widget.
	/// A null value will simply check against this Widget's ScreenRect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public CustomShapeFunc? CustomShapeFunc { get; set; }

	/// <summary>
	/// Gets or sets an arbitrary data object attached to this Widget.
	/// The user application can attach anything it likes to this property.
	/// </summary>
	[Serialize(Optional = true)]
	public object? UserData { get; set; }

	/// <summary>
	/// Gets the object that contains the status of this widget.
	/// </summary>
	IWidgetStatus IChildWidget.Status => this;

	/// <summary>
	/// Invoked after settings have been copied to this Widget from another Widget.
	/// The subscribers to this event will be copied by the CopySettingsFrom() method.
	/// This event can be used by subscribers to make further copyable changes that
	/// won't ordinarily be copied by the CopySettingsFrom() method.
	/// </summary>
	public event EventHandler<SettingsCopiedEventArgs>? SettingsCopied;

	/// <summary>
	/// Invoked when the value of the LocalRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? LocalRectChanged;

	/// <summary>
	/// Invoked when the location of the LocalRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? LocalRectLocationChanged;

	/// <summary>
	/// Invoked when the size of the LocalRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? LocalRectSizeChanged;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectChanged;

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectLocationChanged;

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectSizeChanged;

	/// <summary>
	/// Invoked when the maximum allowed size of the <see cref="P:Halfling.Gui.Widget.ScreenRect" /> has changed.
	/// </summary>
	public event EventHandler<EventArgs>? MaxScreenSizeChanged;

	/// <summary>
	/// Invoked when this widget's DockMode property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? DockModeChanged;

	/// <summary>
	/// Invoked when this widget's IgnoreInLayout property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? IgnoreInLayoutChanged;

	/// <summary>
	/// Invoked when this Widget is about to be parented to another widget.
	/// </summary>
	public event EventHandler<ParentEventArgs>? Parenting;

	/// <summary>
	/// Invoked when this Widget has been parented to another widget.
	/// </summary>
	public event EventHandler<ParentEventArgs>? Parented;

	/// <summary>
	/// Invoked when this Widget is about to be unparented from another widget.
	/// </summary>
	public event EventHandler<ParentEventArgs>? Unparenting;

	/// <summary>
	/// Invoked when this Widget has been unparented from another widget.
	/// </summary>
	public event EventHandler<ParentEventArgs>? Unparented;

	/// <summary>
	/// Invoked when the GuiRoot of this Widget has changed.
	/// </summary>
	public event EventHandler<EventArgs>? RootChanged;

	/// <summary>
	/// Invoked when this Widget's IsActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? Activated;

	/// <summary>
	/// Invoked when this Widget's IsActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated;

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfActivated;

	/// <summary>
	/// Invoked when this widget's SelfActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfDeactivated;

	/// <summary>
	/// Invoked when this Widget's IsInputActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? InputActivated;

	/// <summary>
	/// Invoked when this Widget's IsInputActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? InputDeactivated;

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfInputActivated;

	/// <summary>
	/// Invoked when this widget's SelfInputActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfInputDeactivated;

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? RenderingActivated;

	/// <summary>
	/// Invoked when this widget's IsRenderingActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? RenderingDeactivated;

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from false to true.
	/// </summary>
	public event EventHandler<EventArgs>? SelfRenderingActivated;

	/// <summary>
	/// Invoked when this widget's IsSelfRenderingActive property has switched from true to false.
	/// </summary>
	public event EventHandler<EventArgs>? SelfRenderingDeactivated;

	/// <summary>
	/// Invoked when the mouse cursor has entered the boundaries of this Widget.
	/// </summary>
	public event EventHandler<EventArgs>? MouseEntered;

	/// <summary>
	/// Invoked when the mouse cursor has stayed over this Widget.
	/// </summary>
	public event EventHandler<EventArgs>? MouseStayed;

	/// <summary>
	/// Invoked when the mouse cursor has left the boundaries of this Widget.
	/// </summary>
	public event EventHandler<EventArgs>? MouseLeft;

	/// <summary>
	/// Invoked when the HasIdentityTransform property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? HasIdentityTransformChanged;

	/// <summary>
	/// Called immediately before the entire GUI is drawn to the screen.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeFrameDraw
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameDrawDescendants += OnParentBeforeFrameDraw;
			}
			e_beforeDraw = (EventHandler<EventArgs>)Delegate.Combine(e_beforeDraw, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeDraw = (EventHandler<EventArgs>)Delegate.Remove(e_beforeDraw, value);
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameDrawDescendants -= OnParentBeforeFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the BeforeFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameDrawDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameDrawDescendants += OnParentBeforeFrameDraw;
			}
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeDrawDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeDrawDescendants, value);
			if (e_beforeDraw == null && e_beforeDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameDrawDescendants -= OnParentBeforeFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI is drawn to the screen.
	/// </summary>
	public event EventHandler<EventArgs>? AfterFrameDraw
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterDraw == null && e_afterDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameDrawDescendants += OnParentAfterFrameDraw;
			}
			e_afterDraw = (EventHandler<EventArgs>)Delegate.Combine(e_afterDraw, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterDraw = (EventHandler<EventArgs>)Delegate.Remove(e_afterDraw, value);
			if (e_afterDraw == null && e_afterDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameDrawDescendants -= OnParentAfterFrameDraw;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the AfterFrameDraw event is invoked.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameDrawDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterDraw == null && e_afterDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameDrawDescendants += OnParentAfterFrameDraw;
			}
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterDrawDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterDrawDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterDrawDescendants, value);
			if (e_afterDraw == null && e_afterDrawDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameDrawDescendants -= OnParentAfterFrameDraw;
			}
		}
	}

	/// <summary>
	/// Called immediately before the entire GUI handles user input.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeFrameInput
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeInput == null && e_beforeInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameInputDescendants += OnParentBeforeFrameInput;
			}
			e_beforeInput = (EventHandler<EventArgs>)Delegate.Combine(e_beforeInput, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeInput = (EventHandler<EventArgs>)Delegate.Remove(e_beforeInput, value);
			if (e_beforeInput == null && e_beforeInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameInputDescendants -= OnParentBeforeFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the BeforeFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.BeforeFrameInputDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_beforeInput == null && e_beforeInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameInputDescendants += OnParentBeforeFrameInput;
			}
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_beforeInputDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_beforeInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_beforeInputDescendants, value);
			if (e_beforeInput == null && e_beforeInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.BeforeFrameInputDescendants -= OnParentBeforeFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the entire GUI handles user input.
	/// </summary>
	public event EventHandler<EventArgs>? AfterFrameInput
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterInput == null && e_afterInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameInputDescendants += OnParentAfterFrameInput;
			}
			e_afterInput = (EventHandler<EventArgs>)Delegate.Combine(e_afterInput, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterInput = (EventHandler<EventArgs>)Delegate.Remove(e_afterInput, value);
			if (e_afterInput == null && e_afterInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameInputDescendants -= OnParentAfterFrameInput;
			}
		}
	}

	/// <summary>
	/// Invoked immediately after the AfterFrameInput event.
	/// </summary>
	event EventHandler<EventArgs>? IFrameEvents.AfterFrameInputDescendants
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_afterInput == null && e_afterInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameInputDescendants += OnParentAfterFrameInput;
			}
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Combine(e_afterInputDescendants, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_afterInputDescendants = (EventHandler<EventArgs>)Delegate.Remove(e_afterInputDescendants, value);
			if (e_afterInput == null && e_afterInputDescendants == null && Parent != null)
			{
				Parent.FrameEvents.AfterFrameInputDescendants -= OnParentAfterFrameInput;
			}
		}
	}

	/// <summary>
	/// Creates a new Widget.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified Widget.</param>
	public Widget(Widget? copySettingsFrom)
	{
		_renderNode = new InternalNode
		{
			Name = GetType().Name + "._renderNode"
		};
		Components = new WidgetComponents(this);
		RenderSettings = new WidgetRenderSettings(this);
		Animator = new WidgetAnimator();
		Components.Add(Animator);
		Triggers = new WidgetTriggerManager(this);
		ToolTips = new WidgetToolTips();
		Components.Add(ToolTips);
		AutoSize = new WidgetAutoSizeController(null);
		AutoSize.SizeLimitsChanged += OnAutoSizeLimitsChanged;
		Components.Add(AutoSize);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		Activated += OnActivated;
		Deactivated += OnDeactivated;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new Widget, copying settings from Widget.Default.
	/// </summary>
	public Widget()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified Widget.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(Widget other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(null, other, () =>
		{
			Name = other.Name;
			RenderSettings.CopySettingsFrom(other.RenderSettings);
			AnchorRect = other.AnchorRect;
			Rect = other.Rect;
			SelfActive = other.SelfActive;
			SelfInputActive = other.SelfInputActive;
			DockMode = other.DockMode;
			IgnoreInLayout = other.IgnoreInLayout;
			InputBlockMode = other.InputBlockMode;
			RenderSettings.CopySettingsFrom(other.RenderSettings);
			SettingsCopied = other.SettingsCopied;
			CustomShapeFunc = other.CustomShapeFunc;
			Animator.CopySettingsFrom(other.Animator);
			Triggers.CopyTriggersFrom(other.Triggers);
			ToolTips.CopySettingsFrom(other.ToolTips);
			AutoSize.CopySettingsFrom(other.AutoSize);
		});
	}

	/// <summary>
	/// Returns the Widgets that are "chained" to this Widget, including all of its direct children and drop targets.
	/// </summary>
	/// <param name="recursive">If true, this method will also recursively return any Widgets chained to its own chained Widgets.</param>
	public IEnumerable<Widget> GetChainedWidgets(bool recursive)
	{
		foreach (WidgetComponent wc in Components)
		{
			foreach (Widget w in wc.GetChainedWidgets())
			{
				yield return w;
				if (!recursive)
				{
					continue;
				}
				foreach (Widget chainedWidget in w.GetChainedWidgets(recursive: true))
				{
					yield return chainedWidget;
				}
			}
		}
	}

	/// <summary>
	/// Returns the tool tip display object to use for displaying a tool tip for this widget.
	/// </summary>
	public IToolTipDisplay? GetToolTipDisplay()
	{
		IToolTipDisplay? toolTipDisplay = ToolTipDisplay;
		if (toolTipDisplay == null)
		{
			IWidgetParent? parent = Parent;
			if (parent == null)
			{
				return null;
			}
			toolTipDisplay = parent.ToolTipDisplay;
		}
		return toolTipDisplay;
	}

	/// <summary>
	/// Returns the string representation of this Widget, which will be its name if it has one; otherwise its type.
	/// </summary>
	public override string? ToString()
	{
		return Name ?? base.ToString();
	}

	/// <summary>
	/// Configures the specified event to be invoked when the specified IInputButton is pressed while the cursor is over this Widget.
	/// </summary>
	/// <param name="cursor">If not null, this custom cursor will be displayed when hovering the mouse over this Widget.</param>
	/// <param name="evenWhenDisabled">If true, the user will be able to alt-click this Widget even if it is disabled (not input active).</param>
	public void ConfigureAltClick(IInputButton mouseButton, EventHandler<EventArgs> onAltClicked, Cursor? cursor = null, bool evenWhenDisabled = false)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (onAltClicked == null)
		{
			throw new ArgumentNullException("onAltClicked");
		}
		WidgetInputStateController wisc = new WidgetInputStateController
		{
			MouseButton = mouseButton,
			BlocksInput = false,
			OverrideInputActive = (evenWhenDisabled ? new bool?(true) : ((bool?)null))
		};
		Components.Add(wisc);
		WidgetClickController wcc = new WidgetClickController(wisc);
		Components.Add(wcc);
		wcc.Clicked += (object? sender, EventArgs args) =>
		{
			onAltClicked(this, args);
		};
		if (cursor != null)
		{
			WidgetInputStateCursors cursors = new WidgetInputStateCursors(wisc);
			cursors.HighlightedCursor = cursor;
			cursors.PressedCursor = cursor;
			Components.Add(cursors);
		}
	}

	/// <summary>
	/// Registers a handler that will be called when the specified mouse button is pressed while over this widget.
	/// </summary>
	public void RegisterMouseButtonPressed(IInputButton mouseButton, EventHandler<InputButtonEventArgs> handler)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (handler == null)
		{
			throw new ArgumentNullException("handler");
		}
		if (_mouseButtonPressedHandlers == null)
		{
			_mouseButtonPressedHandlers = new Dictionary<IInputButton, EventHandler<InputButtonEventArgs>>();
		}
		_mouseButtonPressedHandlers.TryGetValue(mouseButton, out EventHandler<InputButtonEventArgs> handlers);
		handlers = (EventHandler<InputButtonEventArgs>)Delegate.Combine(handlers, handler);
		_mouseButtonPressedHandlers[mouseButton] = handlers;
	}

	/// <summary>
	/// Unregisters a handler so that it will no longer be called when the specified mouse button is pressed while over this widget.
	/// </summary>
	public void UnregisterMouseButtonPressed(IInputButton mouseButton, EventHandler<InputButtonEventArgs> handler)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (handler == null)
		{
			throw new ArgumentNullException("handler");
		}
		if (_mouseButtonPressedHandlers != null)
		{
			_mouseButtonPressedHandlers.TryGetValue(mouseButton, out EventHandler<InputButtonEventArgs> handlers);
			handlers = (EventHandler<InputButtonEventArgs>)Delegate.Remove(handlers, handler);
			if (handlers != null)
			{
				_mouseButtonPressedHandlers[mouseButton] = handlers;
			}
			else
			{
				_mouseButtonPressedHandlers.Remove(mouseButton);
			}
		}
	}

	/// <summary>
	/// Registers a handler that will be called when the specified mouse button is pressed while over this widget.
	/// </summary>
	public void RegisterMouseButtonReleased(IInputButton mouseButton, EventHandler<InputButtonEventArgs> handler)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (handler == null)
		{
			throw new ArgumentNullException("handler");
		}
		if (_mouseButtonReleasedHandlers == null)
		{
			_mouseButtonReleasedHandlers = new Dictionary<IInputButton, EventHandler<InputButtonEventArgs>>();
		}
		_mouseButtonReleasedHandlers.TryGetValue(mouseButton, out EventHandler<InputButtonEventArgs> handlers);
		handlers = (EventHandler<InputButtonEventArgs>)Delegate.Combine(handlers, handler);
		_mouseButtonReleasedHandlers[mouseButton] = handlers;
	}

	/// <summary>
	/// Unregisters a handler so that it will no longer be called when the specified mouse button is pressed while over this widget.
	/// </summary>
	public void UnregisterMouseButtonReleased(IInputButton mouseButton, EventHandler<InputButtonEventArgs> handler)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (handler == null)
		{
			throw new ArgumentNullException("handler");
		}
		if (_mouseButtonReleasedHandlers != null)
		{
			_mouseButtonReleasedHandlers.TryGetValue(mouseButton, out EventHandler<InputButtonEventArgs> handlers);
			handlers = (EventHandler<InputButtonEventArgs>)Delegate.Remove(handlers, handler);
			if (handlers != null)
			{
				_mouseButtonReleasedHandlers[mouseButton] = handlers;
			}
			else
			{
				_mouseButtonReleasedHandlers.Remove(mouseButton);
			}
		}
	}

	/// <summary>
	/// Adds a mask provider that masks this entire widget and all components and widgets contained within.
	/// </summary>
	public void AddMask(IMaskProvider maskProvider)
	{
		if (maskProvider == null)
		{
			throw new ArgumentNullException("maskProvider");
		}
		Components.Insert(0, maskProvider.BeginMaskComponent);
		Components.Add(maskProvider.EndMaskComponent);
	}

	/// <summary>
	/// Adds a mask provider that masks the specified component of this widget.
	/// </summary>
	public void AddMask(IMaskProvider maskProvider, WidgetComponent maskedComponent)
	{
		if (maskProvider == null)
		{
			throw new ArgumentNullException("maskProvider");
		}
		if (maskedComponent == null)
		{
			throw new ArgumentNullException("maskedComponent");
		}
		int index = Components.IndexOf(maskedComponent);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified 'maskedComponent' is not a component of this widget.");
		}
		Components.Insert(index, maskProvider.BeginMaskComponent);
		Components.Insert(index + 2, maskProvider.EndMaskComponent);
	}

	/// <summary>
	/// Adds a mask provider that masks all of the specified range of components of this widget.
	/// </summary>
	/// <param name="firstMaskedComponent">The first component in the range of components to be masked.</param>
	/// <param name="lastMaskedComponent">The last component in the range of components to be masked.</param>
	public void AddMask(IMaskProvider maskProvider, WidgetComponent firstMaskedComponent, WidgetComponent lastMaskedComponent)
	{
		if (maskProvider == null)
		{
			throw new ArgumentNullException("maskProvider");
		}
		if (firstMaskedComponent == null)
		{
			throw new ArgumentNullException("firstMaskedComponent");
		}
		if (lastMaskedComponent == null)
		{
			throw new ArgumentNullException("lastMaskedComponent");
		}
		int firstIndex = Components.IndexOf(firstMaskedComponent);
		if (firstIndex < 0)
		{
			throw new InvalidOperationException("The specified 'firstMaskedComponent' is not a component of this widget.");
		}
		Components.Insert(firstIndex, maskProvider.BeginMaskComponent);
		int lastIndex = Components.IndexOf(lastMaskedComponent);
		if (lastIndex < 0)
		{
			throw new InvalidOperationException("The specified 'lastMaskedComponent' is not a component of this widget.");
		}
		if (lastIndex <= firstIndex)
		{
			throw new InvalidOperationException("The specified 'lastMaskedComponent' is not ordered after the 'firstMaskedComponent'.");
		}
		Components.Insert(lastIndex + 1, maskProvider.EndMaskComponent);
	}

	/// <summary>
	/// Removes the specified mask provider so that it no longer masks this widget.
	/// </summary>
	public void RemoveMask(IMaskProvider maskProvider)
	{
		if (maskProvider == null)
		{
			throw new ArgumentNullException("maskProvider");
		}
		Components.Remove(maskProvider.BeginMaskComponent);
		Components.Remove(maskProvider.EndMaskComponent);
	}

	/// <summary>
	/// Returns all of the widgets underneath the specified UI-relative point.
	/// </summary>
	/// <param name="inputActiveOnly">If true, only those widgets that are input-active will be returned.</param>
	/// <param name="frontOccludesBack">If true, widgets will block other widgets underneath from being returned.</param>
	/// <param name="condition">If not null, only those widgets satisfying this condition will be returned.</param>
	public IEnumerable<Widget> GetWidgetsUnderPoint(Vector2 uiPoint, bool inputActiveOnly = false, bool frontOccludesBack = false, Predicate<Widget>? condition = null)
	{
		if (!IsActive || (inputActiveOnly && !IsInputActive) || !ScreenRect.Contains(in uiPoint))
		{
			yield break;
		}
		if (condition == null || condition(this))
		{
			yield return this;
		}
		foreach (WidgetComponent c in Components)
		{
			foreach (Widget item in c.GetWidgetsUnderPoint(uiPoint, inputActiveOnly, frontOccludesBack, condition))
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Returns the parent-relative point that corresponds to the specified screen-relative point.
	/// </summary>
	public Vector2 ScreenToLocalPoint(Vector2 screenPoint)
	{
		screenPoint.X -= _screenRect.X - _localRect.X;
		screenPoint.Y -= _screenRect.Y - _localRect.Y;
		return screenPoint;
	}

	/// <summary>
	/// Returns the screen-relative point that corresponds to the specified local-relative point.
	/// </summary>
	public Vector2 LocalToScreenPoint(Vector2 screenPoint)
	{
		screenPoint.X += _screenRect.X - _localRect.X;
		screenPoint.Y += _screenRect.Y - _localRect.Y;
		return screenPoint;
	}

	/// <summary>
	/// Returns the parent-relative Rect that corresponds to the specified screen-relative Rect.
	/// </summary>
	public Rect ScreenToLocalRect(Rect screenRect)
	{
		screenRect.X -= _screenRect.X - _localRect.X;
		screenRect.Y -= _screenRect.Y - _localRect.Y;
		return screenRect;
	}

	/// <summary>
	/// Returns the screen-relative Rect that corresponds to the specified local-relative Rect.
	/// </summary>
	public Rect LocalToScreenRect(Rect screenRect)
	{
		screenRect.X += _screenRect.X - _localRect.X;
		screenRect.Y += _screenRect.Y - _localRect.Y;
		return screenRect;
	}

	/// <summary>
	/// Sets the current parent of this widget to the specified widget.
	/// If the parent is already set, then an exception will be thrown.
	/// </summary>
	void IChildWidget.SetParent(IWidgetParent parent)
	{
		if (parent == null)
		{
			throw new ArgumentNullException("parent");
		}
		if (Parent != null)
		{
			throw new InvalidOperationException("This Widget already has a parent.");
		}
		Parenting?.Invoke(this, new ParentEventArgs(parent));
		Parent = parent;
		Parented?.Invoke(this, new ParentEventArgs(parent));
	}

	/// <summary>
	/// Recursively sets the root of this widget and all child widgets.
	/// </summary>
	void IChildWidget.SetRootRecursive(IGuiRoot? root)
	{
		if (root != Root)
		{
			Root = root;
			RootChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Unsets the current parent of this widget.
	/// If this widget has no parent, then an exception will be thrown.
	/// </summary>
	void IChildWidget.UnsetParent()
	{
		if (Parent == null)
		{
			throw new InvalidOperationException("This Widget has no parent.");
		}
		IWidgetParent oldParent = Parent;
		Unparenting?.Invoke(this, new ParentEventArgs(oldParent));
		Parent = null;
		Unparented?.Invoke(this, new ParentEventArgs(oldParent));
	}

	/// <summary>
	/// Returns the render node used to render this widget. The reference
	/// returned must never change during the lifetime of the widget.
	/// </summary>
	IRenderTreeNode IChildWidget.GetRenderNode()
	{
		return _renderNode;
	}

	/// <summary>
	/// Called by the parent when the mouse cursor is within the boundaries of the OTParentNode.
	/// </summary>
	/// <param name="alreadyReacted">True if another child of the parent has already reacted to the event.</param>
	/// <returns>Whether this widget reacted to the event.</returns>
	bool IChildWidget.OnMouseInParent(bool alreadyReacted)
	{
		bool reacted = false;
		bool isMouseOver = !alreadyReacted && IsActive && (CustomShapeFunc?.Invoke(this, Root.UIMouseLocation) ?? ScreenRect.Contains(Root.UIMouseLocation));
		if (isMouseOver != IsMouseOver)
		{
			IsMouseOver = isMouseOver;
			if (isMouseOver)
			{
				reacted = OnMouseEntered() || InputBlockMode == InputBlockMode.Always;
			}
			else
			{
				OnMouseLeft();
			}
		}
		else if (isMouseOver)
		{
			reacted = OnMouseStayed() || InputBlockMode == InputBlockMode.Always;
		}
		if (isMouseOver)
		{
			IInputButton key;
			EventHandler<InputButtonEventArgs> value;
			if (_mouseButtonReleasedHandlers != null)
			{
				using TempList<KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>>> temp = TempList<KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>>>.Alloc();
				temp.AddRange(_mouseButtonReleasedHandlers);
				foreach (KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>> item in temp)
				{
					item.Deconstruct(out key, out value);
					IInputButton btn = key;
					EventHandler<InputButtonEventArgs> handler = value;
					if (btn.WasReleased)
					{
						handler(this, new InputButtonEventArgs(btn));
					}
				}
			}
			if (_mouseButtonPressedHandlers != null)
			{
				using TempList<KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>>> temp2 = TempList<KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>>>.Alloc();
				temp2.AddRange(_mouseButtonPressedHandlers);
				foreach (KeyValuePair<IInputButton, EventHandler<InputButtonEventArgs>> item2 in temp2)
				{
					item2.Deconstruct(out key, out value);
					IInputButton btn2 = key;
					EventHandler<InputButtonEventArgs> handler2 = value;
					if (btn2.WasPressed)
					{
						handler2(this, new InputButtonEventArgs(btn2));
					}
				}
			}
		}
		return (InputBlockMode != InputBlockMode.Never) & reacted;
	}

	/// <summary>
	/// Called by the parent when the mouse cursor has left the boundaries of the OTParentNode.
	/// </summary>
	void IChildWidget.OnMouseLeftParent()
	{
		if (IsMouseOver)
		{
			IsMouseOver = false;
			OnMouseLeft();
		}
	}

	/// <summary>
	/// Called by the parent when the UI scale of the gui has changed.
	/// </summary>
	void IChildWidget.OnUIScaleChanged(float newScale)
	{
		foreach (WidgetComponent c in _components)
		{
			c.OnUIScaleChanged(newScale);
		}
		RefreshRects();
	}

	/// <summary>
	/// Should be called by each Widget subclass to copy settings from one widget to another.
	/// </summary>
	/// <param name="baseCopySettingsFrom">The base-class method that will copy the base-classes settings.</param>
	/// <param name="sourceWidget">The widget from which settings will be copied.</param>
	/// <param name="doCopy">The method to call to copy the derived-class's settings.</param>
	protected void DoCopySettingsFrom<TBaseWidget>(Action<TBaseWidget>? baseCopySettingsFrom, TBaseWidget sourceWidget, Action doCopy) where TBaseWidget : Widget
	{
		if (_isCopyingSettings)
		{
			baseCopySettingsFrom?.Invoke(sourceWidget);
			doCopy();
			return;
		}
		try
		{
			_isCopyingSettings = true;
			baseCopySettingsFrom?.Invoke(sourceWidget);
			doCopy();
			ComponentToggles.RefreshAll();
			SettingsCopied?.Invoke(this, new SettingsCopiedEventArgs(sourceWidget, this));
			OnAfterSettingsCopied();
		}
		finally
		{
			_isCopyingSettings = false;
		}
	}

	/// <summary>
	/// Will be called immediately after settings have been copied to this Widget and the SettingsCopied event has been invoked.
	/// </summary>
	protected virtual void OnAfterSettingsCopied()
	{
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of this widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	private bool OnMouseEntered()
	{
		bool reacted = false;
		bool childReacted = false;
		for (int i = _components.Count - 1; i >= 0; i--)
		{
			WidgetComponent c = _components[i];
			if (c.IsActive)
			{
				reacted = _components[i].OnMouseEntered(ref childReacted) | reacted;
			}
		}
		MouseEntered?.Invoke(this, EventArgs.Empty);
		return reacted;
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of this widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	private bool OnMouseStayed()
	{
		bool reacted = false;
		bool childReacted = false;
		for (int i = _components.Count - 1; i >= 0; i--)
		{
			WidgetComponent c = _components[i];
			if (c.IsActive)
			{
				reacted = _components[i].OnMouseStayed(ref childReacted) | reacted;
			}
		}
		MouseStayed?.Invoke(this, EventArgs.Empty);
		return reacted;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of this widget.
	/// </summary>
	private void OnMouseLeft()
	{
		for (int i = 0; i < _components.Count; i++)
		{
			WidgetComponent c = _components[i];
			if (c.IsActive)
			{
				_components[i].OnMouseLeft();
			}
		}
		MouseLeft?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called after this widget has been parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		if (e_beforeDraw != null || e_beforeDrawDescendants != null)
		{
			Parent.FrameEvents.BeforeFrameDrawDescendants += OnParentBeforeFrameDraw;
		}
		if (e_afterDraw != null || e_afterDrawDescendants != null)
		{
			Parent.FrameEvents.AfterFrameDrawDescendants += OnParentAfterFrameDraw;
		}
		if (e_beforeInput != null || e_beforeInputDescendants != null)
		{
			Parent.FrameEvents.BeforeFrameInputDescendants += OnParentBeforeFrameInput;
		}
		if (e_afterInput != null || e_afterInputDescendants != null)
		{
			Parent.FrameEvents.AfterFrameInputDescendants += OnParentAfterFrameInput;
		}
		Parent.WidgetStatus.Activated += OnParentActivated;
		Parent.WidgetStatus.Deactivated += OnParentDeactivated;
		_parentIsActive = Parent.WidgetStatus.IsActive;
		if (_parentIsActive && SelfActive)
		{
			Activated?.Invoke(this, EventArgs.Empty);
		}
		Parent.WidgetStatus.RenderingActivated += OnParentRenderingActivated;
		Parent.WidgetStatus.RenderingDeactivated += OnParentRenderingDeactivated;
		_parentRenderingActive = Parent.WidgetStatus.IsRenderingActive;
		if (_parentRenderingActive && IsSelfRenderingActive)
		{
			RenderingActivated?.Invoke(this, EventArgs.Empty);
		}
		Parent.WidgetStatus.InputActivated += OnParentInputActivated;
		Parent.WidgetStatus.InputDeactivated += OnParentInputDeactivated;
		_parentInputActive = Parent.WidgetStatus.IsInputActive;
		if (_parentInputActive && SelfInputActive)
		{
			InputActivated?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called after this widget has been unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		if (e_beforeDraw != null || e_beforeDrawDescendants != null)
		{
			Parent.FrameEvents.BeforeFrameDrawDescendants -= OnParentBeforeFrameDraw;
		}
		if (e_afterDraw != null || e_afterDrawDescendants != null)
		{
			Parent.FrameEvents.AfterFrameDrawDescendants -= OnParentAfterFrameDraw;
		}
		if (e_beforeInput != null || e_beforeInputDescendants != null)
		{
			Parent.FrameEvents.BeforeFrameInputDescendants -= OnParentBeforeFrameInput;
		}
		if (e_afterInput != null || e_afterInputDescendants != null)
		{
			Parent.FrameEvents.AfterFrameInputDescendants -= OnParentAfterFrameInput;
		}
		Parent.WidgetStatus.InputActivated -= OnParentInputActivated;
		Parent.WidgetStatus.InputDeactivated -= OnParentInputDeactivated;
		if (_parentInputActive)
		{
			_parentInputActive = false;
			if (SelfInputActive)
			{
				InputDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
		Parent.WidgetStatus.RenderingActivated -= OnParentRenderingActivated;
		Parent.WidgetStatus.RenderingDeactivated -= OnParentRenderingDeactivated;
		if (_parentRenderingActive)
		{
			_parentRenderingActive = false;
			if (IsSelfRenderingActive)
			{
				RenderingDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
		Parent.WidgetStatus.Activated -= OnParentActivated;
		Parent.WidgetStatus.Deactivated -= OnParentDeactivated;
		if (_parentIsActive)
		{
			_parentIsActive = false;
			if (SelfActive)
			{
				Deactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when this widget's parent has become activated.
	/// </summary>
	private void OnParentActivated(object? sender, EventArgs e)
	{
		if (!_parentIsActive)
		{
			_parentIsActive = true;
			if (SelfActive)
			{
				Activated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when this widget's parent has become deactivated.
	/// </summary>
	private void OnParentDeactivated(object? sender, EventArgs e)
	{
		if (_parentIsActive)
		{
			_parentIsActive = false;
			if (SelfActive)
			{
				Deactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when this widget becomes active.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		Parent.RectProvider.ScreenRectChanged += OnParentScreenRectChanged;
		OnParentScreenRectChanged(null, null);
	}

	/// <summary>
	/// Called when this widget becomes inactive.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		if (IsMouseOver)
		{
			IsMouseOver = false;
			OnMouseLeft();
		}
		Parent.RectProvider.ScreenRectChanged -= OnParentScreenRectChanged;
		OnParentScreenRectChanged(null, null);
	}

	/// <summary>
	/// Called when the parent's ScreenRect has changed.
	/// </summary>
	private void OnParentScreenRectChanged(object? sender, RectEventArgs? e)
	{
		RefreshRects();
	}

	private void OnAutoSizeLimitsChanged(object? sender, EventArgs e)
	{
		MaxScreenSizeChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the parent's IsInputActive property becomes true.
	/// </summary>
	private void OnParentInputActivated(object? sender, EventArgs e)
	{
		if (!_parentInputActive)
		{
			_parentInputActive = true;
			if (SelfInputActive)
			{
				InputActivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the parent's IsInputActive property becomes false.
	/// </summary>
	private void OnParentInputDeactivated(object? sender, EventArgs e)
	{
		if (_parentInputActive)
		{
			_parentInputActive = false;
			if (SelfInputActive)
			{
				InputDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the parent's IsRenderingActive property becomes true.
	/// </summary>
	private void OnParentRenderingActivated(object? sender, EventArgs e)
	{
		if (!_parentRenderingActive)
		{
			_parentRenderingActive = true;
			if (IsSelfRenderingActive)
			{
				RenderingActivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the parent's IsRenderingActive property becomes false.
	/// </summary>
	private void OnParentRenderingDeactivated(object? sender, EventArgs e)
	{
		if (_parentRenderingActive)
		{
			_parentRenderingActive = false;
			if (IsSelfRenderingActive)
			{
				RenderingDeactivated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when the parent's BeforeFrameDrawDescendants event is fired.
	/// </summary>
	private void OnParentBeforeFrameDraw(object? sender, EventArgs e)
	{
		e_beforeDraw?.Invoke(this, EventArgs.Empty);
		e_beforeDrawDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the parent's AfterFrameDrawDescendants event is fired.
	/// </summary>
	private void OnParentAfterFrameDraw(object? sender, EventArgs e)
	{
		e_afterDraw?.Invoke(this, EventArgs.Empty);
		e_afterDrawDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the parent's BeforeFrameInputDescendants event is fired.
	/// </summary>
	private void OnParentBeforeFrameInput(object? sender, EventArgs e)
	{
		e_beforeInput?.Invoke(this, EventArgs.Empty);
		e_beforeInputDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the parent's AfterFrameInputDescendants event is fired.
	/// </summary>
	private void OnParentAfterFrameInput(object? sender, EventArgs e)
	{
		e_afterInput?.Invoke(this, EventArgs.Empty);
		e_afterInputDescendants?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Call to refresh the _localRect and _screenRect fields and fire events as necessary.
	/// </summary>
	private void RefreshRects()
	{
		Rect parentScreenRect = Parent?.RectProvider.ScreenRect ?? Rect.Zero;
		_localAnchorRect = new Rect(parentScreenRect.Width * AnchorRect.X, parentScreenRect.Height * AnchorRect.Y, parentScreenRect.Width * AnchorRect.Width, parentScreenRect.Height * AnchorRect.Height);
		if (Root != null)
		{
			float uiScale = Root.UIScale;
			_localAnchorRect.X = Mathx.Round(_localAnchorRect.X * uiScale) / uiScale;
			_localAnchorRect.Y = Mathx.Round(_localAnchorRect.Y * uiScale) / uiScale;
			_localAnchorRect.Width = Mathx.Round(_localAnchorRect.Width * uiScale) / uiScale;
			_localAnchorRect.Height = Mathx.Round(_localAnchorRect.Height * uiScale) / uiScale;
		}
		_screenAnchorRect = new Rect(parentScreenRect.X + _localAnchorRect.X, parentScreenRect.Y + _localAnchorRect.Y, _localAnchorRect.Width, _localAnchorRect.Height);
		Rect oldLocalRect = _localRect;
		_localRect = Rect.FromEdges(_localAnchorRect.Left + Rect.Left, _localAnchorRect.Top + Rect.Top, _localAnchorRect.Right + Rect.Right, _localAnchorRect.Bottom + Rect.Bottom);
		Rect oldScreenRect = _screenRect;
		_screenRect = Rect.FromEdges(_screenAnchorRect.Left + Rect.Left, _screenAnchorRect.Top + Rect.Top, _screenAnchorRect.Right + Rect.Right, _screenAnchorRect.Bottom + Rect.Bottom);
		RectEventArgs args;
		if (!_localRect.Equals(in oldLocalRect))
		{
			args = null;
			LocalRectChanged?.Invoke(this, _GetArgs());
			if (!oldLocalRect.Location.Equals(_localRect.Location))
			{
				LocalRectLocationChanged?.Invoke(this, _GetArgs());
			}
			if (!oldLocalRect.Size.Equals(_localRect.Size))
			{
				LocalRectSizeChanged?.Invoke(this, _GetArgs());
			}
		}
		RectEventArgs args2;
		if (!_screenRect.Equals(in oldScreenRect))
		{
			args2 = null;
			ScreenRectChanged?.Invoke(this, _GetArgs2());
			if (!oldScreenRect.Location.Equals(_screenRect.Location))
			{
				ScreenRectLocationChanged?.Invoke(this, _GetArgs2());
			}
			if (!oldScreenRect.Size.Equals(_screenRect.Size))
			{
				ScreenRectSizeChanged?.Invoke(this, _GetArgs2());
			}
		}
		RectEventArgs _GetArgs()
		{
			return args ?? (args = new RectEventArgs(_localRect, oldLocalRect));
		}
		RectEventArgs _GetArgs2()
		{
			return args2 ?? (args2 = new RectEventArgs(_screenRect, oldScreenRect));
		}
	}

	/// <summary>
	/// Disables the _renderNode unless any of the components force rendering.
	/// </summary>
	private void AttemptToDisableRenderNode()
	{
		if (!SelfActive && IsSelfRenderingActive)
		{
			if (ShouldForceWidgetRenderingWhenInactive(recurseToChainedWidgets: false))
			{
				BeforeFrameDraw += _BeforeNextDraw;
			}
			else
			{
				IsSelfRenderingActive = false;
			}
		}
		void _BeforeNextDraw(object? sender, EventArgs e)
		{
			BeforeFrameDraw -= _BeforeNextDraw;
			Root.AddOneTimePreDrawCallback(delegate
			{
				AttemptToDisableRenderNode();
			}, 800);
		}
	}

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// Once deactivated, this method will be called every frame until it return false.
	/// </summary>
	protected bool ShouldForceWidgetRenderingWhenInactive(bool recurseToChainedWidgets)
	{
		if (Components.Any((WidgetComponent c) => c.ShouldForceWidgetRenderingWhenInactive()))
		{
			return true;
		}
		if (recurseToChainedWidgets)
		{
			foreach (Widget w in GetChainedWidgets(recursive: true))
			{
				if (w.ShouldForceWidgetRenderingWhenInactive(recurseToChainedWidgets: true))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// Once deactivated, this method will be called every frame until it return false.
	/// </summary>
	bool IChildWidget.ShouldForceWidgetRenderingWhenInactive(bool recurseToChainedWidgets)
	{
		return ShouldForceWidgetRenderingWhenInactive(recurseToChainedWidgets);
	}
}
