using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Implements the IRectProvider interface by taking a rect from another IRectProvider and "filling" its rectangle according to the value of a IValueProvider&lt;float&gt;.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class FilledRectProvider : IRectProvider
{
	private Rect _screenRect;

	private IRectProvider p_rectProvider;

	private IRangedValueProvider<float> p_valueProvider;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect
	{
		get
		{
			return _screenRect;
		}
		private set
		{
			if (!value.Equals(in _screenRect))
			{
				Rect oldRect = _screenRect;
				_screenRect = value;
				OnScreenRectChanged(oldRect);
			}
		}
	}

	public Vector2 MaxScreenSize
	{
		get;
		private set
		{
			if (!value.Equals(in field))
			{
				field = value;
				MaxScreenSizeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rect to be filled according to the value provided by the IValueProvider&lt;float&gt; object.
	/// </summary>
	public IRectProvider RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		[MemberNotNull("p_rectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_rectProvider)
			{
				if (p_rectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedScreenRectChanged);
					WeakEventHandler.Unsubscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxScreenSizeChanged);
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedScreenRectChanged);
				WeakEventHandler.Subscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxScreenSizeChanged);
				RefreshScreenRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRangedValueProvider&lt;float&gt; that provides a value that indicates how much of the rect provided by the IRectProvider should be filled.
	/// </summary>
	public IRangedValueProvider<float> ValueProvider
	{
		get
		{
			return p_valueProvider;
		}
		[MemberNotNull("p_valueProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_valueProvider)
			{
				if (p_valueProvider != null)
				{
					WeakEventHandler.Unsubscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "ValueChanged", OnValueChanged);
					WeakEventHandler.Unsubscribe<IRangedValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "MinValueChanged", OnValueChanged);
					WeakEventHandler.Unsubscribe<IRangedValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "MaxValueChanged", OnValueChanged);
				}
				p_valueProvider = value;
				WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "ValueChanged", OnValueChanged);
				WeakEventHandler.Subscribe<IRangedValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "MinValueChanged", OnValueChanged);
				WeakEventHandler.Subscribe<IRangedValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "MaxValueChanged", OnValueChanged);
				RefreshScreenRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets how this FilledRectProvider will fill its rect horizontally as the provided value increases.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public HorizontalFillMode HorizontalFillMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshScreenRect();
			}
		}
	} = HorizontalFillMode.LeftToRight;

	/// <summary>
	/// Gets or sets how this FilledRectProvider will fill its rect vertically as the provided value increases.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public VerticalFillMode VerticalFillMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshScreenRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum size of the provided rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 MinSize
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshScreenRect();
			}
		}
	}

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

	public event EventHandler<EventArgs>? MaxScreenSizeChanged;

	/// <summary>
	/// Creates a new FilledRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rect to be filled according to the value provided by the IValueProvider&lt;float&gt; object.</param>
	/// <param name="valueProvider">The IRangedValueProvider&lt;float&gt; that provides a value that indicates how much of the rect provided by the IRectProvider should be filled.</param>
	public FilledRectProvider(IRectProvider rectProvider, IRangedValueProvider<float> valueProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		if (valueProvider == null)
		{
			throw new ArgumentNullException("valueProvider");
		}
		RectProvider = rectProvider;
		ValueProvider = valueProvider;
		RefreshScreenRect();
	}

	/// <summary>
	/// Copies settings from the specified FilledRectProvider.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(FilledRectProvider other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		HorizontalFillMode = other.HorizontalFillMode;
		VerticalFillMode = other.VerticalFillMode;
		MinSize = other.MinSize;
	}

	/// <summary>
	/// Called when the provided screen rect has changed.
	/// </summary>
	private void OnProvidedScreenRectChanged(object? sender, RectEventArgs e)
	{
		RefreshScreenRect();
	}

	private void OnProvidedMaxScreenSizeChanged(object? sender, EventArgs e)
	{
		RefreshScreenRect();
	}

	/// <summary>
	/// Called when the provided fill value has changed.
	/// </summary>
	private void OnValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		RefreshScreenRect();
	}

	/// <summary>
	/// Refreshes the value of the ScreenRect property given the current RectProvider.ScreenRect and ValueProvider.Value.
	/// </summary>
	private void RefreshScreenRect()
	{
		if (RectProvider != null && ValueProvider != null)
		{
			Rect rect = RectProvider.ScreenRect;
			Vector2 maxSize = RectProvider.MaxScreenSize;
			float value = Mathx.InverseLerp(ValueProvider.MinValue, ValueProvider.MaxValue, ValueProvider.Value);
			GetLeftAndRight(out var left, out var right, rect.Left, rect.Right, value, HorizontalFillMode);
			GetTopAndBottom(out var top, out var bottom, rect.Top, rect.Bottom, value, VerticalFillMode);
			rect = Rect.FromEdges(left, top, right, bottom);
			maxSize -= RectProvider.ScreenRect.Size - rect.Size;
			Rect oldScreenRect = ScreenRect;
			_screenRect = rect;
			MaxScreenSize = maxSize;
			OnScreenRectChanged(oldScreenRect);
		}
	}

	/// <summary>
	/// Gets the left and right edges of the ScreenRect.
	/// </summary>
	private void GetLeftAndRight(out float left, out float right, float providedLeft, float providedRight, float value, HorizontalFillMode fillMode)
	{
		switch (fillMode)
		{
		case HorizontalFillMode.AlwaysFull:
			left = providedLeft;
			right = providedRight;
			break;
		case HorizontalFillMode.LeftToRight:
			left = providedLeft;
			right = providedLeft + _GetWidth();
			break;
		case HorizontalFillMode.RightToLeft:
			right = providedRight;
			left = providedRight - _GetWidth();
			break;
		case HorizontalFillMode.CenterOut:
		{
			float width = _GetWidth();
			left = (providedLeft + providedRight) / 2f - width / 2f;
			right = left + width;
			break;
		}
		default:
			throw new NotSupportedException($"Unknown HorizontalFillMode '{fillMode}'.");
		}
		float _GetWidth()
		{
			return Mathx.Max((providedRight - providedLeft) * value, MinSize.X);
		}
	}

	/// <summary>
	/// Gets the top and bottom edges of the ScreenRect.
	/// </summary>
	private void GetTopAndBottom(out float top, out float bottom, float providedTop, float providedBottom, float value, VerticalFillMode fillMode)
	{
		switch (fillMode)
		{
		case VerticalFillMode.AlwaysFull:
			top = providedTop;
			bottom = providedBottom;
			break;
		case VerticalFillMode.TopToBottom:
			top = providedTop;
			bottom = providedTop + _GetHeight();
			break;
		case VerticalFillMode.BottomToTop:
			bottom = providedBottom;
			top = providedBottom - _GetHeight();
			break;
		case VerticalFillMode.CenterOut:
		{
			float height = _GetHeight();
			top = (providedTop + providedBottom) / 2f - height / 2f;
			bottom = top + height;
			break;
		}
		default:
			throw new NotSupportedException($"Unknown VerticalFillMode '{fillMode}'.");
		}
		float _GetHeight()
		{
			return Mathx.Max((providedBottom - providedTop) * value, MinSize.Y);
		}
	}

	private void OnScreenRectChanged(Rect oldRect)
	{
		ScreenRectChanged?.Invoke(this, new RectEventArgs(ScreenRect, oldRect));
		if (!oldRect.Location.Equals(_screenRect.Location))
		{
			ScreenRectLocationChanged?.Invoke(this, new RectEventArgs(ScreenRect, oldRect));
		}
		if (!oldRect.Size.Equals(_screenRect.Size))
		{
			ScreenRectSizeChanged?.Invoke(this, new RectEventArgs(ScreenRect, oldRect));
		}
	}
}
