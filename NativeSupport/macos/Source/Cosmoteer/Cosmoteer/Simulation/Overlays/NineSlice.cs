using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Stores the definition for a nine-sliced sprite and exposes methods to render it.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class NineSlice
{
	[Serialize(Optional = true)]
	public ISprite? TopLeftSprite;

	[Serialize(Optional = true)]
	public ISprite? TopSprite;

	[Serialize(Optional = true)]
	public ISprite? TopRightSprite;

	[Serialize(Optional = true)]
	public ISprite? LeftSprite;

	[Serialize(Optional = true)]
	public ISprite? CenterSprite;

	[Serialize(Optional = true)]
	public ISprite? RightSprite;

	[Serialize(Optional = true)]
	public ISprite? BottomLeftSprite;

	[Serialize(Optional = true)]
	public ISprite? BottomSprite;

	[Serialize(Optional = true)]
	public ISprite? BottomRightSprite;

	[Serialize(Optional = true)]
	public Borders Borders;

	[Serialize(Optional = true)]
	public Borders Bleed;

	[Serialize(Optional = true)]
	public float EdgeCenterUPerWidth;

	[Serialize(Optional = true)]
	public float EdgeCenterVPerHeight;

	/// <summary>
	/// Gets the number of sprites in each nine-slice.
	/// </summary>
	public int SpriteCount { get; }

	/// <summary>
	/// Gets the material used to render this whole nine-slice.
	/// Will be null if multiple materials are used.
	/// </summary>
	public IMaterial? SingleMaterial { get; private set; }

	/// <summary>
	/// Reads a NineSlice from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected NineSlice(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		bool materialsIncompatible = false;
		if (TopLeftSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(TopLeftSprite);
		}
		if (TopSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(TopSprite);
		}
		if (TopRightSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(TopRightSprite);
		}
		if (LeftSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(LeftSprite);
		}
		if (CenterSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(CenterSprite);
		}
		if (RightSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(RightSprite);
		}
		if (BottomLeftSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(BottomLeftSprite);
		}
		if (BottomSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(BottomSprite);
		}
		if (BottomRightSprite != null)
		{
			int spriteCount = SpriteCount;
			SpriteCount = spriteCount + 1;
			_SetSingleMaterial(BottomRightSprite);
		}
		void _SetSingleMaterial(IMaterial mat)
		{
			if (!materialsIncompatible)
			{
				if (SingleMaterial == null)
				{
					SingleMaterial = mat;
				}
				else if (!SingleMaterial.EqualsMaterial(mat))
				{
					SingleMaterial = null;
					materialsIncompatible = true;
				}
			}
		}
	}

	/// <summary>
	/// Draws a nine-sliced rectangle to the screen in world coordinates.
	/// </summary>
	/// <param name="rect">World-space rectangle to draw.</param>
	/// <param name="rot">World-space rotation of rectangle.</param>
	/// <param name="colorFactor">Factor by which vertex colors will be scaled.</param>
	/// <param name="borderScale">Amount by which borders should be scaled.</param>
	public void Draw(Rect rect, Direction rot, Color colorFactor, float borderScale = 1f)
	{
		if (SingleMaterial != null)
		{
			App.Graphics.SetToMaterial(SingleMaterial);
		}
		Rect outerRect = (Bleed * borderScale).ExtendRect(rect);
		Rect innerRect = (Borders * borderScale).ShrinkRect(outerRect);
		Vector2 center = rect.Center;
		if (TopLeftSprite != null)
		{
			Rect r = Rect.FromEdges(outerRect.Left, outerRect.Top, innerRect.Left, innerRect.Top);
			_DrawSprite(TopLeftSprite, r);
		}
		if (TopSprite != null)
		{
			Rect r2 = Rect.FromEdges(innerRect.Left, outerRect.Top, innerRect.Right, innerRect.Top);
			_DrawSprite(TopSprite, r2, multiplyU: true);
		}
		if (TopRightSprite != null)
		{
			Rect r3 = Rect.FromEdges(innerRect.Right, outerRect.Top, outerRect.Right, innerRect.Top);
			_DrawSprite(TopRightSprite, r3);
		}
		if (LeftSprite != null)
		{
			Rect r4 = Rect.FromEdges(outerRect.Left, innerRect.Top, innerRect.Left, innerRect.Bottom);
			_DrawSprite(LeftSprite, r4, multiplyU: false, multiplyV: true);
		}
		if (CenterSprite != null)
		{
			_DrawSprite(CenterSprite, innerRect, multiplyU: true, multiplyV: true);
		}
		if (RightSprite != null)
		{
			Rect r5 = Rect.FromEdges(innerRect.Right, innerRect.Top, outerRect.Right, innerRect.Bottom);
			_DrawSprite(RightSprite, r5, multiplyU: false, multiplyV: true);
		}
		if (BottomLeftSprite != null)
		{
			Rect r6 = Rect.FromEdges(outerRect.Left, innerRect.Bottom, innerRect.Left, outerRect.Bottom);
			_DrawSprite(BottomLeftSprite, r6);
		}
		if (BottomSprite != null)
		{
			Rect r7 = Rect.FromEdges(innerRect.Left, innerRect.Bottom, innerRect.Right, outerRect.Bottom);
			_DrawSprite(BottomSprite, r7, multiplyU: true);
		}
		if (BottomRightSprite != null)
		{
			Rect r8 = Rect.FromEdges(innerRect.Right, innerRect.Bottom, outerRect.Right, outerRect.Bottom);
			_DrawSprite(BottomRightSprite, r8);
		}
		void _DrawSprite(ISprite sprite, Rect rect2, bool multiplyU = false, bool multiplyV = false)
		{
			if (SingleMaterial == null)
			{
				App.Graphics.SetToMaterial(sprite);
			}
			Rect uvRect = sprite.UVRect;
			if (multiplyU && !EdgeCenterUPerWidth.Equals(0f))
			{
				uvRect.Width *= rect.Width * EdgeCenterUPerWidth;
			}
			if (multiplyV && !EdgeCenterVPerHeight.Equals(0f))
			{
				uvRect.Height *= rect.Height * EdgeCenterVPerHeight;
			}
			RotRect rr = rect2.RotateAround(in center, rot);
			Quad quad = new Quad(rr, sprite.VertexColor * colorFactor, uvRect);
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Draws a nine-sliced rectangle to the screen in world coordinates.
	/// </summary>
	/// <param name="rr">World-space rectangle to draw.</param>
	/// <param name="colorFactor">Factor by which vertex colors will be scaled.</param>
	/// <param name="borderScale">Amount by which borders should be scaled.</param>
	public void Draw(RotRect rr, Color colorFactor, float borderScale = 1f)
	{
		Rect centered = Rect.CenteredOn(rr.Center, rr.Size);
		Draw(centered, rr.Rotation, colorFactor, borderScale);
	}

	/// <summary>
	/// Sets the quad starting at the specified index in the specified GraphicsList to the nine slice sprites.
	/// </summary>
	/// <param name="list">The GraphicsList in which the quads will be stored.</param>
	/// <param name="quadStartIndex">The index of the first quad to store.</param>
	/// <param name="rect">World-space rectangle to draw.</param>
	/// <param name="rot">World-space rotation of rectangle.</param>
	/// <param name="colorFactor">Factor by which vertex colors will be scaled.</param>
	/// <param name="borderScale">Amount by which borders should be scaled.</param>
	public void SetQuads(GraphicsList<Quad> list, int quadStartIndex, Rect rect, Direction rot, Color colorFactor, float borderScale = 1f)
	{
		Rect outerRect = (Bleed * borderScale).ExtendRect(rect);
		Rect innerRect = (Borders * borderScale).ShrinkRect(outerRect);
		Vector2 center = rect.Center;
		if (TopLeftSprite != null)
		{
			Rect r = Rect.FromEdges(outerRect.Left, outerRect.Top, innerRect.Left, innerRect.Top);
			_SetQuad(TopLeftSprite, r);
		}
		if (TopSprite != null)
		{
			Rect r2 = Rect.FromEdges(innerRect.Left, outerRect.Top, innerRect.Right, innerRect.Top);
			_SetQuad(TopSprite, r2, multiplyU: true);
		}
		if (TopRightSprite != null)
		{
			Rect r3 = Rect.FromEdges(innerRect.Right, outerRect.Top, outerRect.Right, innerRect.Top);
			_SetQuad(TopRightSprite, r3);
		}
		if (LeftSprite != null)
		{
			Rect r4 = Rect.FromEdges(outerRect.Left, innerRect.Top, innerRect.Left, innerRect.Bottom);
			_SetQuad(LeftSprite, r4, multiplyU: false, multiplyV: true);
		}
		if (CenterSprite != null)
		{
			_SetQuad(CenterSprite, innerRect, multiplyU: true, multiplyV: true);
		}
		if (RightSprite != null)
		{
			Rect r5 = Rect.FromEdges(innerRect.Right, innerRect.Top, outerRect.Right, innerRect.Bottom);
			_SetQuad(RightSprite, r5, multiplyU: false, multiplyV: true);
		}
		if (BottomLeftSprite != null)
		{
			Rect r6 = Rect.FromEdges(outerRect.Left, innerRect.Bottom, innerRect.Left, outerRect.Bottom);
			_SetQuad(BottomLeftSprite, r6);
		}
		if (BottomSprite != null)
		{
			Rect r7 = Rect.FromEdges(innerRect.Left, innerRect.Bottom, innerRect.Right, outerRect.Bottom);
			_SetQuad(BottomSprite, r7, multiplyU: true);
		}
		if (BottomRightSprite != null)
		{
			Rect r8 = Rect.FromEdges(innerRect.Right, innerRect.Bottom, outerRect.Right, outerRect.Bottom);
			_SetQuad(BottomRightSprite, r8);
		}
		void _SetQuad(ISprite sprite, Rect rect2, bool multiplyU = false, bool multiplyV = false)
		{
			Rect uvRect = sprite.UVRect;
			if (multiplyU && !EdgeCenterUPerWidth.Equals(0f))
			{
				uvRect.Width *= rect.Width * EdgeCenterUPerWidth;
			}
			if (multiplyV && !EdgeCenterVPerHeight.Equals(0f))
			{
				uvRect.Height *= rect.Height * EdgeCenterVPerHeight;
			}
			RotRect rr = rect2.RotateAround(in center, rot);
			Quad quad = new Quad(rr, sprite.VertexColor * colorFactor, uvRect);
			list[quadStartIndex++] = quad;
		}
	}
}
