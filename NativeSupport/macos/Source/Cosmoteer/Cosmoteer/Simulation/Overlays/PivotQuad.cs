using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// A quad whose vertex data contains a pivot point.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(PivotVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
public struct PivotQuad
{
	public PivotVert V1;

	public PivotVert V2;

	public PivotVert V3;

	public PivotVert V4;

	/// <summary>
	/// Initializes a new PivotQuad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="pivot">The point around which the quad should pivot.</param>
	/// <param name="color">Color of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public PivotQuad(Rect rect, Vector2 pivot, Color color, Rect uvRect)
	{
		V1.Location = new Vector3(rect.Left, rect.Top, 0f);
		V1.Pivot = pivot;
		V1.Color = color;
		V1.TextureUV = new Vector2(uvRect.Left, uvRect.Top);
		V2.Location = new Vector3(rect.Right, rect.Top, 0f);
		V2.Pivot = pivot;
		V2.Color = color;
		V2.TextureUV = new Vector2(uvRect.Right, uvRect.Top);
		V3.Location = new Vector3(rect.Left, rect.Bottom, 0f);
		V3.Pivot = pivot;
		V3.Color = color;
		V3.TextureUV = new Vector2(uvRect.Left, uvRect.Bottom);
		V4.Location = new Vector3(rect.Right, rect.Bottom, 0f);
		V4.Pivot = pivot;
		V4.Color = color;
		V4.TextureUV = new Vector2(uvRect.Right, uvRect.Bottom);
	}

	public void UpdateFromRectAndPivot(Rect rect, Vector2 pivot)
	{
		V1.Location = new Vector3(rect.Left, rect.Top, 0f);
		V1.Pivot = pivot;
		V2.Location = new Vector3(rect.Right, rect.Top, 0f);
		V2.Pivot = pivot;
		V3.Location = new Vector3(rect.Left, rect.Bottom, 0f);
		V3.Pivot = pivot;
		V4.Location = new Vector3(rect.Right, rect.Bottom, 0f);
		V4.Pivot = pivot;
	}

	public void SetColor(Color color)
	{
		V1.Color = color;
		V2.Color = color;
		V3.Color = color;
		V4.Color = color;
	}
}
