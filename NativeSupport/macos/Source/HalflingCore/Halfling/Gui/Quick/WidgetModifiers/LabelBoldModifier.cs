using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label widget's text is bold.
/// </summary>
public sealed class LabelBoldModifier : BaseQuickWidgetModifier<Label, bool, LabelBoldModifier>
{
	public LabelBoldModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		if (value)
		{
			widget.TextRenderer.FontStyle |= FontStyle.Bold;
		}
		else
		{
			widget.TextRenderer.FontStyle &= ~FontStyle.Bold;
		}
	}
}
