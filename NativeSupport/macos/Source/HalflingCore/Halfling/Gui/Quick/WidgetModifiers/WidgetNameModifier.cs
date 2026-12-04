namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Name property of a Widget.
/// </summary>
public sealed class WidgetNameModifier : BaseQuickWidgetModifier<Widget, string, WidgetNameModifier>
{
	public WidgetNameModifier(string value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, string value)
	{
		widget.Name = value;
	}
}
