using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label widget's text is underlined.
/// </summary>
public sealed class LabelUnderlineModifier : BaseQuickWidgetModifier<Label, bool, LabelUnderlineModifier>
{
	public LabelUnderlineModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		if (value)
		{
			widget.TextRenderer.FontStyle |= FontStyle.Underline;
		}
		else
		{
			widget.TextRenderer.FontStyle &= ~FontStyle.Underline;
		}
	}
}
