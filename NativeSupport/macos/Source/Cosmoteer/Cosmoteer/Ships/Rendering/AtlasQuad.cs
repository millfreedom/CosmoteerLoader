using System.Runtime.InteropServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// A renderable quadrangle composed of four AtlasVert structs.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(AtlasVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct AtlasQuad
{
	public AtlasVert V1;

	public AtlasVert V2;

	public AtlasVert V3;

	public AtlasVert V4;

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, Vector2 rotAroundOffset, float z, Vector4 tangent, Color color, Rect animUVs, Vector2 animOffsetPerFrame, float animInterval, float animStartTime, int animFrames, int framesPerRow, bool animClamp, float rotSpeed)
	{
		Vector3 center = new Vector3(rect.Center, z);
		Vector3 rotAround = center + (Vector3)rotAroundOffset;
		IntVector2 animFrames2 = new IntVector2(animFrames, framesPerRow);
		V1.Location = rect.TopLeftCorner;
		V1.Tangent = tangent;
		V1.Center = center;
		V1.RotateAround = rotAround;
		V1.Color = color;
		V1.SpriteUV = new Vector2(0f, 0f);
		V1.AnimTextureUV = animUVs.TopLeftCorner;
		V1.AnimOffsetPerFrame = animOffsetPerFrame;
		V1.AnimInterval = animInterval;
		V1.AnimStartTime = animStartTime;
		V1.AnimFrames = animFrames2;
		V1.AnimClamp = (animClamp ? 1 : 0);
		V1.RotSpeed = rotSpeed;
		V2.Location = rect.TopRightCorner;
		V2.Tangent = tangent;
		V2.Center = center;
		V2.RotateAround = rotAround;
		V2.Color = color;
		V2.SpriteUV = new Vector2(1f, 0f);
		V2.AnimTextureUV = animUVs.TopRightCorner;
		V2.AnimOffsetPerFrame = animOffsetPerFrame;
		V2.AnimInterval = animInterval;
		V2.AnimStartTime = animStartTime;
		V2.AnimFrames = animFrames2;
		V2.AnimClamp = (animClamp ? 1 : 0);
		V2.RotSpeed = rotSpeed;
		V3.Location = rect.BottomLeftCorner;
		V3.Tangent = tangent;
		V3.Center = center;
		V3.RotateAround = rotAround;
		V3.Color = color;
		V3.SpriteUV = new Vector2(0f, 1f);
		V3.AnimTextureUV = animUVs.BottomLeftCorner;
		V3.AnimOffsetPerFrame = animOffsetPerFrame;
		V3.AnimInterval = animInterval;
		V3.AnimStartTime = animStartTime;
		V3.AnimFrames = animFrames2;
		V3.AnimClamp = (animClamp ? 1 : 0);
		V3.RotSpeed = rotSpeed;
		V4.Location = rect.BottomRightCorner;
		V4.Tangent = tangent;
		V4.Center = center;
		V4.RotateAround = rotAround;
		V4.Color = color;
		V4.SpriteUV = new Vector2(1f, 1f);
		V4.AnimTextureUV = animUVs.BottomRightCorner;
		V4.AnimOffsetPerFrame = animOffsetPerFrame;
		V4.AnimInterval = animInterval;
		V4.AnimStartTime = animStartTime;
		V4.AnimFrames = animFrames2;
		V4.AnimClamp = (animClamp ? 1 : 0);
		V4.RotSpeed = rotSpeed;
	}

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, Vector2 rotAroundOffset, float z, float rot, Color color, Rect animUVs, Vector2 animOffsetPerFrame, float animInterval, float animStartTime, int animFrames, int framesPerRow, bool animClamp, float rotSpeed)
		: this(rect, rotAroundOffset, z, new Vector4(Vector2.FromAngle(rot), 1f, 1f), color, animUVs, animOffsetPerFrame, animInterval, animStartTime, animFrames, framesPerRow, animClamp, rotSpeed)
	{
		RotateAround(rect.Center, rot);
	}

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, float animStartTime, float animSpeedFactor, AtlasSprite sprite, float shipScale, int extraUVRotation = 0, bool flipU = false)
		: this(rect, -sprite.Offset, sprite.Z * shipScale, new Vector4(1f, 0f, 1f, 1f), sprite.VertexColor, sprite.UVRect, sprite.UVOffsetPerFrame, (!animSpeedFactor.Equals(0f)) ? (sprite.AnimationInterval / animSpeedFactor) : float.PositiveInfinity, animStartTime, sprite.FrameCount, sprite.FramesPerRow, sprite.ClampAnimation, sprite.RotSpeed)
	{
		AtlasSprite.RotateQuadUVsAndTangents(ref this, sprite.MirrorU != flipU, sprite.MirrorV, sprite.UVRotation + extraUVRotation);
	}

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, Color color, float animStartTime, float animSpeedFactor, AtlasSprite sprite, float shipScale, int extraUVRotation = 0, bool flipU = false)
		: this(rect, -sprite.Offset, sprite.Z * shipScale, new Vector4(1f, 0f, 1f, 1f), sprite.VertexColor * color, sprite.UVRect, sprite.UVOffsetPerFrame, (!animSpeedFactor.Equals(0f)) ? (sprite.AnimationInterval / animSpeedFactor) : float.PositiveInfinity, animStartTime, sprite.FrameCount, sprite.FramesPerRow, sprite.ClampAnimation, sprite.RotSpeed)
	{
		AtlasSprite.RotateQuadUVsAndTangents(ref this, sprite.MirrorU != flipU, sprite.MirrorV, sprite.UVRotation + extraUVRotation);
	}

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, float rot, float animStartTime, float animSpeedFactor, AtlasSprite sprite, float shipScale, int extraUVRotation = 0, bool flipU = false)
		: this(rect, animStartTime, animSpeedFactor, sprite, shipScale, extraUVRotation, flipU)
	{
		RotateAround(rect.Center, rot);
	}

	/// <summary>
	/// Initializes a new AtlasQuad from the specified information.
	/// </summary>
	public AtlasQuad(Rect rect, Color color, float rot, float animStartTime, float animSpeedFactor, AtlasSprite sprite, float shipScale, int extraUVRotation = 0, bool flipU = false)
		: this(rect, color, animStartTime, animSpeedFactor, sprite, shipScale, extraUVRotation, flipU)
	{
		RotateAround(rect.Center, rot);
	}

	/// <summary>
	/// Rotates the current position of this AtlasQuad by the specified radians around the specified point.
	/// </summary>
	public void RotateAround(Vector2 point, float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		V1.Location.XY = V1.Location.XY.RotateAround(in point, cosRot, sinRot);
		V1.Center.XY = V1.Center.XY.RotateAround(in point, cosRot, sinRot);
		V1.RotateAround.XY = V1.RotateAround.XY.RotateAround(in point, cosRot, sinRot);
		V1.Tangent.XY = V1.Tangent.XY.RotateAroundOrigin(cosRot, sinRot);
		V2.Location.XY = V2.Location.XY.RotateAround(in point, cosRot, sinRot);
		V2.Center = V1.Center;
		V2.RotateAround = V1.RotateAround;
		V2.Tangent = V1.Tangent;
		V3.Location.XY = V3.Location.XY.RotateAround(in point, cosRot, sinRot);
		V3.Center = V1.Center;
		V3.RotateAround = V1.RotateAround;
		V3.Tangent = V1.Tangent;
		V4.Location.XY = V4.Location.XY.RotateAround(in point, cosRot, sinRot);
		V4.Center = V1.Center;
		V4.RotateAround = V1.RotateAround;
		V4.Tangent = V1.Tangent;
	}

	/// <summary>
	/// Multiplies the vertex color of each vertex by the specified color.
	/// </summary>
	public void MultiplyColor(Color c)
	{
		V1.Color *= c;
		V2.Color *= c;
		V3.Color *= c;
		V4.Color *= c;
	}
}
