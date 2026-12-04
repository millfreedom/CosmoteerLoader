using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.WidgetModifiers;

namespace Halfling.Developer.Editing;

/// <summary>
/// Contains extension methods for the QuickGui class.
/// </summary>
public static class QuickGuiExtensions
{
	/// <summary>
	/// Declares a layout region that is inlined with a label.
	/// </summary>
	/// <param name="labelText">The text to display on the label.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper InlineLabelLayout(this QuickGui gui, string labelText, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		return gui.InlineLabelLayout(labelText, 40f, labelModifiers);
	}

	/// <summary>
	/// Declares a layout region that is inlined with a label.
	/// </summary>
	/// <param name="labelText">The text to display on the label.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper InlineLabelLayout(this QuickGui gui, string labelText, float percentileWidth, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		LayoutPopper ret = gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom);
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.PercentileWidth(percentileWidth), QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.BorderPadding(2f, 0f, 2f, 0f)))
		{
			gui.Label(labelText, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.ClipText, new QuickWidgetModifierArray<Label>(labelModifiers));
			return ret;
		}
	}

	/// <summary>
	/// Declares a layout region that is inlined with a label, where the label should be very small.
	/// </summary>
	/// <param name="labelText">The text to display on the label.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper InlineSmallLabelLayout(this QuickGui gui, string labelText, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		return gui.InlineSmallLabelLayout(labelText, 24f, labelModifiers);
	}

	/// <summary>
	/// Declares a layout region that is inlined with a label, where the label should be very small.
	/// </summary>
	/// <param name="labelText">The text to display on the label.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper InlineSmallLabelLayout(this QuickGui gui, string labelText, float width, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		LayoutPopper ret = gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom);
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.MinAutoWidth(width), QuickWidgetModifiers.BorderPadding(2f, 0f, 2f, 0f)))
		{
			gui.Label(labelText, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.ClipText, QuickWidgetModifiers.AutoWidth, new QuickWidgetModifierArray<Label>(labelModifiers));
			return ret;
		}
	}

	/// <summary>
	/// Declares a layout region that is below a label.
	/// </summary>
	/// <param name="labelText">The text to display on the label.</param>
	/// <param name="labelModifiers">An optional list of modifiers to apply to the label widget.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper BelowLabelLayout(this QuickGui gui, string labelText, params IQuickWidgetModifier<Label>?[]? labelModifiers)
	{
		gui.Label(labelText, QuickWidgetModifiers.TextAlignLeft, new QuickWidgetModifierArray<Label>(labelModifiers));
		return gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.BorderPadding(24f, 0f, 0f, 0f));
	}
}
