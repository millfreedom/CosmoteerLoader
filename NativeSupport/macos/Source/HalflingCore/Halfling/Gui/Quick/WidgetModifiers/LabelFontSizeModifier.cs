namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the font size of a Label widget.
/// </summary>
public sealed class LabelFontSizeModifier : BaseQuickWidgetModifier<Label, int, LabelFontSizeModifier>
{
	public LabelFontSizeModifier(int value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, int value)
	{
		widget.TextRenderer.FontSize = value;
	}
}
