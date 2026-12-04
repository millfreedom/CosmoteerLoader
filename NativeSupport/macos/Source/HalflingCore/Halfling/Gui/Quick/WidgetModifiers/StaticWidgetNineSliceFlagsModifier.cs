namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the draw flags of the specified widget.
/// </summary>
public sealed class StaticWidgetNineSliceFlagsModifier : BaseQuickWidgetModifier<StaticWidget, NineSliceFlags, StaticWidgetNineSliceFlagsModifier>
{
	public StaticWidgetNineSliceFlagsModifier(NineSliceFlags value)
		: base(value)
	{
	}

	protected override void Modify(StaticWidget widget, NineSliceFlags value)
	{
		widget.NineSlice.Flags = value;
	}
}
