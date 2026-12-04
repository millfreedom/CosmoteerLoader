using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Contains methods and properties that must be implemented by weapon emitters.
/// </summary>
internal interface IEmitter : IPartComponentTrigger, IComponentTriggerProvider
{
	/// <summary>
	/// Returns whether this emitter has the resources it needs to shoot.
	/// </summary>
	bool HasResources(bool useAnticipated, IDictionary<IResourceStorage, int>? usedResources = null);

	/// <summary>
	/// Returns the standard maximum effective range of the emitted armament, which may not be the current range.
	/// </summary>
	float GetStandardRange();

	/// <summary>
	/// Returns the standard ideal effective range of the emitted armament given the specified radius of its target,
	/// which may not be the current range.
	/// </summary>
	float GetStandardIdealRange(float targetRadius);

	/// <summary>
	/// Returns the current maximum effective range of the emitted armament.
	/// </summary>
	float GetCurrentRange();

	/// <summary>
	/// Returns the currently active stretch range, or null if no stretch is active.
	/// </summary>
	float? GetStretchRange();

	/// <summary>
	/// Returns the current ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	float GetCurrentIdealRange(float targetRadius);

	/// <summary>
	/// Returns the radius of the emitted object, or null if it has no size or is unknown.
	/// </summary>
	float? GetEmittedRadius();

	/// <summary>
	/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.IEmitter.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
	/// </summary>
	bool AimLocationLeadsTarget();

	/// <summary>
	/// Returns the ship-relative location at which the shot will be spawned.
	/// </summary>
	Vector2 GetLocalSpawnLoc();

	/// <summary>
	/// Returns the ship-relative rotation at which the shot will be spawned.
	/// </summary>
	Direction GetLocalSpawnDir();

	/// <summary>
	/// Returns the world-relative location at which the shot will be spawned.
	/// </summary>
	Vector2 GetWorldSpawnLoc();

	/// <summary>
	/// Returns the world-relative rotation at which the shot will be spawned.
	/// </summary>
	Direction GetWorldSpawnDir();

	/// <summary>
	/// Returns the effective delay between when the emitter is triggered and the shot is actually spawned.
	/// </summary>
	Time GetFireDelay();

	/// <summary>
	/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
	/// </summary>
	/// <returns>True if the weapon can hit the target, otherwise false.</returns>
	bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc);
}
