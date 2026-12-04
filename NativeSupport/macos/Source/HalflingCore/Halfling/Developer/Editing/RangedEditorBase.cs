using System;
using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing;

/// <summary>
/// Extends the ParsingEditorBase class to handle values with a range specified by a RangedAttribute.
/// </summary>
public abstract class RangedEditorBase<TValue> : EditorBase<TValue>
{
	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	protected sealed override TValue? OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, TValue curValue, string curPath, EditorFlags flags)
	{
		RangedAttribute ra = EditorHelpers.GetAttribute<RangedAttribute>(member);
		if (ra == null)
		{
			return OnUnrangedEditorGui(gui, ef, member, curValue, curPath, flags);
		}
		if (!ra.HasSlider)
		{
			curValue = OnUnrangedEditorGui(gui, ef, member, curValue, curPath, flags);
			double curValueAsDouble = Convert.ToDouble(curValue);
			curValueAsDouble = Mathx.Clamp(curValueAsDouble, ra.MinValue, ra.MaxValue);
			return (TValue)Convert.ChangeType(curValueAsDouble, typeof(TValue));
		}
		QuickVar<bool> noSlider = gui.GetVariable<bool>(curPath + ".noSlider");
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasNoSlider = noSlider;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Slider", !wasNoSlider) & wasNoSlider)
				{
					noSlider.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Text", wasNoSlider) && !wasNoSlider)
				{
					noSlider.Value = true;
				}
			}
		}
		if ((bool)noSlider)
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, contextMenu, EditorHelpers.ContextMenuTooltip))
			{
				curValue = OnUnrangedEditorGui(gui, ef, member, curValue, curPath, flags);
			}
			double curValueAsDouble2 = Convert.ToDouble(curValue);
			curValueAsDouble2 = Mathx.Clamp(curValueAsDouble2, ra.MinValue, ra.MaxValue);
			return (TValue)Convert.ChangeType(curValueAsDouble2, typeof(TValue));
		}
		float sliderInterval = ((!(ra.SliderInterval > 0.0)) ? ((float)(Convert.ToDouble(Convert.ChangeType(0.5, typeof(TValue))).Equals(0.0) ? 1 : 0)) : Convert.ToSingle(Convert.ChangeType(ra.SliderInterval, typeof(TValue))));
		float curValueAsFloat = Convert.ToSingle(curValue);
		curValueAsFloat = gui.HorizontalScrollBar(curValueAsFloat, QuickWidgetModifiers.MinValue((float)ra.MinValue), QuickWidgetModifiers.MaxValue((float)ra.MaxValue), QuickWidgetModifiers.ScrollInterval(sliderInterval), QuickWidgetModifiers.ShowValueText, contextMenu, EditorHelpers.ContextMenuTooltip, EditorHelpers.ReadOnly(flags));
		return (TValue)Convert.ChangeType(curValueAsFloat, typeof(TValue));
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	protected abstract TValue OnUnrangedEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, TValue curValue, string curPath, EditorFlags flags);
}
