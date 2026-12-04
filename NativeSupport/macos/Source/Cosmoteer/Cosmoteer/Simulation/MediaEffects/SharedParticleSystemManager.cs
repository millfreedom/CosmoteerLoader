using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Particles;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Creates, caches, and destroys all of the shared particle systems.
/// </summary>
internal class SharedParticleSystemManager : SimComponent
{
	/// <summary>
	/// The dictionary key used to access a particle system.
	/// </summary>
	private readonly record struct SystemKey(ParticleSystemDef Def, ID<MediaEffectBucketsRules> Bucket, bool UseRealTime, bool CaptureBackBuffer);

	private readonly Dictionary<SystemKey, SimParticleSystem> _particleSystems = new Dictionary<SystemKey, SimParticleSystem>();

	/// <summary>
	/// Creates a new SharedParticleSystemManager.
	/// </summary>
	public SharedParticleSystemManager(SimRoot sim)
		: base(sim)
	{
		sim.Components.Add(this);
	}

	/// <summary>
	/// Returns a world-space SceneParticleSystem that uses the specified ParticleSystemDef.
	/// </summary>
	public SimParticleSystem Get(ParticleSystemDef def, ID<MediaEffectBucketsRules> bucket, bool useRealTime, bool captureBackBuffer)
	{
		if (def == null)
		{
			throw new ArgumentNullException("def");
		}
		SystemKey key = new SystemKey(def, bucket, useRealTime, captureBackBuffer);
		if (!_particleSystems.TryGetValue(key, out SimParticleSystem sps))
		{
			_particleSystems.Add(key, sps = CreateParticleSystem(def, bucket, useRealTime, captureBackBuffer));
		}
		return sps;
	}

	/// <summary>
	/// Creates a new shared particle system.
	/// </summary>
	private SimParticleSystem CreateParticleSystem(ParticleSystemDef def, ID<MediaEffectBucketsRules> bucket, bool useRealTime, bool captureBackBuffer)
	{
		SimParticleSystem sps = new SimParticleSystem(App.Graphics, def, captureBackBuffer);
		sps.RenderBucket = bucket.ToRenderBucket();
		sps.UpdateBucket = 15;
		sps.EnableEmission = false;
		sps.RenderInWorldSpace = true;
		sps.UpdateInRealTime = useRealTime;
		sps.Node = Node;
		return sps;
	}
}
