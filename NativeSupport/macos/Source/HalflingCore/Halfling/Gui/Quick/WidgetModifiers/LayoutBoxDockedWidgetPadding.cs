using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the padding between the docked children in a LayoutBox.
/// </summary>
public sealed class LayoutBoxDockedWidgetPadding : BaseQuickWidgetModifier<LayoutBox<Widget, Widget>, Vector2, LayoutBoxDockedWidgetPadding>
{
	public LayoutBoxDockedWidgetPadding(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(LayoutBox<Widget, Widget> widget, Vector2 value)
	{
		widget.DockedChildren.WidgetPadding = value;
	}
}
