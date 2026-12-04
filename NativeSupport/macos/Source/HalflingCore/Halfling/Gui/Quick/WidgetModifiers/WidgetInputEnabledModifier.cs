namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the SelfInputActive property of a Widget.
/// </summary>
public sealed class WidgetInputEnabledModifier : BaseQuickWidgetModifier<Widget, bool, WidgetInputEnabledModifier>
{
	public WidgetInputEnabledModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, bool value)
	{
		widget.SelfInputActive = value;
	}
}
