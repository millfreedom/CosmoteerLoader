using System;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Renders the grid to the screen.
/// </summary>
internal class GridRenderer : SimComponent
{
	/// <summary>
	/// Specifies which style of background grid to render.
	/// </summary>
	public enum GridStyle
	{
		Lines,
		Crosses,
		Off
	}

	/// <summary>
	/// Gets the rules for this GridRenderer.
	/// </summary>
	public GridRules Rules { get; }

	/// <summary>
	/// Creates a new grid renderer component.
	/// </summary>
	public GridRenderer(SimRoot sim, GridRules rules, int bucket)
		: base(sim)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		RenderBucket = bucket;
		RenderLayer = 2;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Draws a grid over the specified area.
	/// </summary>
	public static void DrawGrid(GridStyle style, RotRect viewRect, GridRules rules, Color colorFactor, float camScale)
	{
		if (!(colorFactor.A <= 0f) && style != GridStyle.Off)
		{
			App.Graphics.SetToMaterial(null);
			GraphicsManager graphics = App.Graphics;
			graphics.Color *= colorFactor;
			float orthoSize = Mathx.Max(Mathx.Max(viewRect.Width, viewRect.Height), rules.MinViewSize) / (float)rules.DesiredLinesAcross;
			float res;
			for (res = 1f; res < orthoSize; res *= (float)rules.ResolutionIncrementFactor)
			{
			}
			float orthoSizeLow = res / (float)rules.ResolutionIncrementFactor;
			float orthoSizeHigh = res;
			float alpha = Mathx.Lerp(1f, 0f, (orthoSize - orthoSizeLow) / (orthoSizeHigh - orthoSizeLow));
			Rect boundingRect = viewRect.BoundingRect;
			if (res <= 1f)
			{
				DrawGridLod(style, 1f, boundingRect, rules.LineColor, camScale);
				return;
			}
			DrawGridLod(style, res / (float)rules.ResolutionIncrementFactor, boundingRect, rules.LineColor * new Color(1f, 1f, 1f, alpha), camScale);
			DrawGridLod(style, res, boundingRect, rules.LineColor * new Color(1f, 1f, 1f, 1f - alpha), camScale);
		}
	}

	/// <summary>
	/// Draws a grid over the specified area using the current material.
	/// </summary>
	public static void DrawGridLod(GridStyle style, float resolution, Rect rect, Color lineColor, float camScale)
	{
		switch (style)
		{
		case GridStyle.Lines:
		{
			for (float y2 = Mathx.Ceiling(rect.Top / resolution) * resolution; y2 < rect.Bottom; y2 += resolution)
			{
				Seg seg = new Seg(new Segment(new Vector2(rect.Left, y2), new Vector2(rect.Right, y2)), lineColor);
				App.Graphics.Draw(in seg);
			}
			for (float x2 = Mathx.Ceiling(rect.Left / resolution) * resolution; x2 < rect.Right; x2 += resolution)
			{
				Seg seg2 = new Seg(new Segment(new Vector2(x2, rect.Top), new Vector2(x2, rect.Bottom)), lineColor);
				App.Graphics.Draw(in seg2);
			}
			break;
		}
		case GridStyle.Crosses:
		{
			float crossLength = camScale * 0.5f;
			for (float y = Mathx.Ceiling(rect.Top / resolution) * resolution; y < rect.Bottom; y += resolution)
			{
				for (float x = Mathx.Ceiling(rect.Left / resolution) * resolution; x < rect.Right; x += resolution)
				{
					Seg s1 = new Seg(new Vector2(x - crossLength, y), new Vector2(x + crossLength, y), lineColor);
					Seg s2 = new Seg(new Vector2(x, y - crossLength), new Vector2(x, y + crossLength), lineColor);
					App.Graphics.Draw(in s1);
					App.Graphics.Draw(in s2);
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException("style", style, null);
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (Settings.BackgroundGridStyle == GridStyle.Off)
		{
			return;
		}
		float opacity = Sim.GridOpacity;
		if (opacity <= 0f)
		{
			return;
		}
		Color color = new Color(1f, 1f, 1f, opacity);
		viewRect = Node.TransformShapeFromWorld(viewRect);
		using (App.Graphics.PushTransformMultiply(Node.WorldTransform))
		{
			DrawGrid(Settings.BackgroundGridStyle, viewRect, Rules, color, camera.Node.WorldUniformScale);
		}
	}
}
