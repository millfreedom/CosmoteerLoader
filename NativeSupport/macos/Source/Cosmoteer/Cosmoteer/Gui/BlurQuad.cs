using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores the vertex information needed to render a UI blur.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(BlurVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct BlurQuad
{
	/// <summary>
	/// Stores a position and two texture coordinates needed to render a UI blur.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct BlurVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector3 Location;

		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;

		[VertexField(Semantic.TextureCoordinate, 1)]
		public Vector2 MaskUV;
	}

	public BlurVert V1;

	public BlurVert V2;

	public BlurVert V3;

	public BlurVert V4;

	/// <summary>
	/// Initializes a new BlurQuad.
	/// </summary>
	public BlurQuad(Rect rect, Rect uvRect, Rect maskUVRect)
	{
		V1.Location = rect.TopLeftCorner;
		V1.TextureUV = uvRect.TopLeftCorner;
		V1.MaskUV = maskUVRect.TopLeftCorner;
		V2.Location = rect.TopRightCorner;
		V2.TextureUV = uvRect.TopRightCorner;
		V2.MaskUV = maskUVRect.TopRightCorner;
		V3.Location = rect.BottomLeftCorner;
		V3.TextureUV = uvRect.BottomLeftCorner;
		V3.MaskUV = maskUVRect.BottomLeftCorner;
		V4.Location = rect.BottomRightCorner;
		V4.TextureUV = uvRect.BottomRightCorner;
		V4.MaskUV = maskUVRect.BottomRightCorner;
	}
}
