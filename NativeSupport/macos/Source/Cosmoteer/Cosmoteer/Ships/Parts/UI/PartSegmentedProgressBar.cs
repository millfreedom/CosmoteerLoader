using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part component that draws a segmented progress bar below the part's health bar.
/// </summary>
internal class PartSegmentedProgressBar : BasePartProgressBar
{
	public new PartSegmentedProgressBarRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartSegmentedProgressBarRules>(base.Rules);
		}
	}

	public PartSegmentedProgressBar(PartSegmentedProgressBarRules rules)
		: base(rules)
	{
	}

	public override void DrawUIStatusBar(Rect uiRect)
	{
		float padding = 1f * GuiRoot.GlobalUIScale;
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Quad>(new Quad(uiRect, Color.Black));
		Rect innerRect = uiRect.Inflate(0f - padding, 0f - padding);
		if (Rules.PerSegmentColor)
		{
			DrawProgressBarSegmented(innerRect, padding);
		}
		else
		{
			DrawProgressBarMonoColor(innerRect, padding);
		}
	}

	private void DrawProgressBarMonoColor(Rect innerRect, float dividerWidth)
	{
		float value = Value;
		Color color = GetColor(value);
		innerRect.Width *= value;
		App.Graphics.Draw<Quad>(new Quad(innerRect, color));
		DrawDividers(innerRect, dividerWidth);
	}

	private void DrawProgressBarSegmented(Rect innerRect, float dividerWidth)
	{
		int segmentCount = Rules.SegmentCount.GetValue(Part, 1f);
		if (segmentCount <= 1)
		{
			DrawProgressBarMonoColor(innerRect, dividerWidth);
		}
		float value = Value;
		float filledSegments = (float)segmentCount * value;
		int dividerCount = segmentCount - 1;
		float totalDividerWidth = (float)dividerCount * dividerWidth;
		float availableWidth = innerRect.Width - totalDividerWidth;
		float segmentWidth = availableWidth / (float)segmentCount;
		float x = innerRect.X;
		for (int i = 0; i < segmentCount; i++)
		{
			float fill = Mathx.Min(filledSegments, 1f);
			filledSegments--;
			Color color = GetColor(fill);
			Rect segmentRect = new Rect(x, innerRect.Y, segmentWidth * fill, innerRect.Height);
			App.Graphics.Draw<Quad>(new Quad(segmentRect, color));
			x += segmentWidth + dividerWidth;
		}
		DrawDividers(innerRect, dividerWidth, dividerCount, segmentWidth);
	}

	private void DrawDividers(Rect innerRect, float dividerWidth)
	{
		int segmentCount = Rules.SegmentCount.GetValue(Part, 1f);
		if (segmentCount > 1)
		{
			int dividerCount = segmentCount - 1;
			float totalDividerWidth = (float)dividerCount * dividerWidth;
			float availableWidth = innerRect.Width - totalDividerWidth;
			float segmentWidth = availableWidth / (float)segmentCount;
			DrawDividers(innerRect, dividerWidth, dividerCount, segmentWidth);
		}
	}

	private static void DrawDividers(Rect innerRect, float dividerWidth, int dividerCount, float segmentWidth)
	{
		float x = innerRect.X;
		for (int i = 0; i < dividerCount; i++)
		{
			x += segmentWidth;
			Rect r = new Rect(x, innerRect.Y, dividerWidth, innerRect.Height);
			App.Graphics.Draw<Quad>(new Quad(r, Color.Black));
			x += dividerWidth;
		}
	}

	private Color GetColor(float value)
	{
		if (!(value >= 1f))
		{
			return Color.LerpHSVA(in Rules.LowColor, in Rules.HighColor, value);
		}
		return Rules.FullColor;
	}
}
