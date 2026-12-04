using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.AutoSizing;

/// <summary>
/// A widget component that automatically resizes the attached widget according to the desired size of its contents.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetAutoSizeController : WidgetComponent, IDesiredSizeProvider
{
	private const float DEFAULT_MAX_SIZE = 1000000f;

	private bool _needsRefreshAutoWidth;

	private bool _needsRefreshAutoHeight;

	private float p_minHeight;

	/// <summary>
	/// Gets or sets whether the width of the widget is automatically sized to match its contents.
	/// The desired size of the contents is defined by the DesiredSizeProvider property.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AutoSizeMode AutoWidthMode
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			AutoSizeMode oldMode = field;
			field = value;
			if (DesiredSizeProvider != null)
			{
				if (oldMode == AutoSizeMode.Disable && field != AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(DesiredSizeProvider, "DesiredScreenWidthPotentiallyChanged", OnDesiredWidthPotentiallyChanged);
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
				else if (oldMode != AutoSizeMode.Disable && field == AutoSizeMode.Disable)
				{
					WeakEventHandler.Unsubscribe<IDesiredSizeProvider, EventArgs>(DesiredSizeProvider, "DesiredScreenWidthPotentiallyChanged", OnDesiredWidthPotentiallyChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the height of the widget is automatically sized to match its contents.
	/// The desired size of the contents is defined by the DesiredSizeProvider property.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AutoSizeMode AutoHeightMode
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			AutoSizeMode oldMode = field;
			field = value;
			if (DesiredSizeProvider != null)
			{
				if (oldMode == AutoSizeMode.Disable && field != AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(DesiredSizeProvider, "DesiredScreenHeightPotentiallyChanged", OnDesiredHeightPotentiallyChanged);
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
				else if (oldMode != AutoSizeMode.Disable && field == AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(DesiredSizeProvider, "DesiredScreenHeightPotentiallyChanged", OnDesiredHeightPotentiallyChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the attached widget should be skipped when computing the desired size of its parent widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IgnoreForParentAutoSize
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				DesiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
				DesiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets the IDesiredSizeProvider object that is used to determine the width or height of the widget when EnableAutoWidth or EnableAutoHeight is true.
	/// May be null, in which case the widget will not be auto-sized.
	/// </summary>
	/// <remarks>
	/// Use the DesiredSizeMultiProviderAdd or DesiredSizeMultiProviderMax objects to automatically size to multiple objects.
	/// </remarks>
	public IDesiredSizeProvider? DesiredSizeProvider
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			if (field != null)
			{
				if (AutoWidthMode != AutoSizeMode.Disable)
				{
					WeakEventHandler.Unsubscribe<IDesiredSizeProvider, EventArgs>(field, "DesiredScreenWidthPotentiallyChanged", OnDesiredWidthPotentiallyChanged);
				}
				if (AutoHeightMode != AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(field, "DesiredScreenHeightPotentiallyChanged", OnDesiredHeightPotentiallyChanged);
				}
			}
			field = value;
			if (field != null)
			{
				if (AutoWidthMode != AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(field, "DesiredScreenWidthPotentiallyChanged", OnDesiredWidthPotentiallyChanged);
					OnDesiredWidthPotentiallyChanged(field, EventArgs.Empty);
				}
				if (AutoHeightMode != AutoSizeMode.Disable)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(field, "DesiredScreenHeightPotentiallyChanged", OnDesiredHeightPotentiallyChanged);
					OnDesiredHeightPotentiallyChanged(field, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of extra pixels to add when calculating the automatic width of the widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float WidthPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (DesiredSizeProvider != null && AutoWidthMode != AutoSizeMode.Disable)
				{
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of extra pixels to add when calculating the automatic height of the widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float HeightPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (DesiredSizeProvider != null && AutoHeightMode != AutoSizeMode.Disable)
				{
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum width to which the widget will be automatically set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MinWidth
	{
		get;
		set
		{
			if (value.Equals(field))
			{
				return;
			}
			field = value;
			if (AutoWidthMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the maximum width to which the widget will be automatically set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MaxWidth
	{
		get;
		set
		{
			if (value.Equals(field))
			{
				return;
			}
			field = value;
			if (AutoWidthMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	} = 1000000f;

	/// <summary>
	/// Specifies how the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MinWidth" /> and <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MaxWidth" /> values should be interpreted.
	/// </summary>
	[Serialize(Optional = true)]
	public ValueInterpretationType WidthValueType
	{
		get;
		set
		{
			if (value.Equals(field))
			{
				return;
			}
			field = value;
			if (AutoWidthMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.WidthValueType" /> interpreted value of <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MinWidth" /> in UI units.
	/// </summary>
	public float MinScreenWidth
	{
		get
		{
			switch (WidthValueType)
			{
			case ValueInterpretationType.Absolute:
				return MinWidth;
			case ValueInterpretationType.Fractional:
			{
				float? num = Widget?.Parent?.Widget?.MaxScreenSize.X;
				if (num.HasValue)
				{
					float parentMaxWidth = num.GetValueOrDefault();
					return parentMaxWidth * MinWidth;
				}
				return 1000000f;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}

	/// <summary>
	/// Gets the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.WidthValueType" /> interpreted value of <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MaxWidth" /> in UI units.
	/// </summary>
	public float MaxScreenWidth
	{
		get
		{
			switch (WidthValueType)
			{
			case ValueInterpretationType.Absolute:
				return MaxWidth;
			case ValueInterpretationType.Fractional:
			{
				float? num = Widget?.Parent?.Widget?.MaxScreenSize.X;
				if (num.HasValue)
				{
					float parentMaxWidth = num.GetValueOrDefault();
					return parentMaxWidth * MaxWidth;
				}
				return 1000000f;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum height to which the widget will be automatically set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MinHeight
	{
		get
		{
			return p_minHeight;
		}
		set
		{
			if (value.Equals(p_minHeight))
			{
				return;
			}
			p_minHeight = value;
			if (AutoHeightMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the maximum height to which the widget will be automatically set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MaxHeight
	{
		get;
		set
		{
			if (value.Equals(p_minHeight))
			{
				return;
			}
			field = value;
			if (AutoHeightMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	} = 1000000f;

	/// <summary>
	/// Specifies how the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MinHeight" /> and <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MaxHeight" /> values should be interpreted.
	/// </summary>
	[Serialize(Optional = true)]
	public ValueInterpretationType HeightValueType
	{
		get;
		set
		{
			if (value.Equals(field))
			{
				return;
			}
			field = value;
			if (AutoHeightMode != AutoSizeMode.Disable)
			{
				SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
				if (DesiredSizeProvider != null)
				{
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.HeightValueType" /> interpreted value of <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MinHeight" /> in UI units.
	/// </summary>
	public float MinScreenHeight
	{
		get
		{
			switch (HeightValueType)
			{
			case ValueInterpretationType.Absolute:
				return MinHeight;
			case ValueInterpretationType.Fractional:
			{
				float? num = Widget?.Parent?.Widget?.MaxScreenSize.Y;
				if (num.HasValue)
				{
					float parentMaxHeight = num.GetValueOrDefault();
					return parentMaxHeight * MinHeight;
				}
				return 1000000f;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}

	/// <summary>
	/// Gets the <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.HeightValueType" /> interpreted value of <see cref="P:Halfling.Gui.Components.AutoSizing.WidgetAutoSizeController.MaxHeight" /> in UI units.
	/// </summary>
	public float MaxScreenHeight
	{
		get
		{
			switch (HeightValueType)
			{
			case ValueInterpretationType.Absolute:
				return MaxHeight;
			case ValueInterpretationType.Fractional:
			{
				float? num = Widget?.Parent?.Widget?.MaxScreenSize.Y;
				if (num.HasValue)
				{
					float parentMaxHeight = num.GetValueOrDefault();
					return parentMaxHeight * MaxHeight;
				}
				return 1000000f;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}

	/// <summary>
	/// Returns the current desired automatic width of the widget.
	/// </summary>
	public float DesiredScreenWidth
	{
		get
		{
			if (DesiredSizeProvider != null)
			{
				float desiredWidth = DesiredSizeProvider.DesiredScreenWidth + WidthPadding;
				return Mathx.Clamp(desiredWidth, MinScreenWidth, MaxScreenWidth);
			}
			return 0f;
		}
	}

	/// <summary>
	/// Returns the current desired automatic height of the widget.
	/// </summary>
	public float DesiredScreenHeight
	{
		get
		{
			if (DesiredSizeProvider != null)
			{
				float desiredHeight = DesiredSizeProvider.DesiredScreenHeight + HeightPadding;
				return Mathx.Clamp(desiredHeight, MinScreenHeight, MaxScreenHeight);
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets or sets the anchor point around which the widget will be scaled when
	/// automatically sizing. The anchor point is a normalized, Widget-relative location
	/// with each dimension in the range of [0,1].
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 Anchor
	{
		get;
		set
		{
			if (value.Equals(in field))
			{
				return;
			}
			Vector2 oldAnchor = field;
			field = value;
			if (DesiredSizeProvider != null)
			{
				if (!oldAnchor.X.Equals(field.X) && AutoWidthMode != AutoSizeMode.Disable)
				{
					OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
				if (!oldAnchor.Y.Equals(field.Y) && AutoHeightMode != AutoSizeMode.Disable)
				{
					OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the screen-relative boundaries that will not be exceeded when automatically sizing.
	/// </summary>
	public IRectProvider? Bounds
	{
		get;
		set
		{
			if (value != field)
			{
				Rect? oldBounds = field?.ScreenRect;
				if (field != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(field, "ScreenRectChanged", OnBoundsChanged);
				}
				field = value;
				if (field != null)
				{
					WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(field, "ScreenRectChanged", OnBoundsChanged);
				}
				Rect? newBounds = field?.ScreenRect;
				if (!Extensions.Equals(oldBounds, newBounds))
				{
					OnBoundsChanged(this, new RectEventArgs(newBounds, oldBounds));
				}
			}
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenWidthPotentiallyChanged;

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenHeightPotentiallyChanged;

	public event EventHandler<EventArgs>? SizeLimitsChanged;

	/// <summary>
	/// Creates a new WidgetAutoSizeController.
	/// </summary>
	/// <param name="desiredSizeProvider">
	/// The IDesiredSizeProvider object that is used to determine the width or height of the widget when EnableAutoWidth or EnableAutoHeight is true.
	/// May be null, in which case the widget will not be auto-sized.
	/// </param>
	public WidgetAutoSizeController(IDesiredSizeProvider? desiredSizeProvider)
	{
		DesiredSizeProvider = desiredSizeProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetAutoSizeController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetAutoSizeController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		AutoWidthMode = other.AutoWidthMode;
		AutoHeightMode = other.AutoHeightMode;
		IgnoreForParentAutoSize = other.IgnoreForParentAutoSize;
		WidthPadding = other.WidthPadding;
		HeightPadding = other.HeightPadding;
		MinWidth = other.MinWidth;
		MaxWidth = other.MaxWidth;
		WidthValueType = other.WidthValueType;
		MinHeight = other.MinHeight;
		MaxHeight = other.MaxHeight;
		HeightValueType = other.HeightValueType;
		Anchor = other.Anchor;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (DesiredSizeProvider != null)
		{
			if (AutoWidthMode != AutoSizeMode.Disable)
			{
				OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
			}
			if (AutoHeightMode != AutoSizeMode.Disable)
			{
				OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
			}
		}
		Widget.Parent.RectProvider.ScreenRectChanged += OnParentScreenRectChanged;
	}

	protected override void OnComponentDeactivated()
	{
		Widget.Parent.RectProvider.ScreenRectChanged -= OnParentScreenRectChanged;
	}

	private void OnParentScreenRectChanged(object? sender, RectEventArgs e)
	{
		bool widthChanged = AutoWidthMode != AutoSizeMode.Disable && WidthValueType == ValueInterpretationType.Fractional;
		bool heightChanged = AutoHeightMode != AutoSizeMode.Disable && HeightValueType == ValueInterpretationType.Fractional;
		if (widthChanged | heightChanged)
		{
			SizeLimitsChanged?.Invoke(this, EventArgs.Empty);
		}
		if (widthChanged)
		{
			OnDesiredWidthPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
		}
		if (heightChanged)
		{
			OnDesiredHeightPotentiallyChanged(DesiredSizeProvider, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when the desired width of this widget's contents has potentially changed.
	/// </summary>
	private void OnDesiredWidthPotentiallyChanged(object? sender, EventArgs e)
	{
		if (AutoWidthMode == AutoSizeMode.Enable)
		{
			SetNeedsRefreshAutoWidth();
		}
		DesiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Causes the widget's width to be recomputed and reset before the next input or draw operation.
	/// </summary>
	private void SetNeedsRefreshAutoWidth()
	{
		if (!_needsRefreshAutoWidth)
		{
			_needsRefreshAutoWidth = true;
			AddOneTimePreGuiInputOrDrawCallback(OnRefreshAutoWidth, onlyWhenActive: true, 100);
		}
	}

	/// <summary>
	/// Called when the widget's width should be recomputed and reset.
	/// </summary>
	private void OnRefreshAutoWidth()
	{
		if (AutoWidthMode == AutoSizeMode.Enable)
		{
			IWidgetParent? parent = Widget.Parent;
			if (parent == null || !parent.SuppressChildAutoWidth(Widget))
			{
				Rect r = Widget.LocalRect;
				float newWidth = DesiredScreenWidth;
				float anchorX = r.X + r.Width * Anchor.X;
				r.X = anchorX - newWidth * Anchor.X;
				r.Width = newWidth;
				if (Bounds != null)
				{
					Rect localBounds = Widget.ScreenToLocalRect(Bounds.ScreenRect);
					r.Left = Mathx.Min(Mathx.Max(r.Left, localBounds.Left), anchorX);
					r.Right = Mathx.Max(Mathx.Min(r.Right, localBounds.Right), anchorX);
				}
				Widget.LocalRect = r;
				_needsRefreshAutoWidth = false;
				return;
			}
		}
		_needsRefreshAutoWidth = false;
	}

	/// <summary>
	/// Called when the desired height of this widget's contents has potentially changed.
	/// </summary>
	private void OnDesiredHeightPotentiallyChanged(object? sender, EventArgs e)
	{
		if (AutoHeightMode == AutoSizeMode.Enable)
		{
			SetNeedsRefreshAutoHeight();
		}
		DesiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Causes the widget's height to be recomputed and reset before the next input or draw operation.
	/// </summary>
	private void SetNeedsRefreshAutoHeight()
	{
		if (!_needsRefreshAutoHeight)
		{
			_needsRefreshAutoHeight = true;
			AddOneTimePreGuiInputOrDrawCallback(OnRefreshAutoHeight, onlyWhenActive: true, 100);
		}
	}

	/// <summary>
	/// Called when the widget's height should be recomputed and reset.
	/// </summary>
	private void OnRefreshAutoHeight()
	{
		if (AutoHeightMode == AutoSizeMode.Enable)
		{
			IWidgetParent? parent = Widget.Parent;
			if (parent == null || !parent.SuppressChildAutoHeight(Widget))
			{
				Rect r = Widget.LocalRect;
				float newHeight = DesiredScreenHeight;
				float anchorY = r.Y + r.Height * Anchor.Y;
				r.Y = anchorY - newHeight * Anchor.Y;
				r.Height = newHeight;
				if (Bounds != null)
				{
					Rect localBounds = Widget.ScreenToLocalRect(Bounds.ScreenRect);
					r.Top = Mathx.Min(Mathx.Max(r.Top, localBounds.Top), anchorY);
					r.Bottom = Mathx.Max(Mathx.Min(r.Bottom, localBounds.Bottom), anchorY);
				}
				Widget.LocalRect = r;
				_needsRefreshAutoHeight = false;
				return;
			}
		}
		_needsRefreshAutoWidth = false;
	}

	/// <summary>
	/// Called when the bounds in which this widget can auto-size have been changed.
	/// </summary>
	private void OnBoundsChanged(object? sender, RectEventArgs e)
	{
		if (DesiredSizeProvider != null && WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			if (AutoWidthMode == AutoSizeMode.Enable)
			{
				SetNeedsRefreshAutoWidth();
			}
			if (AutoHeightMode == AutoSizeMode.Enable)
			{
				SetNeedsRefreshAutoHeight();
			}
		}
	}
}
