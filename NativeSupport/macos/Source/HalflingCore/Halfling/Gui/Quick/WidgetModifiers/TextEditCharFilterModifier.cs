using Halfling.Gui.Components.Text;
using Halfling.Input;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the character filter for a text-edit widget.
/// </summary>
public sealed class TextEditCharFilterModifier : BaseQuickWidgetModifier<ITextEditProperties, CharFilter, TextEditCharFilterModifier>
{
	public TextEditCharFilterModifier(CharFilter value)
		: base(value)
	{
	}

	protected override void Modify(ITextEditProperties widget, CharFilter value)
	{
		widget.CharFilter = value;
	}
}
