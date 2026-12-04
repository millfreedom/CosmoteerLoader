using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains menu-type widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class MenuWidgetExtensions
{
	private static ConditionalWeakTable<Widget, Wrapper<bool>> s_menusOpen = new ConditionalWeakTable<Widget, Wrapper<bool>>();

	/// <summary>
	/// Declares a MenuBar widget that will be, by default, docked to the top of the current layout region.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the MenuBar.</returns>
	public static LayoutPopper MenuBar(this IQuickGui gui, params IQuickWidgetModifier<MenuBar>?[]? modifiers)
	{
		if (modifiers == null || !modifiers.Any((IQuickWidgetModifier<MenuBar> m) => m is WidgetDockModeModifier))
		{
			int length = modifiers?.Length ?? 0;
			IQuickWidgetModifier<MenuBar>[] newModifiers = new IQuickWidgetModifier<MenuBar>[length + 1];
			modifiers?.CopyTo(newModifiers, 0);
			newModifiers[length] = QuickWidgetModifiers.Dock(DockMode.Top);
			modifiers = newModifiers;
		}
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			MenuBar mb = gui.DeclareWidget(MenuBarType.Instance, modifiers);
			return gui.PushLayout(mb.Children, null);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(MenuBarType.Instance, out var _, modifiers);
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ContextMenu widget that can be added to any other declared widget as a modifier.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="contextMenuRef">This variable will store a ContextMenuRef object which, when added as a modifier to any other widget, gives that widget this context menu.</param>
	/// <param name="open">Whether the menu category is currently open.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the ContextMenu.</returns>
	public static LayoutPopper ContextMenu(this IQuickGui gui, out ContextMenuRef contextMenuRef, out bool open, params IQuickWidgetModifier<ContextMenu>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ContextMenu cm2 = gui.DeclareWidget(ContextMenuType.Instance, modifiers);
			contextMenuRef = new ContextMenuRef(cm2);
			open = cm2.IsRenderingActive;
			s_menusOpen.GetOrCreateValue(cm2).Value = open;
			return gui.PushLayout(cm2.Children, cm2.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(ContextMenuType.Instance, out var cm, modifiers);
			contextMenuRef = new ContextMenuRef(cm);
			open = cm != null && s_menusOpen.GetOrCreateValue(cm).Value;
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a top-level MenuCategory widget inside of the previously-declared MenuBar.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the MenuCategory.</param>
	/// <param name="open">Whether the menu category is currently open.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the MenuBar.</returns>
	public static LayoutPopper MenuCategory(this IQuickGui gui, string text, out bool open, params IQuickWidgetModifier<MenuCategory>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			MenuCategory mc2 = gui.DeclareWidget(MenuCategoryType.Instance, modifiers);
			mc2.Text = text;
			open = mc2.MenuBox.IsRenderingActive;
			s_menusOpen.GetOrCreateValue(mc2).Value = open;
			return gui.PushLayout(mc2.MenuBox.Children, mc2.MenuBox.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(MenuCategoryType.Instance, out var mc, modifiers);
			open = mc != null && s_menusOpen.GetOrCreateValue(mc).Value;
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a MenuSubCategory widget inside of the previously-declared MenuCategory.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the MenuSubCategory.</param>
	/// <param name="open">Whether the menu category is currently open.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the MenuBar.</returns>
	public static LayoutPopper MenuSubCategory(this IQuickGui gui, string text, out bool open, params IQuickWidgetModifier<MenuSubCategory>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			MenuSubCategory msc2 = gui.DeclareWidget(MenuSubCategoryType.Instance, modifiers);
			msc2.Text = text;
			open = msc2.MenuBox.IsRenderingActive;
			s_menusOpen.GetOrCreateValue(msc2).Value = open;
			return gui.PushLayout(msc2.MenuBox.Children, msc2.MenuBox.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(MenuSubCategoryType.Instance, out var msc, modifiers);
			open = msc != null && s_menusOpen.GetOrCreateValue(msc).Value;
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a MenuItem widget inside of the previously-declared MenuCategory or MenuSubCategory.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the MenuItem.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>Whether or not the MenuItem was just clicked.</returns>
	public static bool MenuItem(this IQuickGui gui, string text, params IQuickWidgetModifier<MenuItem>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			MenuItem mi2 = gui.DeclareWidget(MenuItemType.Instance, modifiers);
			mi2.Text = text;
			return false;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(MenuItemType.Instance, out var mi, modifiers))
			{
				if (mi.WasClicked)
				{
					gui.InvalidateFutureRetrievals();
					mi.WasClicked = false;
					return true;
				}
				return false;
			}
			return false;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a MenuToggleItem widget inside of the previously-declared MenuCategory or MenuSubCategory.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of MenuToggleItem to create.</param>
	/// <param name="text">The text to display on the MenuToggleItem.</param>
	/// <param name="selected">Whether or not the MenuToggleItem is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void MenuToggleItem(this IQuickGui gui, ToggleButton.Style style, string text, ref bool selected, params IQuickWidgetModifier<MenuToggleItem>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			MenuToggleItem mti2 = gui.DeclareWidget(MenuToggleItemType.GetTypeInstanceForStyle(style), modifiers);
			mti2.Text = text;
			mti2.IsSelected = selected;
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(MenuToggleItemType.GetTypeInstanceForStyle(style), out var mti, modifiers) && mti.IsSelected != selected)
			{
				selected = mti.IsSelected;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		}
	}

	/// <summary>
	/// Declares a MenuToggleItem widget inside of the previously-declared MenuCategory or MenuSubCategory.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of MenuToggleItem to create.</param>
	/// <param name="text">The text to display on the MenuToggleItem.</param>
	/// <param name="selected">Whether or not the MenuToggleItem is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The selected state of the MenuToggleItem after being modified by the user.</returns>
	public static bool MenuToggleItem(this IQuickGui gui, ToggleButton.Style style, string text, bool selected, params IQuickWidgetModifier<MenuToggleItem>?[]? modifiers)
	{
		gui.MenuToggleItem(style, text, ref selected, modifiers);
		return selected;
	}

	/// <summary>
	/// Declares a MenuSeparator widget inside of the previously-declared MenuCategory or MenuSubCategory.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void MenuSeparator(this IQuickGui gui, params IQuickWidgetModifier<MenuSeparator>[] modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
			gui.DeclareWidget(MenuSeparatorType.Instance, modifiers);
			break;
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(MenuSeparatorType.Instance, out var _, modifiers);
			break;
		}
		}
	}
}
