using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies a Label's horizontal alignment.
/// </summary>
public sealed class LabelHAlignmentModifier : BaseQuickWidgetModifier<Label, HAlignment, LabelHAlignmentModifier>
{
	public LabelHAlignmentModifier(HAlignment value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, HAlignment value)
	{
		widget.TextRenderer.HAlignment = value;
	}
}
