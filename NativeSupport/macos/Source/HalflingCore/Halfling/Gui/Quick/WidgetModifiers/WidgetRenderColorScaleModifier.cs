using Halfling.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the RenderSettings.ColorScale property of a Widget.
/// </summary>
public sealed class WidgetRenderColorScaleModifier : BaseQuickWidgetModifier<Widget, Color, WidgetRenderColorScaleModifier>
{
	public WidgetRenderColorScaleModifier(Color value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Color value)
	{
		widget.RenderSettings.ColorScale = value;
	}
}
