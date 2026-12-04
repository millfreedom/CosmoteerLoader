using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label widget's text is italic.
/// </summary>
public sealed class LabelItalicModifier : BaseQuickWidgetModifier<Label, bool, LabelItalicModifier>
{
	public LabelItalicModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		if (value)
		{
			widget.TextRenderer.FontStyle |= FontStyle.Italic;
		}
		else
		{
			widget.TextRenderer.FontStyle &= ~FontStyle.Italic;
		}
	}
}
