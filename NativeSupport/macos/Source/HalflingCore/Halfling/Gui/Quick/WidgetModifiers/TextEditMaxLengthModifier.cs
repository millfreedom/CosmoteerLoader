using Halfling.Gui.Components.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the maximum length of text for a text-edit widget.
/// </summary>
public sealed class TextEditMaxLengthModifier : BaseQuickWidgetModifier<ITextEditProperties, int, TextEditMaxLengthModifier>
{
	public TextEditMaxLengthModifier(int value)
		: base(value)
	{
	}

	protected override void Modify(ITextEditProperties widget, int value)
	{
		widget.MaxTextLength = value;
	}
}
