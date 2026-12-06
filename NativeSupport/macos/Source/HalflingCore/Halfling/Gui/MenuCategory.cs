using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick.Components;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A list of menu items that is accessed by clicking on a header item.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuCategory : Button, IMenuWithIcon
{
	/// <summary>
	/// If creating a MenuCategory via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuCategory Default
	{
		get
		{
			if (field == null)
			{
				field = new MenuCategory(null);
				field.CopySettingsFrom(Button.Default);
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
				field.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
				field.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
				field.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
				field.StateNormalTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StateHighlightedTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StatePressedTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.StateDisabledTextRenderer.Padding = new Borders(8f, 0f, 8f, 0f);
				field.FocusController.EnableClickInsideToFocus = false;
				field.FocusController.EnableClickOutsideToDefocus = true;
				field.FocusController.EnableClickInsideToDefocus = false;
				field.FocusController.EnableChainedWidgetChecking = true;
				field.MenuBoxRectController.RestrictAutoSizeBounds = true;
				field.MenuBoxRectController.SourceCorner = Corner.BottomLeft;
				field.MenuBoxRectController.TargetCorner = Corner.TopLeft;
				field.MenuBoxRectController.PreferredHorizontalSpace = float.MaxValue;
				field.MenuBoxRectController.PreferredVerticalSpace = float.MaxValue;
				field.MenuBoxRectController.MatchWidth = false;
				field.MenuBoxRectController.MatchHeight = false;
				field.MenuBox.CopySettingsFrom(ScrollBox.Default);
				field.MenuBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.MenuBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.MenuBox.SelfActive = false;
				field.MenuBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.MenuBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
				field.MenuBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
				field.MenuBox.HorizontalScrollBar.SelfActive = false;
				field.MenuBox.VerticalScrollBar.SelfActive = false;
				field.IconRectController.BorderPadding = new Borders(0f);
				field.IconRectController.InnerRectSize = new Vector2(0f, 0f);
				field.IconSprite.SelfActive = false;
				field.IconBackingSprite.SelfActive = false;
			}
			return field;
		}
		set;
	}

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
	/// Gets the settings for how and when the user can click to focus this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetMenuFocusController FocusController { get; }

	/// <summary>
	/// Gets the audio sound effects to play when the focus state of this widget changes.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetFocusStateAudio FocusStateAudio { get; }

	/// <summary>
	/// Gets the settings for the component that controls the visibility and position of the MenuBox.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetDropTargetController DropTargetController { get; }

	/// <summary>
	/// Gets the ScrollBox widget that is shown underneath the button when the button is clicked.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ScrollBox MenuBox { get; }

	/// <summary>
	/// Gets the settings for the component that controls the position of the MenuBox widget.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetRelativeRectController MenuBoxRectController { get; }

	/// <summary>
	/// Gets the FocusedWidgetManager that manages the focus of all the widgets in ScrollBox.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public FocusedWidgetManager FocusedWidgetManager { get; private set; }

	/// <summary>
	/// Creates a new MenuCategory.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuCategory.</param>
	public MenuCategory(MenuCategory? copySettingsFrom)
		: base(null)
	{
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
		MenuBox = new ScrollBox(null);
		MenuBoxRectController = new WidgetRelativeRectController(this);
		MenuBox.Components.Add(MenuBoxRectController);
		FocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), MenuBox.Children);
		FocusController.ToggleTrigger = this;
		Components.Add(FocusController);
		FocusStateAudio = new WidgetFocusStateAudio(FocusController);
		Components.Add(FocusStateAudio);
		DropTargetController = new WidgetDropTargetController(FocusController);
		DropTargetController.DropTarget = MenuBox;
		Components.Add(DropTargetController);
		FocusedWidgetManager = new FocusedWidgetManager();
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuCategory, copying settings from MenuCategory.Default.
	/// </summary>
	public MenuCategory()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified MenuCategory.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(MenuCategory other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			IconRectController.CopySettingsFrom(other.IconRectController);
			IconSprite.CopySettingsFrom(other.IconSprite);
			IconBackingSprite.CopySettingsFrom(other.IconBackingSprite);
			FocusController.CopySettingsFrom(other.FocusController);
			FocusStateAudio.CopySettingsFrom(other.FocusStateAudio);
			DropTargetController.CopySettingsFrom(other.DropTargetController);
			MenuBox.CopySettingsFrom(other.MenuBox);
			MenuBoxRectController.CopySettingsFrom(other.MenuBoxRectController);
		});
	}

	/// <summary>
	/// Adds a new MenuItem to this MenuCategory with the specified name text.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	/// <param name="onClicked">If not null, a callback to be invoked when the menu item is clicked.</param>
	public MenuItem AddItem(string name, ISprite? icon = null, EventHandler<EventArgs>? onClicked = null)
	{
		MenuItem item = new MenuItem();
		item.Text = name;
		if (icon != null)
		{
			item.IconSprite.SelfActive = true;
			item.IconSprite.CopySpriteFrom(icon);
		}
		if (onClicked != null)
		{
			item.Clicked += onClicked;
		}
		MenuBox.AddChild(item);
		return item;
	}

	/// <summary>
	/// Adds a new MenuItem to this MenuCategory with the specified name text.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	/// <param name="onClicked">If not null, a callback to be invoked when the menu item is clicked.</param>
	public MenuItem AddItem(ITextProvider name, ISprite? icon = null, EventHandler<EventArgs>? onClicked = null)
	{
		MenuItem item = new MenuItem();
		item.TextProvider = name;
		if (icon != null)
		{
			item.IconSprite.SelfActive = true;
			item.IconSprite.CopySpriteFrom(icon);
		}
		if (onClicked != null)
		{
			item.Clicked += onClicked;
		}
		MenuBox.AddChild(item);
		return item;
	}

	/// <summary>
	/// Adds a new MenuToggleItem to this MenuCategory with the specified name text and initial selected state.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	/// <param name="onSelectedChanged">If not null, a callback to be invoked when the menu check item is selected or deselected.</param>
	public MenuToggleItem AddToggleItem(ToggleButton.Style style, string name, bool selected = false, ISprite? icon = null, EventHandler<EventArgs>? onSelectedChanged = null)
	{
		MenuToggleItem item = new MenuToggleItem(style);
		item.Text = name;
		item.IsSelected = selected;
		if (icon != null)
		{
			item.IconSprite.SelfActive = true;
			item.IconSprite.CopySpriteFrom(icon);
		}
		if (onSelectedChanged != null)
		{
			item.SelectionController.Selected += onSelectedChanged;
			item.SelectionController.Deselected += onSelectedChanged;
		}
		MenuBox.AddChild(item);
		return item;
	}

	/// <summary>
	/// Adds a new MenuToggleItem to this MenuCategory with the specified name text and initial selected state.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	/// <param name="onSelectedChanged">If not null, a callback to be invoked when the menu check item is selected or deselected.</param>
	public MenuToggleItem AddToggleItem(ToggleButton.Style style, ITextProvider name, bool selected = false, ISprite? icon = null, EventHandler<EventArgs>? onSelectedChanged = null)
	{
		MenuToggleItem item = new MenuToggleItem(style);
		item.TextProvider = name;
		item.IsSelected = selected;
		if (icon != null)
		{
			item.IconSprite.SelfActive = true;
			item.IconSprite.CopySpriteFrom(icon);
		}
		if (onSelectedChanged != null)
		{
			item.SelectionController.Selected += onSelectedChanged;
			item.SelectionController.Deselected += onSelectedChanged;
		}
		MenuBox.AddChild(item);
		return item;
	}

	/// <summary>
	/// Adds a new MenuSubCategory to this MenuCategory with the specified name text.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	public MenuSubCategory AddSubCategory(string name, ISprite? icon = null)
	{
		MenuSubCategory subCategory = new MenuSubCategory();
		subCategory.Text = name;
		if (icon != null)
		{
			subCategory.IconSprite.SelfActive = true;
			subCategory.IconSprite.CopySpriteFrom(icon);
		}
		MenuBox.AddChild(subCategory);
		return subCategory;
	}

	/// <summary>
	/// Adds a new MenuSubCategory to this MenuCategory with the specified name text.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	public MenuSubCategory AddSubCategory(ITextProvider name, ISprite? icon = null)
	{
		MenuSubCategory subCategory = new MenuSubCategory();
		subCategory.TextProvider = name;
		if (icon != null)
		{
			subCategory.IconSprite.SelfActive = true;
			subCategory.IconSprite.CopySpriteFrom(icon);
		}
		MenuBox.AddChild(subCategory);
		return subCategory;
	}

	/// <summary>
	/// Adds a new MenuSubCategory to this MenuCategory that uses the specified callback to declare a quick-mode user interface.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	public void AddQuickSubCategory(string name, QuickGuiCallback onQuickGui, ISprite? icon = null)
	{
		MenuSubCategory subCategory = AddSubCategory(name, icon);
		QuickWidgetManager qwm = new QuickWidgetManager(onQuickGui, subCategory.MenuBox);
		subCategory.Components.Add(qwm);
	}

	/// <summary>
	/// Adds a new MenuSubCategory to this MenuCategory that uses the specified callback to declare a quick-mode user interface.
	/// </summary>
	/// <param name="icon">If not null, the icon to display next to the menu item.</param>
	public void AddQuickSubCategory(ITextProvider name, QuickGuiCallback onQuickGui, ISprite? icon = null)
	{
		MenuSubCategory subCategory = AddSubCategory(name, icon);
		QuickWidgetManager qwm = new QuickWidgetManager(onQuickGui, subCategory.MenuBox);
		subCategory.Components.Add(qwm);
	}

	/// <summary>
	/// Adds a new MenuSeparator to this MenuCategory.
	/// </summary>
	public MenuSeparator AddSeparator()
	{
		MenuSeparator separator = new MenuSeparator();
		MenuBox.AddChild(separator);
		return separator;
	}
}
