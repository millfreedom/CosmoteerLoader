namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the BlockOtherInputWhileFocused property of a text-edit widget.
/// </summary>
public sealed class TextEditBlockOtherInputWhileFocusedModifier : BaseQuickWidgetModifier<TextEditField, bool, TextEditBlockOtherInputWhileFocusedModifier>
{
	public TextEditBlockOtherInputWhileFocusedModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(TextEditField widget, bool value)
	{
		widget.BlockOtherInputWhileFocused = value;
	}
}
