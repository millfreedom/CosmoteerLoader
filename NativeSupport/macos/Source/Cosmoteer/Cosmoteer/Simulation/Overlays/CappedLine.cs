using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Stores the definition for a three-slices capped line and exposes methods to render it.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CappedLine
{
	[Serialize(Optional = true)]
	public ISprite? LineSprite;

	[Serialize(Optional = true)]
	public float LineThickness;

	[Serialize(Optional = true)]
	public float LineBeginOverhang;

	[Serialize(Optional = true)]
	public float LineEndOverhang;

	[Serialize(Optional = true)]
	public float LineUPerLength;

	[Serialize(Optional = true)]
	public ISprite? BeginCapSprite;

	[Serialize(Optional = true)]
	public Vector2 BeginCapSize;

	[Serialize(Optional = true)]
	public float BeginCapOverlap;

	[Serialize(Optional = true)]
	public ISprite? EndCapSprite;

	[Serialize(Optional = true)]
	public Vector2 EndCapSize;

	[Serialize(Optional = true)]
	public float EndCapOverlap;

	/// <summary>
	/// Draws this three-sliced cap line to the screen in world coordinates.
	/// </summary>
	/// <param name="begin">World-space beginning point of the line.</param>
	/// <param name="end">World-space ending point of the line.</param>
	/// <param name="colorFactor">Factor by which vertex colors will be scaled.</param>
	/// <param name="thicknessCapScale">Factor by which the line's thickness and begin/end caps will be scaled.</param>
	/// <param name="lengthOffsetForU">The offset to add to the line's starting length for the purposes of calculating its U texture coordinate.</param>
	/// <param name="lineUVRect">If not null, overrides the UV rect of the line (not including caps), ignoring LineUPerLength and lengthOffsetForU.</param>
	public void Draw(Vector2 begin, Vector2 end, Color colorFactor, float thicknessCapScale = 1f, float lengthOffsetForU = 0f, bool drawLine = true, bool drawBeginCap = true, bool drawEndCap = true, Rect? lineUVRect = null)
	{
		if (!LineEndOverhang.Equals(0f))
		{
			end = end.TranslateToward(in begin, (0f - LineEndOverhang) * thicknessCapScale);
		}
		if (!LineBeginOverhang.Equals(0f))
		{
			begin = begin.TranslateToward(in end, (0f - LineBeginOverhang) * thicknessCapScale);
		}
		Vector2 center = (begin + end) / 2f;
		float length = begin.DistanceTo(in end);
		Direction dir = begin.DirectionTo(in end);
		if ((LineSprite != null) & drawLine)
		{
			RotRect rotated = Rect.CenteredOn(in center, new Vector2(length, LineThickness * thicknessCapScale)).RotateAround(in center, dir);
			Rect uvRect = LineSprite.UVRect;
			if (lineUVRect.HasValue)
			{
				Rect overrideUVRect = lineUVRect.GetValueOrDefault();
				uvRect = overrideUVRect;
			}
			else if (!LineUPerLength.Equals(0f))
			{
				uvRect.X += lengthOffsetForU * LineUPerLength / thicknessCapScale;
				uvRect.Width *= length * LineUPerLength / thicknessCapScale;
			}
			App.Graphics.SetToMaterial(LineSprite);
			Quad quad = new Quad(rotated, LineSprite.VertexColor * colorFactor, uvRect);
			App.Graphics.Draw(in quad);
		}
		if ((BeginCapSprite != null) & drawBeginCap)
		{
			Vector2 size = BeginCapSize * thicknessCapScale;
			RotRect rotated2 = Rect.CenteredOn(new Vector2(center.X - length / 2f - size.X / 2f + BeginCapOverlap * thicknessCapScale, center.Y), in size).RotateAround(in center, dir);
			App.Graphics.SetToMaterial(BeginCapSprite);
			Quad quad2 = new Quad(rotated2, BeginCapSprite.VertexColor * colorFactor, BeginCapSprite.UVRect);
			App.Graphics.Draw(in quad2);
		}
		if ((EndCapSprite != null) & drawEndCap)
		{
			Vector2 size2 = EndCapSize * thicknessCapScale;
			RotRect rotated3 = Rect.CenteredOn(new Vector2(center.X + length / 2f + size2.X / 2f - EndCapOverlap * thicknessCapScale, center.Y), in size2).RotateAround(in center, dir);
			App.Graphics.SetToMaterial(EndCapSprite);
			Quad quad3 = new Quad(rotated3, EndCapSprite.VertexColor * colorFactor, EndCapSprite.UVRect);
			App.Graphics.Draw(in quad3);
		}
	}

	/// <summary>
	/// Sets the quads at the specified index in each of the specified graphics lists to render a capped line with the specified properties.
	/// </summary>
	/// <param name="quadIndex">The index of the quads to set. If null, new quads are appended, instead.</param>
	/// <param name="begin">World-space beginning point of the line.</param>
	/// <param name="end">World-space ending point of the line.</param>
	/// <param name="colorFactor">Factor by which vertex colors will be scaled.</param>
	/// <param name="thicknessCapScale">Factor by which the line's thickness and begin/end caps will be scaled.</param>
	/// <param name="lengthOffsetForU">The offset to add to the line's starting length for the purposes of calculating its U texture coordinate.</param>
	public void SetQuads(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads, int? quadIndex, Vector2 begin, Vector2 end, Color colorFactor, float thicknessCapScale = 1f, float lengthOffsetForU = 0f)
	{
		if (!LineEndOverhang.Equals(0f))
		{
			end = end.TranslateToward(in begin, (0f - LineEndOverhang) * thicknessCapScale);
		}
		if (!LineBeginOverhang.Equals(0f))
		{
			begin = begin.TranslateToward(in end, (0f - LineBeginOverhang) * thicknessCapScale);
		}
		Vector2 center = (begin + end) / 2f;
		float length = begin.DistanceTo(in end);
		Direction dir = begin.DirectionTo(in end);
		if (LineSprite != null && lineQuads != null)
		{
			RotRect rotated = Rect.CenteredOn(in center, new Vector2(length, LineThickness * thicknessCapScale)).RotateAround(in center, dir);
			Rect uvRect = LineSprite.UVRect;
			if (!LineUPerLength.Equals(0f))
			{
				uvRect.X += lengthOffsetForU * LineUPerLength / thicknessCapScale;
				uvRect.Width *= length * LineUPerLength / thicknessCapScale;
			}
			_SetQuad(lineQuads, new Quad(rotated, LineSprite.VertexColor * colorFactor, uvRect));
		}
		if (BeginCapSprite != null && beginCapQuads != null)
		{
			Vector2 size = BeginCapSize * thicknessCapScale;
			RotRect rotated2 = Rect.CenteredOn(new Vector2(center.X - length / 2f - size.X / 2f + BeginCapOverlap * thicknessCapScale, center.Y), in size).RotateAround(in center, dir);
			_SetQuad(beginCapQuads, new Quad(rotated2, BeginCapSprite.VertexColor * colorFactor, BeginCapSprite.UVRect));
		}
		if (EndCapSprite != null && endCapQuads != null)
		{
			Vector2 size2 = EndCapSize * thicknessCapScale;
			RotRect rotated3 = Rect.CenteredOn(new Vector2(center.X + length / 2f + size2.X / 2f - EndCapOverlap * thicknessCapScale, center.Y), in size2).RotateAround(in center, dir);
			_SetQuad(endCapQuads, new Quad(rotated3, EndCapSprite.VertexColor * colorFactor, EndCapSprite.UVRect));
		}
		void _SetQuad(GraphicsList<Quad> quads, Quad quad)
		{
			if (quadIndex.HasValue)
			{
				int i = quadIndex.GetValueOrDefault();
				quads[i] = quad;
			}
			else
			{
				quads.Add(quad);
			}
		}
	}

	/// <summary>
	/// Returns the render bounds for this CappedLine given the specified world-relative begin and end points.
	/// </summary>
	/// <param name="begin">World-space beginning point of the line.</param>
	/// <param name="end">World-space ending point of the line.</param>
	/// <param name="thicknessCapScale">Factor by which the line's thickness and begin/end caps will be scaled.</param>
	public Rect GetRenderBounds(Vector2 begin, Vector2 end, float thicknessCapScale = 1f)
	{
		float extend = LineThickness;
		extend = Mathx.Max(extend, Mathx.Max(BeginCapSize.X, BeginCapSize.Y));
		extend = Mathx.Max(extend, Mathx.Max(EndCapSize.X, EndCapSize.Y));
		extend *= thicknessCapScale / 2f;
		return Rect.BoundPoints(in begin, in end).Inflate(extend);
	}
}
