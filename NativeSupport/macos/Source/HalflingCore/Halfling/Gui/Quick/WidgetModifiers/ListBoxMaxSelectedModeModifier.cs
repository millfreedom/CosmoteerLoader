namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the action to take when the maximum number of children in a ListBox is already selected.
/// </summary>
public sealed class ListBoxMaxSelectedModeModifier : BaseQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox, MaxSelectedMode, ListBoxMaxSelectedModeModifier>
{
	public ListBoxMaxSelectedModeModifier(MaxSelectedMode value)
		: base(value)
	{
	}

	protected override void Modify(ListBox<SelectableButton>.IHasListBox widget, MaxSelectedMode value)
	{
		widget.GetListBox().SelectionManager.MaxSelectedMode = value;
	}
}
