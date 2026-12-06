using System;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.ScrollBars;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A variant of LayoutBox that can display scroll bars if the area occupied by the children is greater
/// than the area of the box.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ScrollBox : ScrollBox<Widget>
{
	/// <summary>
	/// If creating a new ScrollBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ScrollBox Default
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBox(null);
				field.CopySettingsFrom(LayoutBox.Default);
				field.HorizontalScrollBar.CopySettingsFrom(ScrollBar.DefaultHorizontal);
				field.HorizontalScrollBar.DockMode = DockMode.Bottom;
				field.HorizontalScrollBar.Paddle.RectController.PaddleSizeMode = PaddleSizeMode.DynamicValue;
				field.HorizontalScrollBar.IncrementAmount = 32f;
				field.HorizontalScrollBar.MinValue = 0f;
				field.HorizontalScrollBar.MaxValue = 0f;
				field.HorizontalScrollBar.Value = 0f;
				field.VerticalScrollBar.CopySettingsFrom(ScrollBar.DefaultVertical);
				field.VerticalScrollBar.DockMode = DockMode.Right;
				field.VerticalScrollBar.Paddle.RectController.PaddleSizeMode = PaddleSizeMode.DynamicValue;
				field.VerticalScrollBar.IncrementAmount = 32f;
				field.VerticalScrollBar.MinValue = 0f;
				field.VerticalScrollBar.MaxValue = 0f;
				field.VerticalScrollBar.Value = 0f;
				field.CornerWidget.CopySettingsFrom(StaticWidget.Default);
				field.CornerWidget.DockMode = DockMode.Right;
				field.CornerWidget.Width = field.VerticalScrollBar.Width;
				field.CornerWidget.NineSlice.Flags = NineSliceFlags.Center;
				field.ScrollWheelController.IncrementAmount = -48f;
				field.ScrollWheelController.EnableSmoothScrolling = true;
				field.ScrollWheelController.SmoothVelocityFraction = 20f;
				field.ScrollWheelController.MinSmoothVelocity = 400f;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new ScrollBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBox.</param>
	public ScrollBox(ScrollBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new ScrollBox, copying settings from ScrollBox.Default.
	/// </summary>
	public ScrollBox()
		: base(Default)
	{
	}
}
/// <summary>
/// A variant of LayoutBox that can display scroll bars if the area occupied by the children is greater
/// than the area of the box.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ScrollBox<TChild> : LayoutBox<TChild, Widget> where TChild : Widget
{
	/// <summary>
	/// Gets the ScrollBar that can be used to pan the contents of this ScrollBox horizontally.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBar HorizontalScrollBar { get; }

	/// <summary>
	/// Gets the ScrollBar that can be used to pan the contents of this ScrollBox vertically.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBar VerticalScrollBar { get; }

	/// <summary>
	/// Gets the widget that sits in the corner when both ScrollBars are active.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public StaticWidget CornerWidget { get; }

	/// <summary>
	/// Gets the settings for the component that controls the ScrollBars.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetScrollBarController ScrollBarController { get; }

	/// <summary>
	/// Gets the settings for the component that controls how the user can use the mouse scroll wheel to scroll the view.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetScrollWheelController ScrollWheelController { get; }

	/// <summary>
	/// Creates a new ScrollBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBox</param>
	public ScrollBox(ScrollBox<TChild>? copySettingsFrom)
		: base((LayoutBox<TChild, Widget>?)null)
	{
		HorizontalScrollBar = new ScrollBar(null);
		HorizontalScrollBar.Activated += OnScrollBarActivatedOrDeactivated;
		HorizontalScrollBar.Deactivated += OnScrollBarActivatedOrDeactivated;
		DockedChildren.Add(HorizontalScrollBar);
		VerticalScrollBar = new ScrollBar(null);
		VerticalScrollBar.Activated += OnScrollBarActivatedOrDeactivated;
		VerticalScrollBar.Deactivated += OnScrollBarActivatedOrDeactivated;
		DockedChildren.Add(VerticalScrollBar);
		CornerWidget = new StaticWidget(null);
		HorizontalScrollBar.DockedChildren.Insert(0, CornerWidget);
		ScrollBarController = new WidgetScrollBarController(HorizontalScrollBar, VerticalScrollBar, Children, ((IWidgetParent)Children).RectProvider);
		Components.Add(ScrollBarController);
		Children.OffsetProvider = new TwoFloatProvider(new NegativeFloatProvider(HorizontalScrollBar), new NegativeFloatProvider(VerticalScrollBar));
		ScrollWheelController = new WidgetScrollWheelController(VerticalScrollBar);
		ComponentToggles[ScrollWheelController] = new SelfActiveStateToggle(VerticalScrollBar, onWhenActive: true);
		Components.Add(ScrollWheelController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ScrollBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBox</param>
	public ScrollBox(ScrollBox? copySettingsFrom)
		: this((ScrollBox<TChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ScrollBox, copying settings from ScrollBox.Default.
	/// </summary>
	public ScrollBox()
		: this(ScrollBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ScrollBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(ScrollBox<T> other) where T : Widget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			HorizontalScrollBar.CopySettingsFrom(other.HorizontalScrollBar);
			VerticalScrollBar.CopySettingsFrom(other.VerticalScrollBar);
			CornerWidget.CopySettingsFrom(other.CornerWidget);
			ScrollBarController.CopySettingsFrom(other.ScrollBarController);
			ScrollWheelController.CopySettingsFrom(other.ScrollWheelController);
		});
	}

	/// <summary>
	/// Called when one of the scroll bars has been activated or deactivated.
	/// When not overridden in a derived class, toggles the visibility of the CornerWidget.
	/// </summary>
	protected virtual void OnScrollBarActivatedOrDeactivated(object? sender, EventArgs e)
	{
		CornerWidget.SelfActive = HorizontalScrollBar.IsActive && VerticalScrollBar.IsActive;
	}
}
