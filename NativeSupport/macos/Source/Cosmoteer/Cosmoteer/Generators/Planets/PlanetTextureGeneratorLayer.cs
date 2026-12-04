using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated texture.
/// </summary>
internal class PlanetTextureGeneratorLayer : PlanetLayer
{
	protected Texture? _tex;

	protected Texture? _normals;

	protected readonly Material? _mat;

	/// <summary>
	/// Gets the rules for this PlanetTextureGeneratorLayer.
	/// </summary>
	public new PlanetTextureGeneratorLayerRules Rules => (PlanetTextureGeneratorLayerRules)base.Rules;

	/// <summary>
	/// Creates a new PlanetTextureGeneratorLayer.
	/// </summary>
	public PlanetTextureGeneratorLayer(PlanetTextureGeneratorLayerRules rules, IntVector2 textureSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
		: base(rules, seed)
	{
		IntVector2 texSize = ((rules.Generator.Layers.Count > 0) ? textureSize : IntVector2.One);
		_tex = rules.Generator.Generate(texSize, seed, cancellationToken, multiThreaded, 1, CompressionFormat.None, PerformanceMode.Immutable, heightmaps);
		if (cancellationToken.IsCancellationRequested)
		{
			return;
		}
		_tex.UMode = TextureUVMode.Wrap;
		IntVector2 normalsSize = ((rules.NormalsGenerator.Layers.Count > 0) ? textureSize : IntVector2.One);
		_normals = rules.NormalsGenerator.Generate(normalsSize, seed, cancellationToken, multiThreaded, 1, CompressionFormat.None, PerformanceMode.Immutable, heightmaps);
		if (!cancellationToken.IsCancellationRequested)
		{
			_normals.UMode = TextureUVMode.Wrap;
			if (overrideSampleMode.HasValue)
			{
				_tex.SampleMode = overrideSampleMode.Value;
				_normals.SampleMode = overrideSampleMode.Value;
			}
			_mat = new Material(rules.Material);
			_mat.Texture = _tex;
			Material mat = _mat;
			if (mat.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (mat.ShaderConstants = new ShaderConstantCollection());
			}
			_mat.ShaderConstants.Add(ShaderConstantIDs.NormalsTexture, ShaderConstantType.Texture, _normals);
		}
	}

	/// <summary>
	/// Disposes any unmanaged resources allocated by this planet layer.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		_tex?.Dispose();
		_tex = null;
		_normals?.Dispose();
		_normals = null;
	}

	/// <summary>
	/// Called before this layer is rendered to set its material.
	/// </summary>
	protected override void SetMaterial(Time time, float planetSpin)
	{
		base.SetMaterial(time, planetSpin);
		App.Graphics.SetToMaterial(_mat);
	}
}
