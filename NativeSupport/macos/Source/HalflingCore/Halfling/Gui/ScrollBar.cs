using System;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.ScrollBars;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A Widget that allows a value to be adjusted by dragging a paddle or clicking on increment/decrement buttons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ScrollBar : StaticWidget, IRangedValueProvider<float>, IValueProvider<float>, IModifiableValueProvider<float>
{
	/// <summary>
	/// Specifies in which direction a ScrollBar should be laid out.
	/// </summary>
	public enum Direction
	{
		Horizontal,
		Vertical,
		HorizontalSlider
	}

	/// <summary>
	/// If creating a new ScrollBar using ScrollBar.Direction.Horizontal, then its settings will be copied from here.
	/// </summary>
	public static ScrollBar DefaultHorizontal
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.IncrementButton.CopySettingsFrom(ImageButton.Default);
				field.IncrementButton.Name = "IncrementButton";
				field.IncrementButton.DockMode = DockMode.Right;
				field.IncrementButton.Width = 24f;
				field.IncrementButton.Text = "→";
				field.IncrementButton.ClickController.Holdable = true;
				field.IncrementButton.ClickController.ClickMode = ClickMode.OnPress;
				field.IncrementButton.ClickController.HotkeyMode = ClickMode.OnPress;
				field.DecrementButton.CopySettingsFrom(ImageButton.Default);
				field.DecrementButton.Name = "DecrementButton";
				field.DecrementButton.DockMode = DockMode.Left;
				field.DecrementButton.Width = 24f;
				field.DecrementButton.Text = "←";
				field.DecrementButton.ClickController.Holdable = true;
				field.DecrementButton.ClickController.ClickMode = ClickMode.OnPress;
				field.DecrementButton.ClickController.HotkeyMode = ClickMode.OnPress;
				field.Paddle.CopySettingsFrom(Button.Default);
				field.Paddle.Name = "Paddle";
				field.Paddle.RectController.PaddleDirection = PaddleDirection.LeftToRight;
				field.Paddle.RectController.PaddlePixelSize = 24f;
				field.Paddle.RectController.MinPaddlePixelSize = 24f;
				field.Paddle.ShowValueText = false;
				field.Paddle.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
				Color pagerColorScale = new Color(0.5f, 0.5f, 0.5f, 0.5f);
				field.IncreasePager.CopySettingsFrom(Button.Default);
				field.IncreasePager.Name = "IncreasePager";
				field.IncreasePager.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite = field.IncreasePager.StateNormalNineSlice.CenterSprite;
				centerSprite.VertexColor *= pagerColorScale;
				field.IncreasePager.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.IncreasePager.StateHighlightedNineSlice.CenterSprite.CopySettingsFrom(field.IncreasePager.StateNormalNineSlice.CenterSprite);
				field.IncreasePager.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite2 = field.IncreasePager.StatePressedNineSlice.CenterSprite;
				centerSprite2.VertexColor *= pagerColorScale;
				field.IncreasePager.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite3 = field.IncreasePager.StateDisabledNineSlice.CenterSprite;
				centerSprite3.VertexColor *= pagerColorScale;
				field.IncreasePager.ClickController.Holdable = true;
				field.IncreasePager.ClickController.ClickMode = ClickMode.OnPress;
				field.IncreasePager.ClickController.HotkeyMode = ClickMode.OnPress;
				field.DecreasePager.CopySettingsFrom(Button.Default);
				field.DecreasePager.Name = "DecreasePager";
				field.DecreasePager.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite4 = field.DecreasePager.StateNormalNineSlice.CenterSprite;
				centerSprite4.VertexColor *= pagerColorScale;
				field.DecreasePager.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.DecreasePager.StateHighlightedNineSlice.CenterSprite.CopySettingsFrom(field.DecreasePager.StateNormalNineSlice.CenterSprite);
				field.DecreasePager.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite5 = field.DecreasePager.StatePressedNineSlice.CenterSprite;
				centerSprite5.VertexColor *= pagerColorScale;
				field.DecreasePager.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite6 = field.DecreasePager.StateDisabledNineSlice.CenterSprite;
				centerSprite6.VertexColor *= pagerColorScale;
				field.DecreasePager.ClickController.Holdable = true;
				field.DecreasePager.ClickController.ClickMode = ClickMode.OnPress;
				field.DecreasePager.ClickController.HotkeyMode = ClickMode.OnPress;
				field.NineSlice.Flags = NineSliceFlags.None;
				field.Height = 24f;
				field.IncrementAmount = 1f;
				field.PageSize = 1f;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new ScrollBar using ScrollBar.Direction.Vertical, then its settings will be copied from here.
	/// </summary>
	public static ScrollBar DefaultVertical
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.IncrementButton.CopySettingsFrom(ImageButton.Default);
				field.IncrementButton.Name = "IncrementButton";
				field.IncrementButton.DockMode = DockMode.Bottom;
				field.IncrementButton.Height = 24f;
				field.IncrementButton.Text = "↓";
				field.IncrementButton.ClickController.Holdable = true;
				field.IncrementButton.ClickController.ClickMode = ClickMode.OnPress;
				field.IncrementButton.ClickController.HotkeyMode = ClickMode.OnPress;
				field.DecrementButton.CopySettingsFrom(ImageButton.Default);
				field.DecrementButton.Name = "DecrementButton";
				field.DecrementButton.DockMode = DockMode.Top;
				field.DecrementButton.Height = 24f;
				field.DecrementButton.Text = "↑";
				field.DecrementButton.ClickController.Holdable = true;
				field.DecrementButton.ClickController.ClickMode = ClickMode.OnPress;
				field.DecrementButton.ClickController.HotkeyMode = ClickMode.OnPress;
				field.Paddle.CopySettingsFrom(Button.Default);
				field.Paddle.Name = "Paddle";
				field.Paddle.RectController.PaddleDirection = PaddleDirection.TopToBottom;
				field.Paddle.RectController.PaddlePixelSize = 24f;
				field.Paddle.RectController.MinPaddlePixelSize = 24f;
				field.Paddle.ShowValueText = false;
				field.Paddle.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
				field.Paddle.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
				Color pagerColorScale = new Color(0.5f, 0.5f, 0.5f, 0.5f);
				field.IncreasePager.CopySettingsFrom(Button.Default);
				field.IncreasePager.Name = "IncreasePager";
				field.IncreasePager.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite = field.IncreasePager.StateNormalNineSlice.CenterSprite;
				centerSprite.VertexColor *= pagerColorScale;
				field.IncreasePager.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.IncreasePager.StateHighlightedNineSlice.CenterSprite.CopySettingsFrom(field.IncreasePager.StateNormalNineSlice.CenterSprite);
				field.IncreasePager.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite2 = field.IncreasePager.StatePressedNineSlice.CenterSprite;
				centerSprite2.VertexColor *= pagerColorScale;
				field.IncreasePager.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite3 = field.IncreasePager.StateDisabledNineSlice.CenterSprite;
				centerSprite3.VertexColor *= pagerColorScale;
				field.IncreasePager.ClickController.Holdable = true;
				field.IncreasePager.ClickController.ClickMode = ClickMode.OnPress;
				field.IncreasePager.ClickController.HotkeyMode = ClickMode.OnPress;
				field.DecreasePager.CopySettingsFrom(Button.Default);
				field.DecreasePager.Name = "DecreasePager";
				field.DecreasePager.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite4 = field.DecreasePager.StateNormalNineSlice.CenterSprite;
				centerSprite4.VertexColor *= pagerColorScale;
				field.DecreasePager.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.DecreasePager.StateHighlightedNineSlice.CenterSprite.CopySettingsFrom(field.DecreasePager.StateNormalNineSlice.CenterSprite);
				field.DecreasePager.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite5 = field.DecreasePager.StatePressedNineSlice.CenterSprite;
				centerSprite5.VertexColor *= pagerColorScale;
				field.DecreasePager.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				GuiSprite centerSprite6 = field.DecreasePager.StateDisabledNineSlice.CenterSprite;
				centerSprite6.VertexColor *= pagerColorScale;
				field.DecreasePager.ClickController.Holdable = true;
				field.DecreasePager.ClickController.ClickMode = ClickMode.OnPress;
				field.DecreasePager.ClickController.HotkeyMode = ClickMode.OnPress;
				field.NineSlice.Flags = NineSliceFlags.None;
				field.Width = 24f;
				field.IncrementAmount = 1f;
				field.PageSize = 1f;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new ScrollBar using ScrollBar.Direction.HorizontalSlider, then its settings will be copied from here.
	/// </summary>
	public static ScrollBar DefaultHorizontalSlider
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(Direction.Horizontal);
				field.IncrementButton.SelfActive = false;
				field.DecrementButton.SelfActive = false;
				field.Paddle.RectController.PaddleSizeMode = PaddleSizeMode.FixedPixel;
				field.Paddle.RectController.PaddlePixelSize = 32f;
				field.Paddle.RectController.MinPaddlePixelSize = 32f;
				field.Height = 32f;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the collection containing the increment and decrement buttons docked to the edges of this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetDockedChildren<Widget> DockedChildren { get; }

	/// <summary>
	/// Gets the collection containing the paddle, page up, and page down buttons.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// The children themselves will NOT be copied.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetLayoutChildren<Widget> Children { get; }

	/// <summary>
	/// Gets the Button that can be used to increment the value of this ScrollBar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ImageButton IncrementButton { get; }

	/// <summary>
	/// Gets the Button that can be used to decrement the value of this ScrollBar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ImageButton DecrementButton { get; }

	/// <summary>
	/// Gets the ScrollBarPager that can be used to increase the value of this ScrollBar a page at a time.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBarPager IncreasePager { get; }

	/// <summary>
	/// Gets the ScrollBarPager that can be used to decrease the value of this ScrollBar a page at a time.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBarPager DecreasePager { get; }

	/// <summary>
	/// Gets the ScrollBarPaddle that can be clicked and dragged to adjust the value of this ScrollBar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBarPaddle Paddle { get; }

	/// <summary>
	/// Gets or sets the current value of this ScrollBar.
	/// When setting, the set value will be rounded to a multiple of the Interval property.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float Value
	{
		get;
		set
		{
			if (!Interval.Equals(0f))
			{
				value = Mathx.Round(value / Interval) * Interval;
			}
			if (!value.Equals(field))
			{
				float oldValue = field;
				field = value;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldValue, value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum value of this ScrollBar.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MinValue
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				float oldMinValue = field;
				field = value;
				MinValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldMinValue, value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the value of this ScrollBar.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MaxValue
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				float oldMaxValue = field;
				field = value;
				MaxValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldMaxValue, value));
			}
		}
	} = 1f;

	/// <summary>
	/// Gets or sets the number of which Value will be rounded to a multiple. If 0, no rounding will occur.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float Interval { get; set; }

	/// <summary>
	/// Gets or sets the amount by which the Value will be incremented or decremented when the IncrementButton or DecrementButton is pressed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float IncrementAmount { get; set; }

	/// <summary>
	/// Gets or sets the amount by which the Value will be increased or decreased when the IncreasePager or DecreasePager is pressed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float PageSize { get; set; }

	/// <summary>
	/// Invoked when the Value property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? ValueChanged;

	/// <summary>
	/// Invoked when the MinValue property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? MinValueChanged;

	/// <summary>
	/// Invoked when the MaxValue property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? MaxValueChanged;

	/// <summary>
	/// Creates a new ScrollBar.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBar.</param>
	public ScrollBar(ScrollBar? copySettingsFrom)
		: base(null)
	{
		DockedChildren = new WidgetDockedChildren<Widget>(NineSlice);
		Components.Add(DockedChildren);
		Children = new WidgetLayoutChildren<Widget>(DockedChildren);
		Components.Add(Children);
		IncrementButton = new ImageButton((ImageButton?)null);
		IncrementButton.Clicked += OnIncrementClicked;
		DockedChildren.Add(IncrementButton);
		DecrementButton = new ImageButton((ImageButton?)null);
		DecrementButton.Clicked += OnDecrementClicked;
		DockedChildren.Add(DecrementButton);
		Paddle = new ScrollBarPaddle(null, DockedChildren, this, this);
		Children.Add(Paddle);
		IncreasePager = new ScrollBarPager(null, Paddle.RectController.PageIncreaseRectProvider);
		IncreasePager.Clicked += OnIncreasePageClicked;
		Children.Insert(0, IncreasePager);
		DecreasePager = new ScrollBarPager(null, Paddle.RectController.PageDecreaseRectProvider);
		DecreasePager.Clicked += OnDecreasePageClicked;
		Children.Insert(1, DecreasePager);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ScrollBar, copying settings from either ScrollBar.DefaultHorizontal or ScrollBar.DefaultVertical as specified.
	/// </summary>
	public ScrollBar(Direction direction)
		: this(GetDefaultFor(direction))
	{
	}

	/// <summary>
	/// Copies settings from the specified ScrollBar.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ScrollBar other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			DockedChildren.CopySettingsFrom(other.DockedChildren);
			Children.CopySettingsFrom(other.Children);
			IncrementButton.CopySettingsFrom(other.IncrementButton);
			DecrementButton.CopySettingsFrom(other.DecrementButton);
			Paddle.CopySettingsFrom(other.Paddle);
			IncreasePager.CopySettingsFrom(other.IncreasePager);
			DecreasePager.CopySettingsFrom(other.DecreasePager);
			Value = other.Value;
			MinValue = other.MinValue;
			MaxValue = other.MaxValue;
			Interval = other.Interval;
			IncrementAmount = other.IncrementAmount;
			PageSize = other.PageSize;
		});
	}

	/// <summary>
	/// Clamps the current Value of this ScrollBar to between MinValue and MaxValue.
	/// </summary>
	public void ClampValue()
	{
		Value = Mathx.Clamp(Value, MinValue, MaxValue);
	}

	/// <summary>
	/// Called when the IncrementButton has been clicked.
	/// </summary>
	private void OnIncrementClicked(object? sender, EventArgs e)
	{
		OnIncrementClicked();
	}

	/// <summary>
	/// Called when the IncrementButton has been clicked.
	/// When not overridden in a derived class, causes this ScrollBar's value to be incremented by IncrementAmount.
	/// </summary>
	protected virtual void OnIncrementClicked()
	{
		Value = Mathx.Min(Value + IncrementAmount, MaxValue);
	}

	/// <summary>
	/// Called when the DecrementButton has been clicked.
	/// </summary>
	private void OnDecrementClicked(object? sender, EventArgs e)
	{
		OnDecrementClicked();
	}

	/// <summary>
	/// Called when the DecrementButton has been clicked.
	/// When not overridden in a derived class, causes this ScrollBar's value to be decremented by IncrementAmount.
	/// </summary>
	protected virtual void OnDecrementClicked()
	{
		Value = Mathx.Max(Value - IncrementAmount, MinValue);
	}

	/// <summary>
	/// Called when the IncreasePager has been clicked.
	/// </summary>
	private void OnIncreasePageClicked(object? sender, EventArgs e)
	{
		OnIncreasePageClicked();
	}

	/// <summary>
	/// Called when the IncreasePager has been clicked.
	/// When not overridden in a derived class, causes this ScrollBar's value to be increased by PageSize.
	/// </summary>
	protected virtual void OnIncreasePageClicked()
	{
		Value = Mathx.Min(Value + PageSize, MaxValue);
	}

	/// <summary>
	/// Called when the DecreasePager has been clicked.
	/// </summary>
	private void OnDecreasePageClicked(object? sender, EventArgs e)
	{
		OnDecreasePageClicked();
	}

	/// <summary>
	/// Called when the DecreasePager has been clicked.
	/// When not overridden in a derived class, causes this Scrollbar's value to be decreased by PageSize.
	/// </summary>
	protected virtual void OnDecreasePageClicked()
	{
		Value = Mathx.Max(Value - PageSize, MinValue);
	}

	/// <summary>
	/// Returns either DefaultHorizontal or DefaultVertical depending on the specified Direction.
	/// </summary>
	private static ScrollBar GetDefaultFor(Direction dir)
	{
		return dir switch
		{
			Direction.Horizontal => DefaultHorizontal, 
			Direction.Vertical => DefaultVertical, 
			Direction.HorizontalSlider => DefaultHorizontalSlider, 
			_ => throw new NotSupportedException($"Unknown Direction '{dir}'."), 
		};
	}
}
