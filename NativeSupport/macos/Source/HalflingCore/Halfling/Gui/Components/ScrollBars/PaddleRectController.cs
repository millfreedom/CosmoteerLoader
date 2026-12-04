using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ScrollBars;

/// <summary>
/// Given an IRectProvider and an IRangedValueProvider, provides a rect indicating where the value is within its range.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class PaddleRectController : WidgetComponent
{
	private readonly SimpleRectProvider _pageDecreaseRect;

	private readonly SimpleRectProvider _pageIncreaseRect;

	private IRectProvider p_rectProvider;

	private IRangedValueProvider<float> p_valueProvider;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rect in which the provided paddle will be located according to the value provided by the IValueProvider&lt;float&gt; object.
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
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectSizeChanged", OnProvidedScreenRectSizeChanged);
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectSizeChanged", OnProvidedScreenRectSizeChanged);
				RefreshWidgetLocalRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRangedValueProvider&lt;float&gt; that provides a value that indicates where the paddle will be located inside the IRectProvider.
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
				RefreshWidgetLocalRect();
			}
		}
	}

	/// <summary>
	/// Gets the IRectProvider that provides a rect occupying the space between the lower bound of the scroll area and the start of the paddle.
	/// </summary>
	public IRectProvider PageDecreaseRectProvider { get; }

	/// <summary>
	/// Gets the IRectProvider that provides a rect occupying the space between the end of the paddle and the upper bound of the scroll area.
	/// </summary>
	public IRectProvider PageIncreaseRectProvider { get; }

	/// <summary>
	/// Gets or sets the direction in which a paddle will move as the value increases.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public PaddleDirection PaddleDirection
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshWidgetLocalRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the method that will be used to determine the size of the paddle.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public PaddleSizeMode PaddleSizeMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshWidgetLocalRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the size (width or height) of the paddle in pixels when the PaddleSizeMode is FixedPixel.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float PaddlePixelSize
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshWidgetLocalRect();
			}
		}
	} = 24f;

	/// <summary>
	/// Gets or sets the size (width or height) of the paddle in value-relative units when the PaddleSizeMode is DynamicValue.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float PaddleValueSize
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshWidgetLocalRect();
			}
		}
	} = 1f;

	/// <summary>
	/// Gets or sets the minimum size (width or height) of the paddle when the PaddleSizeMode is DynamicValue.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MinPaddlePixelSize
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshWidgetLocalRect();
			}
		}
	} = 24f;

	/// <summary>
	/// Creates a new PaddleRectController.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rect in which the provided paddle will be located according to the value provided by the IValueProvider&lt;float&gt; object.</param>
	/// <param name="valueProvider">The IRangedValueProvider&lt;float&gt; that provides a value that indicates where the paddle will be located inside the IRectProvider.</param>
	public PaddleRectController(IRectProvider rectProvider, IRangedValueProvider<float> valueProvider)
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
		_pageDecreaseRect = new SimpleRectProvider(Rect.Zero, this);
		_pageIncreaseRect = new SimpleRectProvider(Rect.Zero, this);
		PageDecreaseRectProvider = new ReadOnlyRectProvider(_pageDecreaseRect);
		PageIncreaseRectProvider = new ReadOnlyRectProvider(_pageIncreaseRect);
	}

	/// <summary>
	/// Copies settings from the specified PaddleRectController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(PaddleRectController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		PaddleDirection = other.PaddleDirection;
		PaddleSizeMode = other.PaddleSizeMode;
		PaddlePixelSize = other.PaddlePixelSize;
		PaddleValueSize = other.PaddleValueSize;
		MinPaddlePixelSize = other.MinPaddlePixelSize;
	}

	/// <summary>
	/// Returns a hypothetical value given the top-left corner of a hypothetical paddle.
	/// </summary>
	public float GetValueFromPaddleLocation(Vector2 paddleTopLeft)
	{
		if (Widget == null)
		{
			throw new InvalidOperationException("Cannot get the value given a paddle location when no Widget is attached.");
		}
		if (ValueProvider.MinValue.Equals(ValueProvider.MaxValue))
		{
			return ValueProvider.MinValue;
		}
		float paddleAreaWidth;
		float paddleX;
		switch (PaddleDirection)
		{
		case PaddleDirection.LeftToRight:
			paddleAreaWidth = RectProvider.ScreenRect.Width - Widget.ScreenRect.Width;
			paddleX = paddleTopLeft.X - RectProvider.ScreenRect.X;
			break;
		case PaddleDirection.RightToLeft:
			paddleAreaWidth = RectProvider.ScreenRect.Width - Widget.ScreenRect.Width;
			paddleX = RectProvider.ScreenRect.Right - paddleTopLeft.X - Widget.ScreenRect.Width;
			break;
		case PaddleDirection.TopToBottom:
			paddleAreaWidth = RectProvider.ScreenRect.Height - Widget.ScreenRect.Height;
			paddleX = paddleTopLeft.Y - RectProvider.ScreenRect.Y;
			break;
		case PaddleDirection.BottomToTop:
			paddleAreaWidth = RectProvider.ScreenRect.Height - Widget.ScreenRect.Height;
			paddleX = RectProvider.ScreenRect.Bottom - paddleTopLeft.Y - Widget.ScreenRect.Height;
			break;
		default:
			throw new InvalidOperationException($"Unknown PaddleDirection '{PaddleDirection}'.");
		}
		float t = paddleX / paddleAreaWidth;
		if (float.IsNaN(t))
		{
			return ValueProvider.MinValue;
		}
		float value = Mathx.Lerp(ValueProvider.MinValue, ValueProvider.MaxValue, t);
		return Mathx.Clamp(value, ValueProvider.MinValue, ValueProvider.MaxValue);
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.LocalRectChanged += OnWidgetLocalRectChanged;
		RefreshWidgetLocalRect();
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.LocalRectChanged -= OnWidgetLocalRectChanged;
	}

	/// <summary>
	/// Called when the Widget's LocalRect property has changed so that we can force it back to match the desired paddle rect.
	/// </summary>
	private void OnWidgetLocalRectChanged(object? sender, RectEventArgs e)
	{
		RefreshWidgetLocalRect();
	}

	/// <summary>
	/// Called when the provided screen rect has changed.
	/// </summary>
	private void OnProvidedScreenRectSizeChanged(object? sender, RectEventArgs e)
	{
		RefreshWidgetLocalRect();
	}

	/// <summary>
	/// Called when the provided fill value has changed.
	/// </summary>
	private void OnValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		RefreshWidgetLocalRect();
	}

	/// <summary>
	/// Refreshes the value of the Widget's LocalRect given the current RectProvider.ScreenRect.Size and ValueProvider.Value.
	/// </summary>
	private void RefreshWidgetLocalRect()
	{
		if (IsActive)
		{
			Rect rect = new Rect(in Vector2.Zero, RectProvider.ScreenRect.Size);
			float min = ValueProvider.MinValue;
			float max = ValueProvider.MaxValue;
			float t = ((!min.Equals(max)) ? Mathx.InverseLerp(ValueProvider.MinValue, ValueProvider.MaxValue, ValueProvider.Value) : 0.5f);
			Rect pageDecreaseRect = rect;
			Rect pageIncreaseRect = rect;
			switch (PaddleDirection)
			{
			case PaddleDirection.LeftToRight:
				CalculateRectValues(t, rect.X, rect.Width, out rect.X, out rect.Width);
				pageDecreaseRect.Right = rect.Left;
				pageIncreaseRect.Left = rect.Right;
				break;
			case PaddleDirection.RightToLeft:
				CalculateRectValues(1f - t, rect.X, rect.Width, out rect.X, out rect.Width);
				pageDecreaseRect.Left = rect.Right;
				pageIncreaseRect.Right = rect.Left;
				break;
			case PaddleDirection.TopToBottom:
				CalculateRectValues(t, rect.Y, rect.Height, out rect.Y, out rect.Height);
				pageDecreaseRect.Bottom = rect.Top;
				pageIncreaseRect.Top = rect.Bottom;
				break;
			case PaddleDirection.BottomToTop:
				CalculateRectValues(1f - t, rect.Y, rect.Height, out rect.Y, out rect.Height);
				pageDecreaseRect.Top = rect.Bottom;
				pageIncreaseRect.Bottom = rect.Top;
				break;
			default:
				throw new NotSupportedException($"Unknown PaddleDirection '{PaddleDirection}'.");
			}
			Widget.LocalRect = rect;
			_pageDecreaseRect.ScreenRect = Widget.LocalToScreenRect(pageDecreaseRect);
			_pageIncreaseRect.ScreenRect = Widget.LocalToScreenRect(pageIncreaseRect);
		}
	}

	/// <summary>
	/// Given the specified t value and parent rect values, outputs new rect values for the paddle.
	/// </summary>
	private void CalculateRectValues(float t, float parentX, float parentWidth, out float outX, out float outWidth)
	{
		float width = CalculatePaddleSize(parentWidth);
		if (width >= parentWidth)
		{
			outX = parentX;
			outWidth = parentWidth;
		}
		else
		{
			parentWidth -= width;
			outX = parentX + parentWidth * t;
			outWidth = width;
		}
	}

	/// <summary>
	/// Returns the size in pixels of the current paddle.
	/// </summary>
	private float CalculatePaddleSize(float parentWidth)
	{
		switch (PaddleSizeMode)
		{
		case PaddleSizeMode.FixedPixel:
			return PaddlePixelSize;
		case PaddleSizeMode.DynamicValue:
		{
			float totalValues = ValueProvider.MaxValue - ValueProvider.MinValue + PaddleValueSize;
			return Mathx.Max(parentWidth * PaddleValueSize / totalValues, MinPaddlePixelSize);
		}
		default:
			throw new InvalidOperationException($"Unknown PaddleSizeMode '{PaddleSizeMode}'.");
		}
	}
}
