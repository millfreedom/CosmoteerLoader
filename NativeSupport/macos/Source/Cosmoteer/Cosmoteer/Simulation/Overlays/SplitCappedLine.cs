using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Defines, builds geometry for, and renders a three-slice capped line with an additional horizontal slice
/// allowing rendering of one or both of the top or bottom halves of the sprites. 
/// </summary>
internal class SplitCappedLine
{
	public enum SplitQuadMode
	{
		Top,
		Bottom,
		Both
	}

	[Serialize(Optional = true)]
	public ISprite? LineSprite;

	[Serialize(Optional = true)]
	public float LineThickness;

	/// <summary>
	/// Whether the line thickness and cap sizes are halved when rendering only one half of the horizontally sliced sprites.
	/// </summary>
	[Serialize(Optional = true)]
	public bool SplitRelativeThickness;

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

	/// <inheritdoc cref="M:Cosmoteer.Simulation.Overlays.CappedLine.SetQuads(Halfling.Graphics.GraphicsList{Halfling.Graphics.Quad},Halfling.Graphics.GraphicsList{Halfling.Graphics.Quad},Halfling.Graphics.GraphicsList{Halfling.Graphics.Quad},System.Nullable{System.Int32},Halfling.Geometry.Vector2,Halfling.Geometry.Vector2,Halfling.Graphics.Color,System.Single,System.Single)" />
	public void SetQuads(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads, int? quadIndex, Vector2 begin, Vector2 end, Color colorFactor, SplitQuadMode splitMode, float thicknessCapScale = 1f, float lengthOffsetForU = 0f)
	{
		if (SplitRelativeThickness && splitMode != SplitQuadMode.Both)
		{
			thicknessCapScale *= 0.5f;
		}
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
			Rect uvRect = _GetUVRect(LineSprite.UVRect);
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
			_SetQuad(beginCapQuads, new Quad(rotated2, BeginCapSprite.VertexColor * colorFactor, _GetUVRect(BeginCapSprite.UVRect)));
		}
		if (EndCapSprite != null && endCapQuads != null)
		{
			Vector2 size2 = EndCapSize * thicknessCapScale;
			RotRect rotated3 = Rect.CenteredOn(new Vector2(center.X + length / 2f + size2.X / 2f - EndCapOverlap * thicknessCapScale, center.Y), in size2).RotateAround(in center, dir);
			_SetQuad(endCapQuads, new Quad(rotated3, EndCapSprite.VertexColor * colorFactor, _GetUVRect(EndCapSprite.UVRect)));
		}
		Rect _GetUVRect(Rect baseUVRect)
		{
			switch (splitMode)
			{
			case SplitQuadMode.Top:
			{
				Rect result = baseUVRect;
				result.Height = baseUVRect.Height / 2f;
				return result;
			}
			case SplitQuadMode.Bottom:
			{
				Rect result = baseUVRect;
				result.Y = baseUVRect.Y + baseUVRect.Height / 2f;
				result.Height = baseUVRect.Height / 2f;
				return result;
			}
			case SplitQuadMode.Both:
				return baseUVRect;
			default:
				throw new ArgumentOutOfRangeException("splitMode", splitMode, null);
			}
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
}
