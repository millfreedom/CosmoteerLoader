using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated halo.
/// </summary>
internal class PlanetHaloGeneratorLayer : PlanetTextureGeneratorLayer
{
	/// <summary>
	/// Gets the rules for this PlanetHaloGeneratorLayer.
	/// </summary>
	public new PlanetHaloGeneratorLayerRules Rules => (PlanetHaloGeneratorLayerRules)base.Rules;

	/// <summary>
	/// Creates a new PlanetHaloGeneratorLayer.
	/// </summary>
	public PlanetHaloGeneratorLayer(PlanetHaloGeneratorLayerRules rules, IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
		: base(rules, new IntVector2(planetPixelSize.X, 128), seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode)
	{
		if (!cancellationToken.IsCancellationRequested)
		{
			_tex.VMode = TextureUVMode.Wrap;
			_tex.SampleMode = TextureSampleMode.Linear;
		}
	}

	/// <summary>
	/// Called before this layer is rendered to set its material.
	/// </summary>
	protected override void SetMaterial(Time time, float planetSpin)
	{
		base.SetMaterial(time, planetSpin);
		App.Graphics.SetFloat(ShaderConstantIDs.HaloOuterWidth, Rules.OuterThickness / Rules.Scale);
		App.Graphics.SetFloat(ShaderConstantIDs.HaloInnerWidth, Rules.InnerThickness / Rules.Scale);
		App.Graphics.SetFloat(ShaderConstantIDs.HaloAnimateSpeed, Rules.AnimateSpeed);
	}
}
