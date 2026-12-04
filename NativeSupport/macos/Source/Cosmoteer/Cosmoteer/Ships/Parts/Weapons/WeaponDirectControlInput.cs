using System.Collections.Generic;
using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores the input state for weapons that are under the player's direct control.
/// </summary>
internal struct WeaponDirectControlInput
{
	/// <summary>
	/// The ship-relative location at which the weapons should aim.
	/// </summary>
	public Vector2 AimAtShipLoc;

	/// <summary>
	/// Bitwise flags indicating which weapon bindings should be fired.
	/// </summary>
	public int FireFlags;

	/// <summary>
	/// A collection containing the part locations of only those weapons that should be fired, or null to fire all weapons.
	/// </summary>
	public IReadOnlyCollection<IntVector2>? FireOnlyWeapons;

	/// <summary>
	/// The target towards which weapons should aim.
	/// </summary>
	public ITarget? AimAssistTarget;

	/// <summary>
	/// Initializes a new WeaponDirectControlInput.
	/// </summary>
	public WeaponDirectControlInput(Vector2 aimAtShipLoc, int fireFlags, IReadOnlyCollection<IntVector2>? fireOnlyWeapons, ITarget? aimAssistTarget)
	{
		AimAtShipLoc = aimAtShipLoc;
		FireFlags = fireFlags;
		FireOnlyWeapons = fireOnlyWeapons;
		AimAssistTarget = aimAssistTarget;
	}
}
