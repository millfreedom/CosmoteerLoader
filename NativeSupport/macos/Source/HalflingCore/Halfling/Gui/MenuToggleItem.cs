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
/// A kind of ToggleButton that is intended to be displayed within a menu category.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuToggleItem : ToggleButton, IClickableMenuItem, IMenuWithIcon
{
	private EventHandler<EventArgs>? e_menuItemClicked;

	/// <summary>
	/// If creating a new MenuToggleItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuToggleItem DefaultCheck
	{
		get
		{
			if (field == null)
			{
				field = new MenuToggleItem(null);
				field.CopySettingsFrom(ToggleButton.DefaultCheck);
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
				field.ToggleRectController.InnerRectSize = new Vector2(20f, 20f);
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
	/// If creating a new MenuToggleItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuToggleItem DefaultRadio
	{
		get
		{
			if (field == null)
			{
				field = new MenuToggleItem(null);
				field.CopySettingsFrom(ToggleButton.DefaultRadio);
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
				field.ToggleRectController.InnerRectSize = new Vector2(20f, 20f);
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
	/// Creates a new MenuToggleItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuToggleItem.</param>
	public MenuToggleItem(MenuToggleItem? copySettingsFrom)
		: base(null)
	{
		Clicked += OnClicked;
		IconRectController = new InnerRectProvider(StateNormalNineSlice);
		IconRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer);
		IconBackingSprite = new WidgetSingleSprite(IconRectController);
		Components.Insert(Components.IndexOf(SelectedNineSlice), IconBackingSprite);
		IconSprite = new WidgetSingleSprite(IconRectController);
		Components.Add(IconSprite);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuToggleItem, copying settings from the default MenuToggleItem for the specified style.
	/// </summary>
	public MenuToggleItem(Style style)
		: this(GetDefaultFor(style))
	{
	}

	/// <summary>
	/// Copies settings from the specified MenuToggleItem.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(MenuToggleItem other)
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
	/// Called when this MenuToggleItem has been clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		if (CloseWhenClicked)
		{
			AfterFrameInput += _AfterFrameInput;
		}
		void _AfterFrameInput(object? o, EventArgs eventArgs)
		{
			e_menuItemClicked?.Invoke(this, EventArgs.Empty);
			AfterFrameInput -= _AfterFrameInput;
		}
	}

	/// <summary>
	/// Returns the default MenuToggleItem for the specified style.
	/// </summary>
	private static MenuToggleItem GetDefaultFor(Style style)
	{
		return style switch
		{
			Style.Check => DefaultCheck, 
			Style.Radio => DefaultRadio, 
			_ => throw new NotSupportedException($"Unknown mode '{style}'."), 
		};
	}
}
