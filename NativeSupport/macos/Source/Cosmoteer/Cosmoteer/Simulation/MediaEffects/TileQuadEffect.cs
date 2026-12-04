using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Displays a quad over a hit ship tile.
/// </summary>
internal class TileQuadEffect : BaseShipQuadEffect<ShipQuadPointStatic, ShipQuadPointDynamic>
{
	private float _lastIntensity;

	private Color _lastParamsColor;

	public new TileQuadEffectRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<TileQuadEffectRules>(base.Rules);
		}
	}

	/// <summary>
	/// Displays a quad over a hit ship tile.
	/// </summary>
	public TileQuadEffect(TileQuadEffectRules rules, MediaEffectParams parameters)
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
		Vector2 shipLocation = Parameters.ShipSourceLocation ?? throw new InvalidOperationException("TileQuadEffect used but no ShipSourceLocation was provided");
		return Rect.CenteredOn((Vector2)Ship.GetCellFromShipLoc(shipLocation) + new Vector2(0.5f), new Vector2(1f + Rules.Inflate * 2f));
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
