using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A part sub-component that acts as a proxy to an emitter component in another part.
/// </summary>
internal class EmitterProxy : ChainablePartComponent, IEmitter, IPartComponentTrigger, IComponentTriggerProvider
{
	private readonly ProxyHandler<IEmitter> _proxy;

	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new EmitterProxy component.
	/// </summary>
	public EmitterProxy(EmitterProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IEmitter>(rules.ProxyRules, OnProxyConnected, OnProxyDisconnected);
	}

	/// <summary>
	/// Returns whether this emitter has the resources it needs to shoot.
	/// </summary>
	public bool HasResources(bool useAnticipated, IDictionary<IResourceStorage, int>? usedResources = null)
	{
		return _proxy.ProxiedComponent?.HasResources(useAnticipated, usedResources) ?? false;
	}

	/// <summary>
	/// Returns the standard maximum effective range of the emitted armament, which may not be the current range.
	/// </summary>
	public float GetStandardRange()
	{
		return _proxy.ProxiedComponent?.GetStandardRange() ?? 0f;
	}

	/// <summary>
	/// Returns the standard ideal effective range of the emitted armament given the specified radius of its target,
	/// which may not be the current range.
	/// </summary>
	public float GetStandardIdealRange(float targetRadius)
	{
		return _proxy.ProxiedComponent?.GetStandardIdealRange(targetRadius) ?? 0f;
	}

	/// <summary>
	/// Returns the current maximum effective range of the emitted armament.
	/// </summary>
	public float GetCurrentRange()
	{
		return _proxy.ProxiedComponent?.GetCurrentRange() ?? 0f;
	}

	/// <summary>
	/// Returns the currently active stretch range, or null if no stretch is active.
	/// </summary>
	public float? GetStretchRange()
	{
		return _proxy.ProxiedComponent?.GetStretchRange();
	}

	/// <summary>
	/// Returns the current ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public float GetCurrentIdealRange(float targetRadius)
	{
		return _proxy.ProxiedComponent?.GetCurrentIdealRange(targetRadius) ?? 0f;
	}

	/// <summary>
	/// Returns the radius of the emitted object, or null if it has no size or is unknown.
	/// </summary>
	public float? GetEmittedRadius()
	{
		return _proxy.ProxiedComponent?.GetEmittedRadius();
	}

	/// <summary>
	/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.EmitterProxy.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
	/// </summary>
	public bool AimLocationLeadsTarget()
	{
		return _proxy.ProxiedComponent?.AimLocationLeadsTarget() ?? false;
	}

	/// <summary>
	/// Returns the ship-relative location at which the shot will be spawned.
	/// </summary>
	public Vector2 GetLocalSpawnLoc()
	{
		return _proxy.ProxiedComponent?.GetLocalSpawnLoc() ?? ShipLocation;
	}

	/// <summary>
	/// Returns the ship-relative rotation at which the shot will be spawned.
	/// </summary>
	public Direction GetLocalSpawnDir()
	{
		return _proxy.ProxiedComponent?.GetLocalSpawnDir() ?? ShipDirection;
	}

	/// <summary>
	/// Returns the world-relative location at which the shot will be spawned.
	/// </summary>
	public Vector2 GetWorldSpawnLoc()
	{
		return _proxy.ProxiedComponent?.GetWorldSpawnLoc() ?? DetWorldLocation;
	}

	/// <summary>
	/// Returns the world-relative rotation at which the shot will be spawned.
	/// </summary>
	public Direction GetWorldSpawnDir()
	{
		return _proxy.ProxiedComponent?.GetWorldSpawnDir() ?? DetWorldDirection;
	}

	/// <summary>
	/// Returns the effective delay between when the emitter is triggered and the shot is actually spawned.
	/// </summary>
	public Time GetFireDelay()
	{
		return _proxy.ProxiedComponent?.GetFireDelay() ?? Time.Zero;
	}

	/// <summary>
	/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
	/// </summary>
	/// <returns>True if the weapon can hit the target, otherwise false.</returns>
	public bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc)
	{
		if (_proxy.ProxiedComponent != null)
		{
			return _proxy.ProxiedComponent.TryGetAimLocation(target, considerDelay, out aimLoc);
		}
		aimLoc = default;
		return false;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_proxy.OnAddedToPart(Part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_proxy.OnRemovedFromPart(Part);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		_proxy.OnPartAttached(Part);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		_proxy.OnPartDetaching(Part);
	}

	private void OnProxyConnected(IEmitter emitter)
	{
		emitter.Triggered += OnEmitterTriggered;
	}

	private void OnProxyDisconnected(IEmitter emitter)
	{
		emitter.Triggered -= OnEmitterTriggered;
	}

	private void OnEmitterTriggered(object? sender, TriggerEventArgs e)
	{
		Triggered?.Invoke(sender, e);
	}
}
