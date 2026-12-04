namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the maximum number of children in a ListBox that may be selected at a time.
/// </summary>
public sealed class ListBoxMaxSelectedModifier : BaseQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox, int, ListBoxMaxSelectedModifier>
{
	public ListBoxMaxSelectedModifier(int value)
		: base(value)
	{
	}

	protected override void Modify(ListBox<SelectableButton>.IHasListBox widget, int value)
	{
		widget.GetListBox().SelectionManager.MaxSelected = value;
	}
}
