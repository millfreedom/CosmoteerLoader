using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated ring.
/// </summary>
internal class PlanetRingGeneratorLayer : PlanetTextureGeneratorLayer
{
	private readonly float _tilt;

	private readonly float _angle;

	/// <summary>
	/// Gets the rules for this PlanetRingGeneratorLayer.
	/// </summary>
	public new PlanetRingGeneratorLayerRules Rules => (PlanetRingGeneratorLayerRules)base.Rules;

	/// <summary>
	/// Creates a new PlanetRingGeneratorLayer.
	/// </summary>
	public PlanetRingGeneratorLayer(PlanetRingGeneratorLayerRules rules, IntVector2 resolution, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
		: base(rules, resolution, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode)
	{
		if (!cancellationToken.IsCancellationRequested)
		{
			FastRand rand = new FastRand(seed);
			_tilt = rand.Angle(rules.Tilt);
			_angle = rand.Angle(rules.Angle);
		}
	}

	/// <summary>
	/// Draws the background portions of this planet layer into the specified rectangle using the current transform.
	/// This will get called before all layers' Draw() methods, and will get called in reverse order.
	/// </summary>
	public override void DrawBack(RotRect rect, Time time, float planetSpin, Color colorScale)
	{
		SetMaterial(time, planetSpin);
		RotRect rr = RotRect.CenteredOn(rect.Center, rect.Size * Rules.Scale, rect.Rotation + _angle);
		rr.Bottom -= rr.Height / 2f;
		App.Graphics.Draw<Quad>(new Quad(rr, colorScale, new Rect(0f, 0f, 1f, 0.5f)));
	}

	/// <summary>
	/// Draws this planet layer into the specified rectangle using the current transform.
	/// </summary>
	public override void Draw(RotRect rect, Time time, float planetSpin, Color colorScale)
	{
		SetMaterial(time, planetSpin);
		RotRect rr = RotRect.CenteredOn(rect.Center, rect.Size * Rules.Scale, rect.Rotation + _angle);
		rr.Top += rr.Height / 2f;
		App.Graphics.Draw<Quad>(new Quad(rr, colorScale, new Rect(0f, 0.5f, 1f, 0.5f)));
	}

	/// <summary>
	/// Called before this layer is rendered to set its material.
	/// </summary>
	protected override void SetMaterial(Time time, float planetSpin)
	{
		Mathx.SinCos(_tilt, out var sinTilt, out var cosTilt);
		base.SetMaterial(time, planetSpin);
		App.Graphics.SetFloat(ShaderConstantIDs.RingWidth, Rules.RingThickness);
		App.Graphics.SetFloat(ShaderConstantIDs.SinTilt, sinTilt);
		App.Graphics.SetFloat(ShaderConstantIDs.CosTilt, cosTilt);
		App.Graphics.SetFloat(ShaderConstantIDs.ShadowSphereRadius, Rules.ShadowSphereRadius / Rules.Scale);
		App.Graphics.SetFloat(ShaderConstantIDs.ShadowLightRadius, Rules.Penumbra / Rules.Scale);
	}
}
