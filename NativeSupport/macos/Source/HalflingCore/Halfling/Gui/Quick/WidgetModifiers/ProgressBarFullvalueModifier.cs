namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the value at which a ProgressBar will be completely full.
/// </summary>
public sealed class ProgressBarFullvalueModifier : BaseQuickWidgetModifier<ProgressBar, float, ProgressBarFullvalueModifier>
{
	public ProgressBarFullvalueModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ProgressBar widget, float value)
	{
		widget.FullValue = value;
	}
}
