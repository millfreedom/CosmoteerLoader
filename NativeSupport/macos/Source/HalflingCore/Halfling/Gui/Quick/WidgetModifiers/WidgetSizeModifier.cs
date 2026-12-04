using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Size property of a Widget.
/// </summary>
public sealed class WidgetSizeModifier : BaseQuickWidgetModifier<Widget, Vector2, WidgetSizeModifier>
{
	public WidgetSizeModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Vector2 value)
	{
		widget.Size = value;
	}
}
