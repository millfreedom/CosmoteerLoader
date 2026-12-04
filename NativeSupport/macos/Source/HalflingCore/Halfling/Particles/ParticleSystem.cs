using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Particles;

/// <summary>
/// Manages a system of particles.
/// </summary>
public class ParticleSystem : IParticleEmitterTarget, IDisposable
{
	[ThreadStatic]
	private static FastRand? s_threadRand;

	private readonly GraphicsManager _gfx;

	private readonly ParticleSystemState _state;

	private object? _geometry;

	private IParticleRenderer? _renderer;

	private bool _needUpdateGeometry;

	private Rect? _cachedBoundingRect;

	private bool _needUpdateBoundingRect;

	private Lock? _boundingRectLock;

	private bool _suppressCachedStateInvalidation;

	private float _accumulatedParticles;

	private ParticleSystemDef p_def;

	/// <summary>
	/// Gets or sets the ParticleSystemDef that defines the behavior of this particle system.
	/// </summary>
	public ParticleSystemDef Def
	{
		get
		{
			return p_def;
		}
		[MemberNotNull("p_def")]
		set
		{
			p_def = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets whether particles should be emitted when calling Update().
	/// Setting this to false will not prevent already-emitted particles from being updated or rendered.
	/// </summary>
	public bool EnableEmission { get; set; } = true;

	/// <summary>
	/// Gets or sets the factor by which the number of emitted particles will be scaled.
	/// This effects both over-time emissions and (if the useEmissionScale parameter is true), one-shot emissions.
	/// </summary>
	public float EmissionScale { get; set; } = 1f;

	/// <summary>
	/// Gets the number of particles currently living.
	/// </summary>
	public int ParticleCount => _state.ParticleCount;

	/// <summary>
	/// Invoked when the bounding rect is invalidated and needs to be retrieved again.
	/// This will be called at most once following every call to GetBoundingRect().
	/// </summary>
	public event EventHandler<EventArgs>? BoundingRectInvalidated;

	/// <summary>
	/// Creates a new ParticleSystem.
	/// </summary>
	/// <param name="gfx">The GraphicsManager that renders this ParticleSystem.</param>
	/// <param name="def">The ParticleSystemDef that defines the behavior of this particle system.</param>
	public ParticleSystem(GraphicsManager gfx, ParticleSystemDef def)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (def == null)
		{
			throw new ArgumentNullException("def");
		}
		_gfx = gfx;
		Def = def;
		_state = new ParticleSystemState(def.InitCapacity);
		_state.ParticlesAllocated += OnParticlesAllocated;
		_state.ParticlesDeleted += OnParticlesDeleted;
	}

	/// <summary>
	/// Releases all of the memory that has been allocated for particles.
	/// </summary>
	public void Dispose()
	{
		_state.Dispose();
		(_geometry as IDisposable)?.Dispose();
	}

	/// <summary>
	/// Adds and initializes a number of particles according to the current ParticleSystemDef.EmitPerOneShot.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="preInitializers">If not null, any additional initialization that should be run on the added particles *before* this system's own initializers.</param>
	/// <param name="postInitializers">If not null, any additional initialization that should be run on the added particles *after* this system's own initializers.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(Time dt, List<IParticleDataUpdater>? preInitializers = null, List<IParticleDataUpdater>? postInitializers = null, bool useEmissionScale = true)
	{
		EmitOneShot(Def.EmitPerOneShot, dt, preInitializers, postInitializers, useEmissionScale);
	}

	/// <summary>
	/// Adds and initializes the specified number of particles into this particle system.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="preInitializers">If not null, any additional initialization that should be run on the added particles *before* this system's own initializers.</param>
	/// <param name="postInitializers">If not null, any additional initialization that should be run on the added particles *after* this system's own initializers.</param>
	/// <param name="useEmissionScale">If true, the number of emitted particles will be scaled by the EmissionScale property.</param>
	public void EmitOneShot(int count, Time dt, List<IParticleDataUpdater>? preInitializers = null, List<IParticleDataUpdater>? postInitializers = null, bool useEmissionScale = true)
	{
		if (useEmissionScale)
		{
			count = (int)((float)count * EmissionScale);
		}
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (count == 0)
		{
			return;
		}
		int startIndex = _state.ParticleCount;
		_state.AllocParticles(count);
		_state.DeleteMode = Def.DeleteMode;
		using ParticleDeltaTime pdt = new ParticleDeltaTime(dt);
		if (preInitializers != null)
		{
			for (int i = 0; i < preInitializers.Count; i++)
			{
				IParticleDataUpdater init = preInitializers[i];
				if (Def.EnableMultithreading && init.AllowMultithreading)
				{
					using TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)> data = TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>.Alloc((this, init, pdt));
					FastParallel.For(startIndex, startIndex + count, (int j, int k, object? obj) =>
					{
						var (particleSystem, particleDataUpdater, dt2) = ((TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>)obj).Value;
						particleDataUpdater.UpdateParticles(particleSystem._state, in dt2, j, k - j, GetRand());
					}, data.Value, copyStackData: false, null, "EmitOneShot");
				}
				else
				{
					init.UpdateParticles(_state, in pdt, startIndex, count, GetRand());
				}
			}
		}
		for (int i2 = 0; i2 < Def.Initializers.Count; i2++)
		{
			IParticleDataUpdater init2 = Def.Initializers[i2];
			if (Def.EnableMultithreading && init2.AllowMultithreading)
			{
				using TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)> data2 = TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>.Alloc((this, init2, pdt));
				FastParallel.For(startIndex, startIndex + count, (int j, int k, object? obj) =>
				{
					var (particleSystem, particleDataUpdater, dt2) = ((TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>)obj).Value;
					particleDataUpdater.UpdateParticles(particleSystem._state, in dt2, j, k - j, GetRand());
				}, data2.Value, copyStackData: false, null, "EmitOneShot");
			}
			else
			{
				init2.UpdateParticles(_state, in pdt, startIndex, count, GetRand());
			}
		}
		if (postInitializers != null)
		{
			for (int i3 = 0; i3 < postInitializers.Count; i3++)
			{
				IParticleDataUpdater init3 = postInitializers[i3];
				if (Def.EnableMultithreading && init3.AllowMultithreading)
				{
					using (TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>.Alloc((this, init3, pdt)))
					{
						FastParallel.For(startIndex, startIndex + count, (int j, int k, object? obj) =>
						{
							var (particleSystem, particleDataUpdater, dt2) = ((TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>)obj).Value;
							particleDataUpdater.UpdateParticles(particleSystem._state, in dt2, j, k - j, GetRand());
						}, null, copyStackData: false, null, "EmitOneShot");
					}
				}
				else
				{
					init3.UpdateParticles(_state, in pdt, startIndex, count, GetRand());
				}
			}
		}
		switch (Def.FpsCompensation)
		{
		case FpsCompensationMode.None:
			UpdateRange(startIndex, count, in pdt, initializing: true);
			break;
		case FpsCompensationMode.Uniform:
		{
			DataStack.TryGetValue<ParticleEmitter.EmissionRateInfo>(out var rateInfo);
			float partialParticle = rateInfo?.PartialAccumulatedParticle ?? 0f;
			using (ParticleDeltaTime pdt3 = new ParticleDeltaTime(count))
			{
				for (int i5 = 0; i5 < count; i5++)
				{
					float t2 = ((float)i5 + partialParticle) / (float)count * Def.FpsCompensationStrength;
					pdt3[i5] = (float)dt * t2;
				}
				UpdateRange(startIndex, count, in pdt3, initializing: false);
			}
			break;
		}
		case FpsCompensationMode.Random:
		{
			Rand rand = GetRand();
			using (ParticleDeltaTime pdt2 = new ParticleDeltaTime(count))
			{
				for (int i4 = 0; i4 < count; i4++)
				{
					float t = rand.Single() * Def.FpsCompensationStrength;
					pdt2[i4] = (float)dt * t;
				}
				UpdateRange(startIndex, count, in pdt2, initializing: false);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		InvalidateCachedState();
	}

	/// <summary>
	/// Updates all of the particles in this particle system while emitting additional particles over time.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="deallocUnusedData">
	/// If true, particle data that hasn't been used since the last call to Update() with this parameter true will be deallocated.
	/// This is typically only useful in development scenarios when the particle definition is being modified on-the-fly.
	/// </param>
	public void Update(Time dt, bool deallocUnusedData = false)
	{
		using ParticleDeltaTime pdt = new ParticleDeltaTime(dt);
		UpdateRange(0, _state.ParticleCount, in pdt, initializing: false);
		if (EnableEmission)
		{
			_accumulatedParticles += (float)dt * Def.EmitPerSecond * EmissionScale;
			int countToEmit = (int)Mathx.Ceiling(_accumulatedParticles);
			if (countToEmit > 0)
			{
				_accumulatedParticles -= countToEmit;
				_suppressCachedStateInvalidation = true;
				EmitOneShot(countToEmit, dt, null, null, useEmissionScale: false);
				_suppressCachedStateInvalidation = false;
			}
		}
		if (deallocUnusedData)
		{
			_state.DeallocUnused();
		}
	}

	/// <summary>
	/// Immediately refreshes the render geometry if necessary.
	/// This is generally called automatically by Draw(), but it may be desirable to
	/// refresh the geometry earlier for performance reasons.
	/// </summary>
	public void RefreshGeometry()
	{
		if (Def.Renderer != _renderer)
		{
			_renderer = Def.Renderer;
			(_geometry as IDisposable)?.Dispose();
			_geometry = _renderer?.CreateGeometry(_gfx, _state.ParticleCount);
			_needUpdateGeometry = true;
		}
		if (!_needUpdateGeometry)
		{
			return;
		}
		if (_renderer != null)
		{
			_renderer.PreUpdateGeometry(_gfx, _state, _geometry);
			if (Def.EnableMultithreading && _renderer.AllowMultithreading)
			{
				FastParallel.For(0, _state.ParticleCount, (int i, int j, object? data) =>
				{
					ParticleSystem particleSystem = (ParticleSystem)data;
					particleSystem._renderer.UpdateGeometry(particleSystem._gfx, particleSystem._state, particleSystem._geometry, i, j - i);
				}, this, copyStackData: false, null, "RefreshGeometry");
			}
			else
			{
				_renderer.UpdateGeometry(_gfx, _state, _geometry, 0, _state.ParticleCount);
			}
		}
		_needUpdateGeometry = false;
	}

	/// <summary>
	/// Draws this particle system to the current render target, viewport, and transform.
	/// </summary>
	public void Draw()
	{
		RefreshGeometry();
		if (_renderer != null)
		{
			_gfx.SetToMaterial(Def.Material);
			_renderer.DrawGeometry(_gfx, _state, _geometry, _state.ParticleCount);
		}
	}

	/// <summary>
	/// Returns the rectangle bounding all of the particles in this ParticleSystem, or null if there are no particles.
	/// </summary>
	public Rect? GetBoundingRect()
	{
		if (!_needUpdateBoundingRect)
		{
			return _cachedBoundingRect;
		}
		if (_state.ParticleCount == 0)
		{
			_cachedBoundingRect = null;
		}
		else if (Def.Renderer != null)
		{
			if (Def.EnableMultithreading && Def.Renderer.AllowMultithreading)
			{
				if (_boundingRectLock == null)
				{
					_boundingRectLock = new Lock();
				}
				FastParallel.For(0, _state.ParticleCount, (int i, int j, object? data) =>
				{
					ParticleSystem particleSystem = (ParticleSystem)data;
					Rect r = particleSystem.Def.Renderer.CalculateBoundingRect(particleSystem._state, i, j - i);
					using (particleSystem._boundingRectLock.EnterScope())
					{
						if (!particleSystem._cachedBoundingRect.HasValue)
						{
							particleSystem._cachedBoundingRect = r;
						}
						else
						{
							particleSystem._cachedBoundingRect = Rect.BoundRects(particleSystem._cachedBoundingRect.Value, in r);
						}
					}
				}, this, copyStackData: false, null, "GetBoundingRect");
			}
			else
			{
				_cachedBoundingRect = Def.Renderer.CalculateBoundingRect(_state, 0, _state.ParticleCount);
			}
		}
		_needUpdateBoundingRect = false;
		return _cachedBoundingRect;
	}

	/// <summary>
	/// Removes all particles from this ParticleSystem.
	/// </summary>
	public void Clear()
	{
		if (_state.ParticleCount > 0)
		{
			_state.DeleteParticles(0, _state.ParticleCount);
			InvalidateCachedState();
		}
	}

	/// <summary>
	/// Returns a random number generator that is safe to be used by the calling thread.
	/// </summary>
	Rand IParticleEmitterTarget.GetCurrentThreadRand()
	{
		return GetRand();
	}

	/// <summary>
	/// Updates the specified range of particles. Does not emit any particles.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	private void UpdateRange(int startIndex, int count, in ParticleDeltaTime dt, bool initializing)
	{
		if (startIndex < 0)
		{
			throw new ArgumentOutOfRangeException("startIndex");
		}
		if (count < 0 || startIndex + count > _state.ParticleCount)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (count == 0)
		{
			return;
		}
		_state.DeleteMode = Def.DeleteMode;
		for (int i = 0; i < Def.Updaters.Count; i++)
		{
			IParticleDataUpdater up = Def.Updaters[i];
			if (initializing && !up.UpdateAfterInit)
			{
				continue;
			}
			int oldCount = _state.ParticleCount;
			if (count > 32 && Def.EnableMultithreading && Def.Updaters[i].AllowMultithreading)
			{
				using (TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>.Alloc((this, up, dt)))
				{
					FastParallel.For(startIndex, startIndex + count, (int j, int k, object? data) =>
					{
						var (particleSystem, particleDataUpdater, dt2) = ((TempWrapper<(ParticleSystem, IParticleDataUpdater, ParticleDeltaTime)>)data).Value;
						particleDataUpdater.UpdateParticles(particleSystem._state, in dt2, j, k - j, GetRand());
					}, null, copyStackData: false, null, "UpdateRange");
				}
			}
			else
			{
				up.UpdateParticles(_state, in dt, startIndex, count, GetRand());
			}
			count -= oldCount - _state.ParticleCount;
		}
		InvalidateCachedState();
	}

	/// <summary>
	/// Invalidates the cached state do to particle data changes.
	/// </summary>
	private void InvalidateCachedState()
	{
		if (!_suppressCachedStateInvalidation)
		{
			_needUpdateGeometry = true;
			if (!_needUpdateBoundingRect)
			{
				_needUpdateBoundingRect = true;
				BoundingRectInvalidated?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Called when a number of particles have been allocated.
	/// </summary>
	private void OnParticlesAllocated(ParticleSystemState state, int count)
	{
		if (_renderer == Def.Renderer)
		{
			_renderer?.AllocateGeometry(_geometry, count);
		}
		InvalidateCachedState();
	}

	/// <summary>
	/// Called when a range of particles have been deleted.
	/// </summary>
	private void OnParticlesDeleted(ParticleSystemState state, int startIndex, int count)
	{
		if (_renderer == Def.Renderer)
		{
			_renderer?.DeleteGeometry(_geometry, startIndex, count, state.DeleteMode);
		}
		InvalidateCachedState();
	}

	/// <summary>
	/// Returns a random number generator that can be safely used by the calling thread.
	/// </summary>
	private static Rand GetRand()
	{
		return s_threadRand ?? (s_threadRand = new FastRand());
	}
}
