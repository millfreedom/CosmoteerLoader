using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the font style of a Label widget.
/// </summary>
public sealed class LabelFontStyleModifier : BaseQuickWidgetModifier<Label, FontStyle, LabelFontStyleModifier>
{
	public LabelFontStyleModifier(FontStyle value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, FontStyle value)
	{
		widget.TextRenderer.FontStyle = value;
	}
}
