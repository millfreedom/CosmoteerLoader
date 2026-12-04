using System;
using Halfling;
using Halfling.Gui;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Gui;

internal static class UITools
{
	/// <summary>
	/// Wraps the specified widget in a box with a label on its left.
	/// </summary>
	/// <returns>The box containing the widget and its label.</returns>
	public static SimpleBox WrapInLabeledBox(Widget toWrap, ITextProvider label, float labelPercWidth = 50f, float height = 32f, bool xmlFormatting = false)
	{
		if (toWrap == null)
		{
			throw new ArgumentNullException("toWrap");
		}
		if (label == null)
		{
			throw new ArgumentNullException("label");
		}
		SimpleBox wrapBox = new SimpleBox();
		wrapBox.Height = height;
		wrapBox.NineSlice.Flags = NineSliceFlags.None;
		Label lbl = new Label();
		lbl.PercentileWidth = labelPercWidth;
		lbl.Height = Mathx.Min(height, 32f);
		lbl.TextProvider = label;
		lbl.TextRenderer.XmlFormatting = xmlFormatting;
		wrapBox.AddChild(lbl);
		toWrap.PercentileLeft = labelPercWidth;
		toWrap.PercentileWidth = 100f - labelPercWidth;
		toWrap.Height = height;
		wrapBox.AddChild(toWrap);
		return wrapBox;
	}

	/// <summary>
	/// Wraps the specified widget in a box with a label on its left.
	/// </summary>
	/// <returns>The box containing the widget and its label.</returns>
	public static SimpleBox WrapInFixedLabeledBox(Widget toWrap, ITextProvider label, float labelWidth, float height = 32f, bool xmlFormatting = false)
	{
		if (toWrap == null)
		{
			throw new ArgumentNullException("toWrap");
		}
		if (label == null)
		{
			throw new ArgumentNullException("label");
		}
		SimpleBox wrapBox = new SimpleBox();
		wrapBox.Height = height;
		wrapBox.NineSlice.Flags = NineSliceFlags.None;
		Label lbl = new Label();
		lbl.Width = labelWidth;
		lbl.Height = Mathx.Min(height, 32f);
		lbl.TextProvider = label;
		lbl.TextRenderer.XmlFormatting = xmlFormatting;
		wrapBox.AddChild(lbl);
		toWrap.PercentileWidth = 100f;
		toWrap.Left = labelWidth;
		toWrap.Height = height;
		wrapBox.AddChild(toWrap);
		return wrapBox;
	}
}
