namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the empty space around the text on a Label.
/// </summary>
public sealed class LabelPaddingModifier : BaseQuickWidgetModifier<Label, Borders, LabelPaddingModifier>
{
	public LabelPaddingModifier(Borders value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, Borders value)
	{
		widget.TextRenderer.Padding = value;
	}
}
