namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether a Label's text is clipped to its rect.
/// </summary>
public sealed class LabelClipModifier : BaseQuickWidgetModifier<Label, bool, LabelClipModifier>
{
	public LabelClipModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, bool value)
	{
		widget.TextRenderer.Clip = value;
	}
}
