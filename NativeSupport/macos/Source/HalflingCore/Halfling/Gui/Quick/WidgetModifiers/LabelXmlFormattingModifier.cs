namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label uses XML formatting.
/// </summary>
public sealed class LabelXmlFormattingModifier : BaseQuickWidgetModifier<Label, bool, LabelXmlFormattingModifier>
{
	public LabelXmlFormattingModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		widget.TextRenderer.XmlFormatting = value;
	}
}
