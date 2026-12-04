using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether and how a Label's over-sized text is changed to fit its rect.
/// </summary>
public sealed class LabelOversizeModeModifier : BaseQuickWidgetModifier<Label, OversizeMode, LabelOversizeModeModifier>
{
	public LabelOversizeModeModifier(OversizeMode value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, OversizeMode value)
	{
		widget.TextRenderer.OversizeMode = value;
	}
}
