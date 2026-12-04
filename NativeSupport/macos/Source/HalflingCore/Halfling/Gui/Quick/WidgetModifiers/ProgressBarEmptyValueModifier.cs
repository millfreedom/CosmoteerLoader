namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the value at which a ProgressBar will be completely empty.
/// </summary>
public sealed class ProgressBarEmptyValueModifier : BaseQuickWidgetModifier<ProgressBar, float, ProgressBarEmptyValueModifier>
{
	public ProgressBarEmptyValueModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ProgressBar widget, float value)
	{
		widget.EmptyValue = value;
	}
}
