using System.Collections.Generic;
using System.Threading;
using Cosmoteer.Generators.Textures;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders animated waves by lerping between normal maps.
/// </summary>
internal class PlanetWavesGeneratorLayer : PlanetLayer
{
	protected Texture? _tex;

	protected readonly Texture?[]? _normals;

	/// <summary>
	/// Gets the rules for the PlanetWavesGeneratorLayer.
	/// </summary>
	public new PlanetWavesGeneratorLayerRules Rules => (PlanetWavesGeneratorLayerRules)base.Rules;

	/// <summary>
	/// Initializes a new PlanetWavesGeneratorLayer.
	/// </summary>
	public PlanetWavesGeneratorLayer(PlanetWavesGeneratorLayerRules rules, IntVector2 textureSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
		: base(rules, seed)
	{
		IntVector2 texSize = ((rules.Generator.Layers.Count > 0) ? textureSize : IntVector2.One);
		_tex = rules.Generator.Generate(texSize, seed, cancellationToken, multiThreaded, 1, CompressionFormat.None, PerformanceMode.Immutable, heightmaps);
		if (cancellationToken.IsCancellationRequested)
		{
			return;
		}
		_tex.UMode = TextureUVMode.Wrap;
		_normals = new Texture[rules.NormalsGenerators.Count];
		for (int i = 0; i < rules.NormalsGenerators.Count; i++)
		{
			TextureGenerator generator = rules.NormalsGenerators[i];
			IntVector2 normalsSize = ((generator.Layers.Count > 0) ? textureSize : IntVector2.One);
			ref Texture normals = ref _normals[i];
			normals = generator.Generate(normalsSize, seed, cancellationToken, multiThreaded, 1, CompressionFormat.None, PerformanceMode.Immutable, heightmaps);
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			normals.UMode = TextureUVMode.Wrap;
			if (overrideSampleMode.HasValue)
			{
				normals.SampleMode = overrideSampleMode.Value;
			}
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
		if (_normals != null)
		{
			for (int i = 0; i < _normals.Length; i++)
			{
				_normals[i]?.Dispose();
				_normals[i] = null;
			}
		}
	}

	/// <summary>
	/// Called before this layer is rendered to set its material.
	/// </summary>
	protected override void SetMaterial(Time time, float planetSpin)
	{
		base.SetMaterial(time, planetSpin);
		App.Graphics.SetToMaterial(Rules.Material);
		App.Graphics.Texture = _tex;
		float t = time / Rules.Interval;
		int i = (int)Mathx.Floor(t);
		int i2 = Mathx.Wrap(i, _normals.Length);
		int i3 = Mathx.Wrap(i + 1, _normals.Length);
		t -= (float)i;
		App.Graphics.SetTexture(ShaderConstantIDs.NormalsTexture, _normals[i2]);
		App.Graphics.SetTexture(ShaderConstantIDs.NormalsTexture2, _normals[i3]);
		App.Graphics.SetFloat(ShaderConstantIDs.WaveT1, Mathx.InverseLerp(1f, 0.5f, t));
		App.Graphics.SetFloat(ShaderConstantIDs.WaveT2, Mathx.InverseLerp(0f, 0.5f, t));
	}

	/// <summary>
	/// Called after this layer is rendered to revert any material changes as needed.
	/// </summary>
	protected override void UnsetMaterial()
	{
		base.UnsetMaterial();
		App.Graphics.SetTexture(ShaderConstantIDs.NormalsTexture, null);
		App.Graphics.SetTexture(ShaderConstantIDs.NormalsTexture2, null);
	}
}
