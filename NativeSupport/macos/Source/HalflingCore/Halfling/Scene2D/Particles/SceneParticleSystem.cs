using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Scene2D.Particles;

/// <summary>
/// Manages a system of particles with a scene.
/// Particles will be rendered relative to this component's node.
/// </summary>
public class SceneParticleSystem : SceneComponent, IParticleEmitterTarget, IDisposable
{
	private readonly ParticleSystem _ps;

	/// <summary>
	/// Gets or sets the ParticleSystemDef that defines the behavior of this particle system.
	/// </summary>
	public ParticleSystemDef Def
	{
		get
		{
			return _ps.Def;
		}
		set
		{
			_ps.Def = value;
		}
	}

	/// <summary>
	/// Gets the number of particles currently living.
	/// </summary>
	public int ParticleCount => _ps.ParticleCount;

	/// <summary>
	/// Gets or sets the ordered bucket in which the particles are updated.
	/// </summary>
	public new int UpdateBucket
	{
		get
		{
			return base.UpdateBucket;
		}
		set
		{
			base.UpdateBucket = value;
		}
	}

	/// <summary>
	/// Gets or sets the ordered bucket in which the particles are rendered.
	/// </summary>
	public new int RenderBucket
	{
		get
		{
			return base.RenderBucket;
		}
		set
		{
			base.RenderBucket = value;
		}
	}

	/// <summary>
	/// Gets or sets whether the particles will be rendered in world space instead of local space.
	/// </summary>
	public bool RenderInWorldSpace
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			SetNeedsReBound();
			if (Node != null)
			{
				if (value)
				{
					Node.WorldTransformChanged -= OnWorldTransformChanged;
				}
				else
				{
					Node.WorldTransformChanged += OnWorldTransformChanged;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether particles should be emitted when this component is updated.
	/// Setting this to false will not prevent already-emitted particles from being updated or rendered.
	/// </summary>
	public bool EnableEmission
	{
		get
		{
			return _ps.EnableEmission;
		}
		set
		{
			if (value != _ps.EnableEmission)
			{
				_ps.EnableEmission = value;
				RefreshEnabled();
			}
		}
	}

	/// <summary>
	/// Gets or sets the factor by which the number of emitted particles will be scaled.
	/// This effects both over-time emissions and (if the useEmissionScale parameter is true), one-shot emissions.
	/// </summary>
	public float EmissionScale
	{
		get
		{
			return _ps.EmissionScale;
		}
		set
		{
			_ps.EmissionScale = value;
		}
	}

	/// <summary>
	/// If true, particle data that hasn't been used since the last update will be deallocated.
	/// This is typically only useful in development scenarios when the particle definition is being modified on-the-fly.
	/// </summary>
	public bool DeallocUnusedData { get; set; }

	/// <summary>
	/// Gets or sets whether particle graphics geometry will be updated in Update() instead of in Draw().
	/// When refreshed in Draw(), the geometry will be refreshed only when this particle system is within view.
	/// When refreshed in Update(), the geometry will be refreshed immediately after updating regardless of
	/// whether this particle system is within view.
	/// </summary>
	public bool RefreshGeometryInUpdate { get; set; }

	/// <summary>
	/// Gets or sets whether the particles should be updated in real-time as opposed to game time.
	/// </summary>
	public bool UpdateInRealTime { get; set; }

	/// <summary>
	/// Creates a new SceneParticleSystem.
	/// </summary>
	/// <param name="gfx">The GraphicsManager that renders this ParticleSystem.</param>
	/// <param name="def">The ParticleSystemDef that defines the behavior of this particle system.</param>
	public SceneParticleSystem(GraphicsManager gfx, ParticleSystemDef def)
	{
		if (def == null)
		{
			throw new ArgumentNullException("def");
		}
		_ps = new ParticleSystem(gfx, def);
		_ps.BoundingRectInvalidated += OnBoundingRectInvalidated;
		UpdatingEnabled = EnableEmission;
		RenderingEnabled = false;
	}

	/// <summary>
	/// Releases all of the memory that has been allocated for particles.
	/// </summary>
	public void Dispose()
	{
		_ps.Dispose();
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
		_ps.EmitOneShot(Def.EmitPerOneShot, dt, preInitializers, postInitializers, useEmissionScale);
		RefreshEnabled();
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
		_ps.EmitOneShot(count, dt, preInitializers, postInitializers, useEmissionScale);
		RefreshEnabled();
	}

	/// <summary>
	/// Removes all particles from this particle system.
	/// </summary>
	public void Clear()
	{
		_ps.Clear();
		RefreshEnabled();
	}

	/// <summary>
	/// Returns a random number generator that is safe to be used by the calling thread.
	/// </summary>
	Rand IParticleEmitterTarget.GetCurrentThreadRand()
	{
		return ((IParticleEmitterTarget)_ps).GetCurrentThreadRand();
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		using (DataStack.PushStackFrame(Node))
		{
			_ps.Update(UpdateInRealTime ? App.Clock.DeltaTime : root.Clock.DeltaTime, DeallocUnusedData);
		}
		if (RefreshGeometryInUpdate)
		{
			_ps.RefreshGeometry();
		}
		RefreshEnabled();
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (RenderInWorldSpace)
		{
			_ps.Draw();
			return;
		}
		using (App.Graphics.PushTransformMultiply(Node.WorldTransform))
		{
			_ps.Draw();
		}
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Rect? r = _ps.GetBoundingRect();
		if (RenderInWorldSpace)
		{
			return r;
		}
		if (!r.HasValue)
		{
			return null;
		}
		return Node.WorldTransform.TransformRect(r.Value);
	}

	/// <summary>
	/// Called when the particle bounding rect has been invalidated and need to be re-validated.
	/// </summary>
	private void OnBoundingRectInvalidated(object? sender, EventArgs e)
	{
		SetNeedsReBoundThreadSafe();
	}

	/// <summary>
	/// Called when this SceneComponent has been attached to a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(SceneNode node)
	{
		if (!RenderInWorldSpace)
		{
			node.WorldTransformChanged += OnWorldTransformChanged;
			SetNeedsReBound();
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been detached from a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(SceneNode node)
	{
		if (!RenderInWorldSpace)
		{
			node.WorldTransformChanged -= OnWorldTransformChanged;
		}
	}

	/// <summary>
	/// Called when the attached node's world transform has changed.
	/// </summary>
	private void OnWorldTransformChanged(object? sender, EventArgs e)
	{
		SetNeedsReBound();
	}

	/// <summary>
	/// Refreshes whether rendering and updating are enabled.
	/// </summary>
	private void RefreshEnabled()
	{
		bool enableUpdating = EnableEmission || _ps.ParticleCount > 0;
		bool enableRendering = _ps.ParticleCount > 0;
		if (enableUpdating != UpdatingEnabled || enableRendering != RenderingEnabled)
		{
			ExecuteOnSceneThread(() =>
			{
				UpdatingEnabled = EnableEmission || _ps.ParticleCount > 0;
				RenderingEnabled = _ps.ParticleCount > 0;
			});
		}
	}

	/// <summary>
	/// When overriden, can be used to execute thread-unsafe action on the main scene thread.
	/// </summary>
	protected virtual void ExecuteOnSceneThread(Action action)
	{
		action();
	}
}
