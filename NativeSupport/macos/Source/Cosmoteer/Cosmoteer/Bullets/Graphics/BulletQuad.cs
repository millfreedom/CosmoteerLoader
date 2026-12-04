using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// A renderable quadrangle composed of four BulletVert structs.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(BulletVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct BulletQuad
{
	public BulletVert V1;

	public BulletVert V2;

	public BulletVert V3;

	public BulletVert V4;

	/// <summary>
	/// Sets the color of each vertex to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetColor(Color color)
	{
		V1.Color = color;
		V2.Color = color;
		V3.Color = color;
		V4.Color = color;
	}

	/// <summary>
	/// Sets both texture UV coordinate sets to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetUVs(Rect uvRect)
	{
		float uvRectLeft = uvRect.Left;
		float uvRectTop = uvRect.Top;
		float uvRectRight = uvRect.Right;
		float uvRectBottom = uvRect.Bottom;
		V1.TextureUV.X = uvRectLeft;
		V1.TextureUV.Y = uvRectTop;
		V2.TextureUV.X = uvRectRight;
		V2.TextureUV.Y = uvRectTop;
		V3.TextureUV.X = uvRectLeft;
		V3.TextureUV.Y = uvRectBottom;
		V4.TextureUV.X = uvRectRight;
		V4.TextureUV.Y = uvRectBottom;
	}
}
