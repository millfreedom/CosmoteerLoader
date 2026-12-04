using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Galaxies;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// The base class for PvP mode rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class PvpModeRules
{
	[Serialize]
	[PortableHash]
	public GalaxyGenerator MapGenerator;

	[Serialize]
	[PortableHash]
	public HashSet<ID<ShipRules>> AllowedShipClasses;

	[Serialize]
	[PortableHash]
	public HashSet<ID<PartCategory>> RequiredPartCategories;

	[Serialize]
	[PortableHash]
	public Teams[] Teams;

	[Serialize]
	[PortableHash]
	public TimeLimit[] TimeLimits;

	[Serialize]
	[PortableHash]
	public PvpMapType[] AsteroidDensities;

	[Serialize]
	[PortableHash]
	public PvpMapType[] NebulasTypes;

	[Serialize]
	[PortableHash]
	public FleetDistance[] FleetDistances;

	[Serialize]
	[PortableHash]
	public PerimeterDistance[] PerimeterDistances;

	[Serialize]
	[PortableHash]
	public float PerimeterDamageFractionPerTick;

	[Serialize]
	[PortableHash]
	public float PerimeterDamageFractionPerTickPerDistance;

	[Serialize]
	[PortableHash]
	public float PerimeterDamageChancePerTick;

	[Serialize]
	[PortableHash]
	public float PerimeterCrewDamagePerTick;

	[Serialize]
	[PortableHash]
	public float PerimeterCrewDamagePerTickPerDistance;

	[Serialize]
	public MultiMediaEffectRules PerimeterDamageMediaEffects;

	[Serialize]
	public CircleRenderer PerimeterCircle;

	[Serialize]
	public float PerimeterCircleThicknessZoomExponent;

	[Serialize]
	public ISoundEffect GameEndSound;

	[Serialize]
	[PortableHash]
	public Vector2[][] SpawnPatterns;

	[Serialize]
	[PortableHash]
	public float DistBetweenShipsInPattern;

	[Serialize]
	[PortableHash]
	public float DistBetweenPlayersOnTeam;

	[Serialize]
	[PortableHash]
	public float ShipSaleRefund;

	[Serialize]
	[PortableHash]
	public float NebulaSizeFactor;

	[Serialize]
	public ISprite ForfeitIcon;

	[Serialize(Optional = true)]
	public OfficialRuleset[]? OfficialRulesets;

	/// <summary>
	/// Returns whether the specified ship design is legal for this game mode.
	/// </summary>
	public virtual bool IsShipDesignLegal(Ship ship)
	{
		if (!AllowedShipClasses.Contains(ship.Rules.ID))
		{
			return false;
		}
		if (!ship.BlueprintParts.HasPartsInCategories(RequiredPartCategories))
		{
			return false;
		}
		return ship.UpdateBlueprintValidity();
	}
}
