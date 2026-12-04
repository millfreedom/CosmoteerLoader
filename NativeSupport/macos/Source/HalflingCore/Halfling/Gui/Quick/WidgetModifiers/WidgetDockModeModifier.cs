namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the DockMode property of a Widget.
/// </summary>
public sealed class WidgetDockModeModifier : BaseQuickWidgetModifier<Widget, DockMode, WidgetDockModeModifier>
{
	public WidgetDockModeModifier(DockMode value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, DockMode value)
	{
		widget.DockMode = value;
	}
}
