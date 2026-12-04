using Halfling.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the color of a Label widget.
/// </summary>
public sealed class LabelColorModifier : BaseQuickWidgetModifier<Label, Color, LabelColorModifier>
{
	public LabelColorModifier(Color value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, Color value)
	{
		widget.TextRenderer.Color = value;
	}
}
