using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains list-type widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class ListWidgetExtensions
{
	/// <summary>
	/// Declares a ListBox widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="items">The in-order list of items to show in the ListBox.</param>
	/// <param name="selectedIndex">The index of the currently-selected item, or -1 if no item is selected.</param>
	/// <param name="scrollOffset">The current scroll location offset.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void ListBox(this IQuickGui gui, IReadOnlyList<string> items, ref int selectedIndex, ref Vector2 scrollOffset, params IQuickWidgetModifier<ListBox>?[]? modifiers)
	{
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ListBox lb2 = gui.DeclareWidget(ListBoxType.Instance, modifiers);
			lb2.HorizontalScrollBar.Value = scrollOffset.X;
			lb2.VerticalScrollBar.Value = scrollOffset.Y;
			int i;
			for (i = 0; i < items.Count; i++)
			{
				if (i < lb2.Children.Count)
				{
					lb2.Children[i].Text = items[i];
					continue;
				}
				SelectableButton item = ListItemType.Instance.Create();
				item.Text = items[i];
				lb2.Children.Add(item);
			}
			while (lb2.Children.Count > i)
			{
				lb2.Children.RemoveAt(lb2.Children.Count - 1);
			}
			if (selectedIndex >= 0 && selectedIndex < lb2.Children.Count)
			{
				lb2.SelectedWidget = lb2.Children[selectedIndex];
			}
			else
			{
				lb2.SelectedWidget = null;
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ListBoxType.Instance, out var lb, modifiers))
			{
				SelectableButton selectedItem = lb.SelectedWidget;
				if (selectedItem != null)
				{
					selectedIndex = lb.Children.IndexOf(selectedItem);
				}
				else
				{
					selectedIndex = -1;
				}
				lb.HorizontalScrollBar.ClampValue();
				if (!lb.HorizontalScrollBar.Value.Equals(scrollOffset.X))
				{
					scrollOffset.X = lb.HorizontalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
				lb.VerticalScrollBar.ClampValue();
				if (!lb.VerticalScrollBar.Value.Equals(scrollOffset.Y))
				{
					scrollOffset.Y = lb.VerticalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ListBox widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="items">The in-order list of items to show in the ListBox.</param>
	/// <param name="selectedIndex">The index of the currently-selected item, or -1 if no item is selected.</param>
	/// <param name="scrollOffset">The current scroll location offset.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The index of the currently-selected item after being modified by the user.</returns>
	public static int ListBox(this IQuickGui gui, IReadOnlyList<string> items, int selectedIndex, ref Vector2 scrollOffset, params IQuickWidgetModifier<ListBox>?[]? modifiers)
	{
		gui.ListBox(items, ref selectedIndex, ref scrollOffset, modifiers);
		return selectedIndex;
	}

	/// <summary>
	/// Declares a multiple-selection ListBox widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="itemStyle">The style of selectable items to create.</param>
	/// <param name="items">The in-order list of items to show in the ListBox.</param>
	/// <param name="selectedIndices">The indices of the currently-selected items. This set will be modified to reflect the user's selections.</param>
	/// <param name="scrollOffset">The current scroll location offset.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void MultiListBox(this IQuickGui gui, ToggleButton.Style itemStyle, IList<string> items, ISet<int> selectedIndices, ref Vector2 scrollOffset, params IQuickWidgetModifier<ListBox>?[]? modifiers)
	{
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		if (selectedIndices == null)
		{
			throw new ArgumentNullException("selectedIndices");
		}
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ListBox lb2 = gui.DeclareWidget(MultiListBoxType.Instance, modifiers);
			lb2.HorizontalScrollBar.Value = scrollOffset.X;
			lb2.VerticalScrollBar.Value = scrollOffset.Y;
			int j;
			for (j = 0; j < items.Count; j++)
			{
				SelectableButton item;
				if (j < lb2.Children.Count)
				{
					item = lb2.Children[j];
					item.Text = items[j];
				}
				else
				{
					item = ToggleButtonType.GetTypeInstanceForStyle(itemStyle).Create();
					item.Text = items[j];
					lb2.Children.Add(item);
				}
				item.IsSelected = selectedIndices.Contains(j);
			}
			while (lb2.Children.Count > j)
			{
				lb2.Children.RemoveAt(lb2.Children.Count - 1);
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (!gui.TryRetrieveWidget(MultiListBoxType.Instance, out var lb, modifiers))
			{
				break;
			}
			selectedIndices.Clear();
			for (int i = 0; i < lb.Children.Count; i++)
			{
				if (lb.Children[i].IsSelected)
				{
					selectedIndices.Add(i);
				}
			}
			lb.HorizontalScrollBar.ClampValue();
			if (!lb.HorizontalScrollBar.Value.Equals(scrollOffset.X))
			{
				scrollOffset.X = lb.HorizontalScrollBar.Value;
				gui.InvalidateFutureRetrievals();
			}
			lb.VerticalScrollBar.ClampValue();
			if (!lb.VerticalScrollBar.Value.Equals(scrollOffset.Y))
			{
				scrollOffset.Y = lb.VerticalScrollBar.Value;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a DropList widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="items">The in-order list of items to show in the DropList.</param>
	/// <param name="selectedIndex">The index of the currently-selected item, or -1 if no item is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void DropList(this IQuickGui gui, IReadOnlyList<string> items, ref int selectedIndex, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			DropList dl2 = gui.DeclareWidget(DropListType.Instance, modifiers);
			int i;
			for (i = 0; i < items.Count; i++)
			{
				if (i < dl2.ListBox.Children.Count)
				{
					dl2.ListBox.Children[i].Text = items[i];
					continue;
				}
				SelectableButton item = ListItemType.Instance.Create();
				item.Text = items[i];
				dl2.ListBox.Children.Add(item);
			}
			while (dl2.ListBox.Children.Count > i)
			{
				dl2.ListBox.Children.RemoveAt(dl2.ListBox.Children.Count - 1);
			}
			if (selectedIndex >= 0 && selectedIndex < dl2.ListBox.Children.Count)
			{
				dl2.ListBox.SelectedWidget = dl2.ListBox.Children[selectedIndex];
			}
			else
			{
				dl2.ListBox.SelectedWidget = null;
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(DropListType.Instance, out var dl, modifiers))
			{
				SelectableButton selectedItem = dl.ListBox.SelectedWidget;
				if (selectedItem != null)
				{
					selectedIndex = dl.ListBox.Children.IndexOf(selectedItem);
				}
				else
				{
					selectedIndex = -1;
				}
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a DropList widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="items">The in-order list of items to show in the DropList.</param>
	/// <param name="selectedIndex">The index of the currently-selected item, or -1 if no item is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The index of the currently-selected item after being modified by the user.</returns>
	public static int DropList(this IQuickGui gui, IReadOnlyList<string> items, int selectedIndex, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		gui.DropList(items, ref selectedIndex, modifiers);
		return selectedIndex;
	}

	/// <summary>
	/// Declares a multiple-selection DropList widget containing a number of selectable text items.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the DropList.</param>
	/// <param name="itemStyle">The style of selectable items to create.</param>
	/// <param name="items">The in-order list of items to show in the DropList.</param>
	/// <param name="selectedIndices">The indices of the currently-selected items. This set will be modified to reflect the user's selections.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the M class to access a quick list of modifiers.</param>
	public static void MultiDropList(this IQuickGui gui, string text, ToggleButton.Style itemStyle, IReadOnlyList<string> items, ISet<int> selectedIndices, params IQuickWidgetModifier<DropList>?[]? modifiers)
	{
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		if (selectedIndices == null)
		{
			throw new ArgumentNullException("selectedIndices");
		}
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			DropList dl2 = gui.DeclareWidget(MultiDropListType.Instance, modifiers);
			dl2.Text = text;
			int j;
			for (j = 0; j < items.Count; j++)
			{
				SelectableButton item;
				if (j < dl2.ListBox.Children.Count)
				{
					item = dl2.ListBox.Children[j];
					item.Text = items[j];
				}
				else
				{
					item = ToggleButtonType.GetTypeInstanceForStyle(itemStyle).Create();
					item.Text = items[j];
					dl2.ListBox.Children.Add(item);
				}
				item.IsSelected = selectedIndices.Contains(j);
			}
			while (dl2.ListBox.Children.Count > j)
			{
				dl2.ListBox.Children.RemoveAt(dl2.ListBox.Children.Count - 1);
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (!gui.TryRetrieveWidget(MultiDropListType.Instance, out var dl, modifiers))
			{
				break;
			}
			selectedIndices.Clear();
			for (int i = 0; i < dl.ListBox.Children.Count; i++)
			{
				if (dl.ListBox.Children[i].IsSelected)
				{
					selectedIndices.Add(i);
				}
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}
}
