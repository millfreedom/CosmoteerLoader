using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A kind of Button that is intended to be displayed within a menu category.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuItem : Button, IClickableMenuItem, IMenuWithIcon
{
	private EventHandler<EventArgs>? e_menuItemClicked;

	/// <summary>
	/// If creating a new MenuItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuItem Default
	{
		get
		{
			if (field == null)
			{
				field = new MenuItem(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 24f;
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.CloseWhenClicked = true;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.StateNormalTextRenderer.HAlignment = HAlignment.Left;
				field.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
				field.StatePressedTextRenderer.HAlignment = HAlignment.Left;
				field.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
				field.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
				field.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
				field.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
				field.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
				field.StateNormalTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StateHighlightedTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StatePressedTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StateDisabledTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.IconRectController.BorderPadding = new Borders(0f);
				field.IconRectController.InnerRectSize = new Vector2(24f, 24f);
				field.IconRectController.InnerRectMode = InnerRectMode.Left;
				field.IconRectController.ClipInnerRect = true;
				field.IconSprite.SelfActive = false;
				field.IconBackingSprite.CopySpriteFrom(new Sprite((Texture?)null, new Color(0.35f, 0.35f, 0.35f, 0.8f), Vector2.Zero, Rect.Zero));
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets or sets whether the menu hierarchy will be closed when this MenuItem is clicked.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool CloseWhenClicked { get; set; }

	/// <summary>
	/// Gets the settings for how and where the icon sprite is shown.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public InnerRectProvider IconRectController { get; }

	/// <summary>
	/// Gets the settings for the icon shown on this menu item.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSingleSprite IconSprite { get; }

	/// <summary>
	/// Gets the settings for the background shown behind the icon on this menu item.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSingleSprite IconBackingSprite { get; }

	/// <summary>
	/// Will be invoked when a menu item somewhere down the menu hierarchy has been clicked.
	/// </summary>
	event EventHandler<EventArgs> IClickableMenuItem.MenuItemClicked
	{
		add
		{
			e_menuItemClicked = (EventHandler<EventArgs>)Delegate.Combine(e_menuItemClicked, value);
		}
		remove
		{
			e_menuItemClicked = (EventHandler<EventArgs>)Delegate.Remove(e_menuItemClicked, value);
		}
	}

	/// <summary>
	/// Creates a new MenuItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuItem.</param>
	public MenuItem(MenuItem? copySettingsFrom)
		: base(null)
	{
		Clicked += OnClicked;
		IconRectController = new InnerRectProvider(StateNormalNineSlice);
		IconRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer);
		IconBackingSprite = new WidgetSingleSprite(IconRectController);
		Components.Add(IconBackingSprite);
		IconSprite = new WidgetSingleSprite(IconRectController);
		Components.Add(IconSprite);
		StateNormalTextRenderer.RectProvider = IconRectController.RemainderRectProvider;
		StateHighlightedTextRenderer.RectProvider = IconRectController.RemainderRectProvider;
		StatePressedTextRenderer.RectProvider = IconRectController.RemainderRectProvider;
		StateDisabledTextRenderer.RectProvider = IconRectController.RemainderRectProvider;
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), IconRectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuItem, copying settings from MenuItem.Default.
	/// </summary>
	public MenuItem()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified MenuItem.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(MenuItem other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			CloseWhenClicked = other.CloseWhenClicked;
			IconRectController.CopySettingsFrom(other.IconRectController);
			IconSprite.CopySettingsFrom(other.IconSprite);
			IconBackingSprite.CopySettingsFrom(other.IconBackingSprite);
		});
	}

	/// <summary>
	/// Called when this MenuItem has been clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		if (CloseWhenClicked)
		{
			e_menuItemClicked?.Invoke(this, EventArgs.Empty);
		}
	}
}
