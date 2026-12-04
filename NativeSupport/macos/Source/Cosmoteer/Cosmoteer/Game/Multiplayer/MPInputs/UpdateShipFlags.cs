using System;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Provides configuration flags for an MPUpdateShipInput.
/// </summary>
[Flags]
internal enum UpdateShipFlags
{
	/// <summary>
	/// This is a build update.
	/// </summary>
	Build = 1,
	/// <summary>
	/// This is a repair update.
	/// </summary>
	Repair = 2,
	/// <summary>
	/// Any junk blocking the update should be destroyed.
	/// </summary>
	DestroyBlocking = 4,
	/// <summary>
	/// Clears the ship's record of destroyed parts.
	/// </summary>
	ClearDestroyed = 8,
	/// <summary>
	/// This is a manual crew update.
	/// </summary>
	ManualCrewUpdate = 0x10,
	/// <summary>
	/// This update should add or remove destroyed parts and doors when appropriate.
	/// </summary>
	UpdateDestroyed = 0x20,
	/// <summary>
	/// This update should be allowed even if the player has insufficient resources.
	/// </summary>
	AllowPartialConstruction = 0x40,
	/// <summary>
	/// The blueprint part metadata should be applied to the physical part metadata.
	/// </summary>
	ApplyBlueprintMetadata = 0x80,
	/// <summary>
	/// This update only affects blueprints.
	/// </summary>
	BlueprintsOnly = 0x100
}
