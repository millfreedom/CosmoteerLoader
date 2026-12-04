using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// The base class for planet layer instances.
/// </summary>
internal abstract class PlanetLayer : IDisposable
{
	private readonly float _layerSpin;

	/// <summary>
	/// Gets the rules for this planet layer.
	/// </summary>
	public PlanetLayerRules Rules { get; }

	/// <summary>
	/// Initializes a new PlanetLayer.
	/// </summary>
	protected PlanetLayer(PlanetLayerRules rules, uint seed)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		FastRand rand = new FastRand(seed ^ rules.LayerParamsSeed);
		_layerSpin = rand.Single(rules.LayerSpin) * (float)(rand.Boolean() ? 1 : (-1));
	}

	/// <summary>
	/// Disposes any unmanaged resources allocated by this planet layer.
	/// </summary>
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Draws the background portions of this planet layer into the specified rectangle using the current transform.
	/// This will get called before all layers' Draw() methods, and will get called in reverse order.
	/// </summary>
	public virtual void DrawBack(RotRect rect, Time time, float planetSpin, Color colorScale)
	{
	}

	/// <summary>
	/// Draws this planet layer into the specified rectangle using the current transform.
	/// </summary>
	public virtual void Draw(RotRect rect, Time time, float planetSpin, Color colorScale)
	{
		SetMaterial(time, planetSpin);
		RotRect rr = RotRect.CenteredOn(rect.Center, rect.Size * Rules.Scale, rect.Rotation);
		App.Graphics.Draw<Quad>(new Quad(rr, colorScale));
		UnsetMaterial();
	}

	/// <summary>
	/// Called before this layer is rendered to set its material.
	/// </summary>
	protected virtual void SetMaterial(Time time, float planetSpin)
	{
		App.Graphics.SetFloat(ShaderConstantIDs.Spin, planetSpin + _layerSpin);
		App.Graphics.SetFloat(ShaderConstantIDs.DiffuseDarkness, Rules.InvertDarkness ? (0f - Rules.DiffuseDarkness) : Rules.DiffuseDarkness);
		App.Graphics.SetFloat(ShaderConstantIDs.DiffuseDarknessExponent, Rules.DarknessExponent);
		App.Graphics.SetFloat(ShaderConstantIDs.SpecularStrength, Rules.SpecularStrength);
		App.Graphics.SetFloat(ShaderConstantIDs.SpecularShine, Rules.SpecularShine);
	}

	/// <summary>
	/// Called after this layer is rendered to revert any material changes as needed.
	/// </summary>
	protected virtual void UnsetMaterial()
	{
	}
}
