using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the font of a Label widget.
/// </summary>
public sealed class LabelFontModifier : BaseQuickWidgetModifier<Label, Font, LabelFontModifier>
{
	public LabelFontModifier(Font value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, Font value)
	{
		widget.TextRenderer.Font = value;
	}
}
