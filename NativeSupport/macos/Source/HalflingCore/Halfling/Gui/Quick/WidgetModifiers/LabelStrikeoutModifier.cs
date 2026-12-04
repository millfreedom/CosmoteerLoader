using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label widget's text is struck out.
/// </summary>
public sealed class LabelStrikeoutModifier : BaseQuickWidgetModifier<Label, bool, LabelStrikeoutModifier>
{
	public LabelStrikeoutModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		if (value)
		{
			widget.TextRenderer.FontStyle |= FontStyle.Strikeout;
		}
		else
		{
			widget.TextRenderer.FontStyle &= ~FontStyle.Strikeout;
		}
	}
}
