using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileSize property of a Widget.
/// </summary>
public sealed class WidgetPercentileSizeModifier : BaseQuickWidgetModifier<Widget, Vector2, WidgetPercentileSizeModifier>
{
	public WidgetPercentileSizeModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Vector2 value)
	{
		widget.PercentileSize = value;
	}
}
