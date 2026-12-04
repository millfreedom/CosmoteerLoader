using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Location property of a Widget.
/// </summary>
public sealed class WidgetLocationModifier : BaseQuickWidgetModifier<Widget, Vector2, WidgetLocationModifier>
{
	public WidgetLocationModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Vector2 value)
	{
		widget.Location = value;
	}
}
