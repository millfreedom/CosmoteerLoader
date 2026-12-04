using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the RenderSettings.Rotation property of a Widget.
/// </summary>
public sealed class WidgetRenderRotationModifier : BaseQuickWidgetModifier<Widget, Angle, WidgetRenderRotationModifier>
{
	public WidgetRenderRotationModifier(Angle value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Angle value)
	{
		widget.RenderSettings.Rotation = value;
	}
}
