using Halfling.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the background color of a Label widget.
/// </summary>
public sealed class LabelBackgroundColorModifier : BaseQuickWidgetModifier<Label, Color, LabelBackgroundColorModifier>
{
	public LabelBackgroundColorModifier(Color value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, Color value)
	{
		widget.TextRenderer.BackgroundColor = value;
	}
}
