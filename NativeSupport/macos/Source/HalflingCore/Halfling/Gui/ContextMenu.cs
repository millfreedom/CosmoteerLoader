using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Quick.Components;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A list of menu items that can be shown on-demand anywhere on the screen.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ContextMenu : ScrollBox
{
	private readonly SimpleRectProvider _sourceRectProvider = new SimpleRectProvider(Rect.Zero, null);

	/// <summary>
	/// If creating a new ContextMenu via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ContextMenu Default
	{
		get
		{
			if (field == null)
			{
				field = new ContextMenu(null);
				field.CopySettingsFrom(ScrollBox.Default);
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.SelfActive = false;
				field.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
				field.RectController.RestrictAutoSizeBounds = true;
				field.RectController.PreferredHorizontalSpace = float.MaxValue;
				field.RectController.PreferredVerticalSpace = float.MaxValue;
				field.FocusController.EnableClickOutsideToDefocus = true;
				field.FocusController.EnableChainedWidgetChecking = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the component that controls the position of this context menu.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetRelativeRectController RectController { get; }

	/// <summary>
	/// Gets the settings for the component that controls when this context menu is shown and hidden.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetMenuFocusController FocusController { get; }

	/// <summary>
	/// Gets the audio sound effects to play when the active state of this widget changes.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetActiveStateAudio ActiveStateAudio { get; }

	/// <summary>
	/// Creates a new ContextMenu.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ContextMenu.</param>
	public ContextMenu(ContextMenu? copySettingsFrom)
		: base(null)
	{
		RectController = new WidgetRelativeRectController(_sourceRectProvider);
		Components.Add(RectController);
		FocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), Children);
		Components.Add(FocusController);
		ActiveStateAudio = new WidgetActiveStateAudio();
		Components.Add(ActiveStateAudio);
		ComponentToggles[this] = new FocusStateToggle(FocusController, onWhenFocused: true);
		FocusController.Defocused += OnDefocused;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ContextMenu, copying settings from ContextMenu.Default.
	/// </summary>
	public ContextMenu()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ContextMenu.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ContextMenu other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			RectController.CopySettingsFrom(other.RectController);
			FocusController.CopySettingsFrom(other.FocusController);
			ActiveStateAudio.CopySettingsFrom(other.ActiveStateAudio);
		});
	}

	/// <summary>
	/// Displays this context menu near the specified rect on the specified root.
	/// </summary>
	public void ShowNear(IGuiRoot root, Rect screenRect, Corner sourceCorner = Corner.BottomLeft, Corner targetCorner = Corner.TopLeft)
	{
		if (root == null)
		{
			throw new ArgumentNullException("root");
		}
		RectController.SourceCorner = sourceCorner;
		RectController.TargetCorner = targetCorner;
		Root?.RemoveDropTarget(this);
		root.AddDropTarget(this);
		_sourceRectProvider.ScreenRect = screenRect;
		FocusController.RequestFocus();
	}

	/// <summary>
	/// Displays this context menu near the specified location on the specified root.
	/// </summary>
	public void ShowNear(IGuiRoot root, Vector2 screenLoc)
	{
		ShowNear(root, new Rect(in screenLoc, in Vector2.One), Corner.TopLeft);
	}

	/// <summary>
	/// Displays this context menu near the current location of the mouse cursor on the specified root.
	/// </summary>
	public void ShowNearCursor(IGuiRoot root)
	{
		ShowNear(root, root.UIMouseLocation);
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
		AddChild(item);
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
		AddChild(item);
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
		AddChild(item);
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
		AddChild(item);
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
		AddChild(subCategory);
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
		AddChild(subCategory);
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
		AddChild(separator);
		return separator;
	}

	/// <summary>
	/// Called when this context menu has been defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		if (Root != null)
		{
			AttemptToRemoveFromRoot();
		}
	}

	/// <summary>
	/// Removes this context menu from its root unless any of the components force rendering.
	/// </summary>
	private void AttemptToRemoveFromRoot()
	{
		if (!SelfActive)
		{
			if (ShouldForceWidgetRenderingWhenInactive(recurseToChainedWidgets: true))
			{
				BeforeFrameDraw += _BeforeNextDraw;
			}
			else
			{
				Root?.RemoveDropTarget(this);
			}
		}
		void _BeforeNextDraw(object? sender, EventArgs e)
		{
			BeforeFrameDraw -= _BeforeNextDraw;
			AttemptToRemoveFromRoot();
		}
	}
}
