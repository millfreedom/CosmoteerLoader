using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Particles.Renderers;

/// <summary>
/// Contains graphics arrays containing standard particle quad geometry.
/// </summary>
public class StandardParticleGeometry : IDisposable
{
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct CenterVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector2 Center;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct ScaleVert
	{
		[VertexField(Semantic.Position, 1)]
		public Vector2 Scale;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct RotVert
	{
		[VertexField(Semantic.Position, 2)]
		public float Rotation;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct ColorVert
	{
		[VertexField(Semantic.Color, 0)]
		public Color Color;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct UvVert
	{
		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct OffsetVert
	{
		[VertexField(Semantic.Position, 3)]
		public Vector2 Offset;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(CenterVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct CenterQuad
	{
		public CenterVert V1;

		public CenterVert V2;

		public CenterVert V3;

		public CenterVert V4;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(ScaleVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct ScaleQuad
	{
		public ScaleVert V1;

		public ScaleVert V2;

		public ScaleVert V3;

		public ScaleVert V4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ScaleQuad(Vector2 scale)
		{
			V1.Scale = scale;
			V2.Scale = scale;
			V3.Scale = scale;
			V4.Scale = scale;
		}
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(RotVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct RotQuad
	{
		public RotVert V1;

		public RotVert V2;

		public RotVert V3;

		public RotVert V4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public RotQuad(float rot)
		{
			V1.Rotation = rot;
			V2.Rotation = rot;
			V3.Rotation = rot;
			V4.Rotation = rot;
		}
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(ColorVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct ColorQuad
	{
		public ColorVert V1;

		public ColorVert V2;

		public ColorVert V3;

		public ColorVert V4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public ColorQuad(Color color)
		{
			V1.Color = color;
			V2.Color = color;
			V3.Color = color;
			V4.Color = color;
		}
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(UvVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct UvQuad
	{
		public UvVert V1 = default;

		public UvVert V2 = default;

		public UvVert V3 = default;

		public UvVert V4 = default;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public UvQuad(Rect uvRect)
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

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(OffsetVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct OffsetQuad
	{
		public OffsetVert V1;

		public OffsetVert V2;

		public OffsetVert V3;

		public OffsetVert V4;

		public OffsetQuad(Vector2 v1Offset, Vector2 v2Offset, Vector2 v3Offset, Vector2 v4offset)
		{
			V1.Offset = v1Offset;
			V2.Offset = v2Offset;
			V3.Offset = v3Offset;
			V4.Offset = v4offset;
		}
	}

	public GraphicsArray<CenterQuad>? CenterQuads;

	public GraphicsArray<ScaleQuad>? ScaleQuads;

	public GraphicsArray<RotQuad>? RotQuads;

	public GraphicsArray<ColorQuad>? ColorQuads;

	public GraphicsArray<UvQuad>? UvQuads;

	public GraphicsArray<OffsetQuad>? OffsetQuads;

	/// <summary>
	/// Releases the unmanaged resources allocated by this object.
	/// </summary>
	public virtual void Dispose()
	{
		CenterQuads?.Dispose();
		ScaleQuads?.Dispose();
		RotQuads?.Dispose();
		ColorQuads?.Dispose();
		UvQuads?.Dispose();
		OffsetQuads?.Dispose();
	}
}
