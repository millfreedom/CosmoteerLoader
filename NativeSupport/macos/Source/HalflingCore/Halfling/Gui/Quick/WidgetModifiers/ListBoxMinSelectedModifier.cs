namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the minimum number of children in a ListBox that may be selected at a time.
/// </summary>
public sealed class ListBoxMinSelectedModifier : BaseQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox, int, ListBoxMinSelectedModifier>
{
	public ListBoxMinSelectedModifier(int value)
		: base(value)
	{
	}

	protected override void Modify(ListBox<SelectableButton>.IHasListBox widget, int value)
	{
		widget.GetListBox().SelectionManager.MinSelected = value;
	}
}
