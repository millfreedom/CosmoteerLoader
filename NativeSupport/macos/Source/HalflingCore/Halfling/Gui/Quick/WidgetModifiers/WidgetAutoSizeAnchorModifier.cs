using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.AnchorRect property of a Widget.
/// </summary>
public sealed class WidgetAutoSizeAnchorModifier : BaseQuickWidgetModifier<Widget, Vector2, WidgetAutoSizeAnchorModifier>
{
	public WidgetAutoSizeAnchorModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Vector2 value)
	{
		widget.AutoSize.Anchor = value;
	}
}
