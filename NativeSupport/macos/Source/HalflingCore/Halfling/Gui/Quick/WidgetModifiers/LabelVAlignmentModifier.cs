using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies a Label's vertical alignment.
/// </summary>
public sealed class LabelVAlignmentModifier : BaseQuickWidgetModifier<Label, VAlignment, LabelVAlignmentModifier>
{
	public LabelVAlignmentModifier(VAlignment value)
		: base(value)
	{
	}

	protected override void Modify(Label widget, VAlignment value)
	{
		widget.TextRenderer.VAlignment = value;
	}
}
