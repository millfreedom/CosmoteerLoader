using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores infrequently-changing quad information for crew sprites.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(CrewVertStatic), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct CrewQuadStatic
{
	public CrewVertStatic V1;

	public CrewVertStatic V2;

	public CrewVertStatic V3;

	public CrewVertStatic V4;

	/// <summary>
	/// Initializes a new CrewQuadStatic from the specified information.
	/// </summary>
	public CrewQuadStatic(Rect rect, Color shirtColor, Color skinColor, Color hairColor, Rect animUVs, Vector2 animOffsetPerFrame, float animInterval, float animStartTime, int animFrames, int framesPerRow, bool animClamp)
	{
		IntVector2 animFrames2 = new IntVector2(animFrames, framesPerRow);
		V1.VertexOffset = rect.TopLeftCorner;
		V1.Tangent = new Vector4(1f, 0f, 1f, 1f);
		V1.ShirtColor = shirtColor;
		V1.SkinColor = skinColor;
		V1.HairColor = hairColor;
		V1.AnimTextureUV = animUVs.TopLeftCorner;
		V1.AnimOffsetPerFrame = animOffsetPerFrame;
		V1.AnimInterval = animInterval;
		V1.AnimStartTime = animStartTime;
		V1.AnimFrames = animFrames2;
		V1.AnimClamp = (animClamp ? 1 : 0);
		V2.VertexOffset = rect.TopRightCorner;
		V2.Tangent = new Vector4(1f, 0f, 1f, 1f);
		V2.ShirtColor = shirtColor;
		V2.SkinColor = skinColor;
		V2.HairColor = hairColor;
		V2.AnimTextureUV = animUVs.TopRightCorner;
		V2.AnimOffsetPerFrame = animOffsetPerFrame;
		V2.AnimInterval = animInterval;
		V2.AnimStartTime = animStartTime;
		V2.AnimFrames = animFrames2;
		V2.AnimClamp = (animClamp ? 1 : 0);
		V3.VertexOffset = rect.BottomLeftCorner;
		V3.Tangent = new Vector4(1f, 0f, 1f, 1f);
		V3.ShirtColor = shirtColor;
		V3.SkinColor = skinColor;
		V3.HairColor = hairColor;
		V3.AnimTextureUV = animUVs.BottomLeftCorner;
		V3.AnimOffsetPerFrame = animOffsetPerFrame;
		V3.AnimInterval = animInterval;
		V3.AnimStartTime = animStartTime;
		V3.AnimFrames = animFrames2;
		V3.AnimClamp = (animClamp ? 1 : 0);
		V4.VertexOffset = rect.BottomRightCorner;
		V4.Tangent = new Vector4(1f, 0f, 1f, 1f);
		V4.ShirtColor = shirtColor;
		V4.SkinColor = skinColor;
		V4.HairColor = hairColor;
		V4.AnimTextureUV = animUVs.BottomRightCorner;
		V4.AnimOffsetPerFrame = animOffsetPerFrame;
		V4.AnimInterval = animInterval;
		V4.AnimStartTime = animStartTime;
		V4.AnimFrames = animFrames2;
		V4.AnimClamp = (animClamp ? 1 : 0);
	}

	/// <summary>
	/// Initializes a new CrewQuadStatic from the specified information.
	/// </summary>
	public CrewQuadStatic(AtlasSprite sprite)
		: this(Rect.CenteredOn(sprite.Offset, sprite.Size), Color.Green, Color.Red, Color.Blue, sprite.UVRect, sprite.UVOffsetPerFrame, sprite.AnimationInterval, 0f, sprite.FrameCount, sprite.FramesPerRow, sprite.ClampAnimation)
	{
		AtlasSprite.RotateQuadUVsAndTangents(ref this, sprite.MirrorU, sprite.MirrorV, sprite.UVRotation);
	}
}
