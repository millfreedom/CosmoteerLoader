using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Generators.Textures;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Timing;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// An instance of a generated planet.
/// </summary>
internal class Planet : IDisposable
{
	private readonly List<PlanetLayer> _layers = new List<PlanetLayer>();

	private readonly float _spin;

	/// <summary>
	/// Creates a new Planet using the specified planet style.
	/// </summary>
	public Planet(PlanetStyleRules style, IntVector2 planetPixelSize, uint seed, CancellationToken cancellationToken = default(CancellationToken), bool multiThreaded = true, TextureSampleMode? overrideSampleMode = null, float spinFactor = 1f)
	{
		if (style == null)
		{
			throw new ArgumentNullException("style");
		}
		if (GameApp.IsNoPlanetsMode)
		{
			return;
		}
		if (GameApp.IsSingleThreadedPlanetsMode)
		{
			multiThreaded = false;
		}
		Dictionary<string, Fast2DArray<float>?> heightmaps = new Dictionary<string, Fast2DArray<float>>();
		PlanetLayer?[] layers = new PlanetLayer[style.Layers.Count];
		if (multiThreaded)
		{
			ParallelOptions po = new ParallelOptions
			{
				CancellationToken = cancellationToken
			};
			Parallel.For(0, style.HeightMaps.Count, po, _CreateHeightmap);
			if (cancellationToken.IsCancellationRequested)
			{
				return;
			}
			Parallel.For(0, style.Layers.Count, po, _CreateLayer);
		}
		else
		{
			for (int i = 0; i < style.HeightMaps.Count; i++)
			{
				_CreateHeightmap(i);
				if (cancellationToken.IsCancellationRequested)
				{
					return;
				}
			}
			for (int j = 0; j < style.Layers.Count; j++)
			{
				_CreateLayer(j);
				if (cancellationToken.IsCancellationRequested)
				{
					layers.ForEach((PlanetLayer planetLayer) =>
					{
						planetLayer?.Dispose();
					});
					return;
				}
			}
		}
		if (cancellationToken.IsCancellationRequested)
		{
			layers.ForEach((PlanetLayer planetLayer) =>
			{
				planetLayer?.Dispose();
			});
			return;
		}
		PlanetLayer[] array = layers;
		foreach (PlanetLayer layer in array)
		{
			if (layer != null)
			{
				_layers.Add(layer);
			}
		}
		FastRand rand = new FastRand(seed);
		_spin = rand.Single(style.Spin) * (float)(rand.Boolean() ? 1 : (-1)) * spinFactor;
		void _CreateHeightmap(int index)
		{
			HeightMapGenerator gen = style.HeightMaps[index];
			if (gen != null && gen.Enabled)
			{
				IntVector2 size = planetPixelSize;
				size.X *= 2;
				lock (heightmaps)
				{
					heightmaps[gen.Name] = gen.Generate(size, seed, cancellationToken, multiThreaded);
				}
			}
		}
		void _CreateLayer(int num2)
		{
			PlanetLayerRules layerRules = style.Layers[num2];
			if (layerRules != null && layerRules.Enabled)
			{
				layers[num2] = layerRules.CreatePlanetLayer(planetPixelSize, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
			}
		}
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this Planet.
	/// </summary>
	public void Dispose()
	{
		foreach (PlanetLayer layer in _layers)
		{
			layer.Dispose();
		}
		_layers.Clear();
	}

	/// <summary>
	/// Draws this planet into the specified rectangle using the current transform.
	/// </summary>
	public void Draw(RotRect rr, Vector3 lightNormal, Time time, Color? colorScale = null)
	{
		lightNormal = new Vector3(lightNormal.XY.RotateAroundOrigin(0f - (float)rr.Rotation), lightNormal.Z);
		App.Graphics.SetVector3(ShaderConstantIDs.LightNormal, lightNormal);
		App.Graphics.SetFloat(ShaderConstantIDs.PlanetTime, time);
		for (int i = _layers.Count - 1; i >= 0; i--)
		{
			_layers[i].DrawBack(rr, time, _spin, colorScale ?? Color.White);
		}
		for (int j = 0; j < _layers.Count; j++)
		{
			_layers[j].Draw(rr, time, _spin, colorScale ?? Color.White);
		}
	}
}
