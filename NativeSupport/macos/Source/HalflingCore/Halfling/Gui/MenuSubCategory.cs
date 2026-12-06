using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A list of menu items that is accessed by mousing-over an item in another menu.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuSubCategory : MenuCategory, IClickableMenuItem
{
	/// <summary>
	/// If creating a MenuSubCategory via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuSubCategory Default
	{
		get
		{
			if (field == null)
			{
				field = new MenuSubCategory(null);
				field.CopySettingsFrom(MenuCategory.Default);
				field.Height = 24f;
				field.StatePressedNineSlice.CopySettingsFrom(field.StateHighlightedNineSlice);
				field.StatePressedTextRenderer.CopySettingsFrom(field.StateHighlightedTextRenderer);
				field.StateNormalTextRenderer.HAlignment = HAlignment.Left;
				field.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
				field.StatePressedTextRenderer.HAlignment = HAlignment.Left;
				field.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
				field.MenuBoxRectController.SourceCorner = Corner.TopRight;
				field.MenuBoxRectController.TargetCorner = Corner.TopLeft;
				field.ArrowRectController.BorderPadding = new Borders(10f, 2f, 2f, 2f);
				field.ArrowRectController.InnerRectSize = new Vector2(20f, 20f);
				field.ArrowRectController.InnerRectMode = InnerRectMode.Right;
				field.ArrowRectController.ClipInnerRect = true;
				field.ArrowNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowRight);
				field.ArrowNineSlice.Flags = NineSliceFlags.Center;
				field.ArrowDisabledNineSlice.CopySettingsFrom(field.ArrowNineSlice);
				field.ArrowDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.FocusController.EnableMouseEnterToFocus = true;
				field.FocusController.EnableMouseLeaveToDefocus = false;
				field.FocusController.EnableClickInsideToFocus = false;
				field.FocusController.EnableClickInsideToDefocus = false;
				field.FocusController.EnableClickOutsideToDefocus = true;
				field.FocusController.EnableChainedWidgetChecking = true;
				field.IconRectController.BorderPadding = new Borders(0f);
				field.IconRectController.InnerRectSize = new Vector2(24f, 24f);
				field.IconRectController.InnerRectMode = InnerRectMode.Left;
				field.IconRectController.ClipInnerRect = true;
				field.IconBackingSprite.SelfActive = true;
				field.IconBackingSprite.CopySpriteFrom(new Sprite((Texture?)null, new Color(0.35f, 0.35f, 0.35f, 0.8f), Vector2.Zero, Rect.Zero));
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how and where the arrow sprite is shown.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public InnerRectProvider ArrowRectController { get; }

	/// <summary>
	/// Gets the settings for the arrow nine-slice sprite.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice ArrowNineSlice { get; }

	/// <summary>
	/// Gets the settings for the arrow nine-slice sprite when this MenuSubCategory's input is disabled.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice ArrowDisabledNineSlice { get; }

	/// <summary>
	/// Will be invoked when a menu item somewhere down the menu hierarchy has been clicked.
	/// </summary>
	event EventHandler<EventArgs> IClickableMenuItem.MenuItemClicked
	{
		add
		{
			FocusController.MenuItemClicked += value;
		}
		remove
		{
			FocusController.MenuItemClicked -= value;
		}
	}

	/// <summary>
	/// Creates a new MenuSubCategory.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuSubCategory.</param>
	public MenuSubCategory(MenuSubCategory? copySettingsFrom)
		: base(null)
	{
		FocusController.ToggleTrigger = null;
		ArrowRectController = new InnerRectProvider(IconRectController.RemainderRectProvider);
		ArrowRectController.RemainderContentsDesiredSizeProvider = IconRectController;
		ArrowNineSlice = new WidgetNineSlice(ArrowRectController);
		Components.Add(ArrowNineSlice);
		ArrowDisabledNineSlice = new WidgetNineSlice(ArrowRectController);
		Components.Add(ArrowDisabledNineSlice);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), ArrowRectController);
		ComponentToggles[StateNormalNineSlice] = new AndToggle(ComponentToggles[StateNormalNineSlice], new FocusStateToggle(FocusController, onWhenFocused: false));
		ComponentToggles[StateNormalTextRenderer] = new AndToggle(ComponentToggles[StateNormalTextRenderer], new FocusStateToggle(FocusController, onWhenFocused: false));
		ComponentToggles[StateHighlightedNineSlice] = new OrToggle(ComponentToggles[StateHighlightedNineSlice], new FocusStateToggle(FocusController, onWhenFocused: true));
		ComponentToggles[StateHighlightedTextRenderer] = new OrToggle(ComponentToggles[StateHighlightedTextRenderer], new FocusStateToggle(FocusController, onWhenFocused: true));
		ComponentToggles[StatePressedNineSlice] = new AndToggle(ComponentToggles[StatePressedNineSlice], new FocusStateToggle(FocusController, onWhenFocused: false));
		ComponentToggles[StatePressedTextRenderer] = new AndToggle(ComponentToggles[StatePressedTextRenderer], new FocusStateToggle(FocusController, onWhenFocused: false));
		ComponentToggles[ArrowNineSlice] = new InputStateToggle(InputStateController, ~(InputState.Disabled | InputState.InactiveDisabled));
		ComponentToggles[ArrowDisabledNineSlice] = new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuSubCategory, copying settings from MenuSubCategory.Default.
	/// </summary>
	public MenuSubCategory()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified MenuSubCategory.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(MenuSubCategory other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ArrowRectController.CopySettingsFrom(other.ArrowRectController);
			ArrowNineSlice.CopySettingsFrom(other.ArrowNineSlice);
			ArrowDisabledNineSlice.CopySettingsFrom(other.ArrowDisabledNineSlice);
		});
	}
}
