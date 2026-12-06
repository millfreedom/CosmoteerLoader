using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Windows;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Gui;

/// <summary>
/// A variant of ScrollBox that contains a title bar and can be moved and resized by the user.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WindowBox : WindowBox<Widget>
{
	/// <summary>
	/// If creating a new WindowBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static WindowBox Default
	{
		get
		{
			if (field == null)
			{
				field = new WindowBox(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.NineSlice.Borders = new Borders(6f);
				field.TitleBox.CopySettingsFrom(LayoutBox.Default);
				field.TitleBox.Name = "TitleBox";
				field.TitleBox.DockMode = DockMode.Top;
				field.TitleBox.Height = 32f;
				field.TitleBox.NineSlice.Flags = NineSliceFlags.Center;
				field.TitleBox.NineSlice.CenterSprite.VertexColor = new Color(0f, 0f, 0f, 0.4f);
				field.TitleLabel.CopySettingsFrom(Label.Default);
				field.TitleLabel.Name = "TitleLabel";
				field.TitleLabel.AnchorRect = AnchorPresets.Fill;
				field.TitleLabel.Text = "Window Box Title";
				field.TitleLabel.TextRenderer.OversizeMode = OversizeMode.None;
				field.CloseButton.CopySettingsFrom(Button.Default);
				field.CloseButton.Name = "CloseButton";
				field.CloseButton.DockMode = DockMode.Right;
				field.CloseButton.Width = 32f;
				field.CloseButton.Text = "X";
				field.CloseButton.StateNormalTextRenderer.FontStyle = FontStyle.Bold;
				field.CloseButton.StateHighlightedTextRenderer.FontStyle = FontStyle.Bold;
				field.CloseButton.StatePressedTextRenderer.FontStyle = FontStyle.Bold;
				field.CloseButton.StateDisabledTextRenderer.FontStyle = FontStyle.Bold;
				field.CloseButton.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.CloseButton.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.CloseButton.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.CloseButton.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.CloseButton.ImageRectController.InnerRectMode = InnerRectMode.Center;
				field.DragController.MoveWhenBoundsChanged = true;
				Cursor resizeLRCursor = App.Window.Cursors.GetOSCursor(OSCursor.SizeWE);
				Cursor resizeTBCursor = App.Window.Cursors.GetOSCursor(OSCursor.SizeNS);
				Cursor resizeTLBRCursor = App.Window.Cursors.GetOSCursor(OSCursor.SizeNWSE);
				Cursor resizeTRBLCursor = App.Window.Cursors.GetOSCursor(OSCursor.SizeNESW);
				field.ResizeController.ResizeLeftCursor = resizeLRCursor;
				field.ResizeController.ResizeRightCursor = resizeLRCursor;
				field.ResizeController.ResizeTopCursor = resizeTBCursor;
				field.ResizeController.ResizeBottomCursor = resizeTBCursor;
				field.ResizeController.ResizeTopLeftCursor = resizeTLBRCursor;
				field.ResizeController.ResizeBottomRightCursor = resizeTLBRCursor;
				field.ResizeController.ResizeTopRightCursor = resizeTRBLCursor;
				field.ResizeController.ResizeBottomLeftCursor = resizeTRBLCursor;
				field.ResizeController.MinSize = new Vector2(100f, 100f);
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
				field.AutoClose = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new WindowBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified WindowBox.</param>
	public WindowBox(WindowBox? copySettingsFrom)
		: base(copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new WindowBox, copying settings from WindowBox.Default.
	/// </summary>
	public WindowBox()
		: base(Default)
	{
	}
}
/// <summary>
/// A variant of ScrollBox that contains a title bar and can be moved and resized by the user.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WindowBox<TChild> : ScrollBox<TChild> where TChild : Widget
{
	/// <summary>
	/// Gets the LayoutBox that contains the title bar, title, and window buttons.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public LayoutBox TitleBox { get; }

	/// <summary>
	/// Gets the Label that displays the title text in the TitleBox.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Label TitleLabel { get; }

	/// <summary>
	/// Gets the Button that can be used to close this WindowBox.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ImageButton CloseButton { get; }

	/// <summary>
	/// Gets the settings for the component that controls dragging this WindowBox via its title bar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetDragController DragController { get; }

	/// <summary>
	/// Gets the settings for the component that controls resizing this WindowBox via its edges.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetResizeController ResizeController { get; }

	/// <summary>
	/// Gets the settings for the component that controls when and whether this WindowBox is raised to the front of its parent.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetRaiseController RaiseController { get; }

	/// <summary>
	/// Gets or sets the text to display on the TitleLabel in the TitleBox.
	/// This is synonymous with TitleLabel.TextRenderer.Text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string TitleText
	{
		get
		{
			return TitleLabel.Text;
		}
		set
		{
			TitleLabel.Text = value;
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this WindowBox's TitleText property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? TitleTextProvider
	{
		get
		{
			return TitleLabel.TextProvider;
		}
		set
		{
			TitleLabel.TextProvider = value;
		}
	}

	/// <summary>
	/// Gets or sets whether this WindowBox should be automatically closed when its CloseButton is clicked.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoClose { get; set; }

	/// <summary>
	/// Sets the IRectProvider in which resizing and dragging of the Widget will be constrained.
	/// If null, then it will not be constrained to a rect.
	/// This is synonymous with setting DragController.BoundsProvider and ResizeController.BoundsProvider.
	/// </summary>
	public IRectProvider? BoundsProvider
	{
		set
		{
			DragController.BoundsProvider = value;
			ResizeController.BoundsProvider = value;
		}
	}

	/// <summary>
	/// Creates a new WindowBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified WindowBox.</param>
	public WindowBox(WindowBox<TChild>? copySettingsFrom)
		: base((ScrollBox<TChild>?)null)
	{
		TitleBox = new LayoutBox(null);
		DockedChildren.Insert(0, TitleBox);
		TitleLabel = new Label(null);
		TitleBox.AddChild(TitleLabel);
		CloseButton = new ImageButton(null, null);
		CloseButton.Clicked += OnCloseClicked;
		TitleBox.DockedChildren.Add(CloseButton);
		DragController = new WidgetDragController(this);
		TitleLabel.Components.Add(DragController);
		ResizeController = new WidgetResizeController(this, NineSlice, this);
		Components.Add(ResizeController);
		RaiseController = new WidgetRaiseController();
		Components.Add(RaiseController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new WindowBox.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified WindowBox.</param>
	public WindowBox(WindowBox? copySettingsFrom)
		: this((WindowBox<TChild>?)null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new WindowBox, copying settings from WindowBox.Default.
	/// </summary>
	public WindowBox()
		: this(WindowBox.Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified WindowBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom<T>(WindowBox<T> other) where T : Widget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			TitleBox.CopySettingsFrom(other.TitleBox);
			TitleLabel.CopySettingsFrom(other.TitleLabel);
			CloseButton.CopySettingsFrom(other.CloseButton);
			DragController.CopySettingsFrom(other.DragController);
			ResizeController.CopySettingsFrom(other.ResizeController);
			RaiseController.CopySettingsFrom(other.RaiseController);
			AutoClose = other.AutoClose;
		});
	}

	/// <summary>
	/// Called when the Close button is clicked. If not overridden in a derived class, deactivates this WindowBox.
	/// </summary>
	protected virtual void OnCloseClicked(object? sender, EventArgs? args)
	{
		if (AutoClose)
		{
			SelfActive = false;
		}
	}
}
