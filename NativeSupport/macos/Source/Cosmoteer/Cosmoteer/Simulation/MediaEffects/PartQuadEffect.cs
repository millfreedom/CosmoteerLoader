using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Displays a quad over a hit part.
/// </summary>
internal class PartQuadEffect : BaseShipQuadEffect<ShipQuadPointStatic, ShipQuadPointDynamic>
{
	/// <summary>
	/// Stores data for a single part quad effect vertex.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct PartQuadVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector3 WorldLocation;

		[VertexField(Semantic.Color, 0)]
		public Color Color;

		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;

		[VertexField(Semantic.TextureCoordinate, 1)]
		public Vector2 ShipLocation;

		[VertexField(Semantic.TextureCoordinate, 2)]
		public float Intensity;

		[VertexField(Semantic.TextureCoordinate, 3)]
		public float RoofOpacity;
	}

	/// <summary>
	/// Stores vertex data for a part quad.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(PartQuadVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct PartQuad
	{
		public PartQuadVert V1;

		public PartQuadVert V2;

		public PartQuadVert V3;

		public PartQuadVert V4;
	}

	private float _lastIntensity;

	private Color _lastParamsColor;

	/// <summary>
	/// Gets the PartQuadEffectRules for this PartQuadEffect.
	/// </summary>
	public new PartQuadEffectRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartQuadEffectRules>(base.Rules);
		}
	}

	/// <summary>
	/// Displays a quad over a hit part.
	/// </summary>
	public PartQuadEffect(PartQuadEffectRules rules, MediaEffectParams parameters)
		: base((BaseQuadEffectRules)rules, parameters)
	{
	}

	protected override void GeneratePrimitives(out ShipQuadPointStatic p1, out ShipQuadPointDynamic p2)
	{
		Rect rect = GetRect();
		Rect uvRect = Rules.Sprite.UVRect;
		p1 = new ShipQuadPointStatic
		{
			Location = rect.Location,
			Size = rect.Size,
			UVLocation = uvRect.Location,
			UVSize = uvRect.Size
		};
		p2 = new ShipQuadPointDynamic
		{
			Color = CalculateColor(),
			Intensity = Parameters.Intensity
		};
		UpdateLastValues();
		_fadeValuesDirty = false;
	}

	protected override void FinaliseValues(float deltaTime)
	{
		bool colorChanged = !_lastParamsColor.Equals(Parameters.Color);
		bool intensityChanged = !_lastIntensity.Equals(_smoothedIntensity);
		if (colorChanged || intensityChanged || _fadeValuesDirty)
		{
			ShipQuadPointDynamic data = _effectHandle.Data2;
			data.Intensity = _smoothedIntensity;
			data.Color = CalculateColor();
			_effectHandle.Data2 = data;
			UpdateLastValues();
			_fadeValuesDirty = false;
		}
	}

	private Rect GetRect()
	{
		Part part = Parameters.HitPart;
		if (part == null)
		{
			throw new InvalidOperationException("PartQuadEffect used but no HitPart was provided");
		}
		return ((Rect)part.GetRect(Rules.RectType)).Inflate(Rules.Inflate);
	}

	private Color CalculateColor()
	{
		Color color = Rules.Sprite.VertexColor * Parameters.Color;
		color *= Color.Lerp(in Rules.ColorOverIntensity.Min, in Rules.ColorOverIntensity.Max, _smoothedIntensity);
		float time = RootNode.Clock.Time;
		float fadeT = GetFadeTValue(time);
		color *= Color.Lerp(in Rules.ColorOverFade.Min, in Rules.ColorOverFade.Max, fadeT);
		return color;
	}

	private void UpdateLastValues()
	{
		_lastParamsColor = Parameters.Color;
		_lastIntensity = _smoothedIntensity;
	}
}
