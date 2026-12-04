using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

internal class QuadEffect : BaseQuadEffect<QuadEffect.Quad>
{
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct QuadVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector3 WorldLocation;

		[VertexField(Semantic.Position, 1)]
		public Vector2 WorldCenter;

		[VertexField(Semantic.Color, 0)]
		public Color Color;

		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;

		[VertexField(Semantic.TextureCoordinate, 1)]
		public float RoofOpacity;

		[VertexField(Semantic.TextureCoordinate, 2)]
		public float RandomTimeOffset;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(QuadVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct Quad
	{
		public QuadVert V1;

		public QuadVert V2;

		public QuadVert V3;

		public QuadVert V4;
	}

	private Time _randomTimeOffset;

	public new QuadEffectRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<QuadEffectRules>(base.Rules);
		}
	}

	public QuadEffect(QuadEffectRules rules, MediaEffectParams parameters)
		: base((BaseQuadEffectRules)rules, parameters)
	{
	}

	protected override void SetValuesOnOneShot()
	{
		base.SetValuesOnOneShot();
		_randomTimeOffset = App.Rand.Time(Rules.RandomTimeOffset);
	}

	protected override void SetValuesOnContinuous(Time playingSince)
	{
		base.SetValuesOnContinuous(playingSince);
		_randomTimeOffset = App.Rand.Time(Rules.RandomTimeOffset);
	}

	protected override void GenerateQuadVertexData(ref Quad quad, SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		RotRect quadRect = GetRect();
		quadRect.GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		quad.V1.WorldLocation = new Vector3(in corner1, Rules.Z);
		quad.V2.WorldLocation = new Vector3(in corner2, Rules.Z);
		quad.V3.WorldLocation = new Vector3(in corner3, Rules.Z);
		quad.V4.WorldLocation = new Vector3(in corner4, Rules.Z);
		quad.V1.WorldCenter = quadRect.Center;
		quad.V2.WorldCenter = quadRect.Center;
		quad.V3.WorldCenter = quadRect.Center;
		quad.V4.WorldCenter = quadRect.Center;
		Color color = Rules.Sprite.VertexColor * Parameters.Color;
		float time = root.Clock.Time;
		float fadeT = ((time > _fadingOutSince.Value) ? Mathx.InverseLerp(_fadingOutSince.Value + Rules.FadeOutTime, _fadingOutSince.Value, time) : Mathx.InverseLerp(_playingSince.Value, _playingSince.Value + Rules.FadeInTime, time));
		color.A *= fadeT;
		quad.V1.Color = color;
		quad.V2.Color = color;
		quad.V3.Color = color;
		quad.V4.Color = color;
		Rect uvRect = Rules.Sprite.UVRect;
		quad.V1.TextureUV = uvRect.TopLeftCorner;
		quad.V2.TextureUV = uvRect.TopRightCorner;
		quad.V3.TextureUV = uvRect.BottomLeftCorner;
		quad.V4.TextureUV = uvRect.BottomRightCorner;
		quad.V1.RoofOpacity = Parameters.RoofOpacity;
		quad.V2.RoofOpacity = Parameters.RoofOpacity;
		quad.V3.RoofOpacity = Parameters.RoofOpacity;
		quad.V4.RoofOpacity = Parameters.RoofOpacity;
		float randomTimeOffset = _randomTimeOffset;
		quad.V1.RandomTimeOffset = randomTimeOffset;
		quad.V2.RandomTimeOffset = randomTimeOffset;
		quad.V3.RandomTimeOffset = randomTimeOffset;
		quad.V4.RandomTimeOffset = randomTimeOffset;
	}

	private float GetCurrentScale()
	{
		if (Rules.IntensityScaleFactor == 0f)
		{
			return 1f;
		}
		return Mathx.Pow(Parameters.Intensity, Rules.IntensityScaleExponent) * Rules.IntensityScaleFactor;
	}

	private RotRect GetRect()
	{
		Vector2 size = Rules.Sprite.Size * GetCurrentScale();
		return RotRect.CenteredOn(Node.WorldLocation, in size, Node.Rotation);
	}

	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		return GetRect().BoundingRect;
	}
}
