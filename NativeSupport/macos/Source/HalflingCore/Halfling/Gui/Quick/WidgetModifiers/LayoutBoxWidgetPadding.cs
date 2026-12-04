using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the padding between the regular children in a LayoutBox.
/// </summary>
public sealed class LayoutBoxWidgetPadding : BaseQuickWidgetModifier<LayoutBox<Widget, Widget>, Vector2, LayoutBoxWidgetPadding>
{
	public LayoutBoxWidgetPadding(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(LayoutBox<Widget, Widget> widget, Vector2 value)
	{
		widget.Children.WidgetPadding = value;
	}
}
