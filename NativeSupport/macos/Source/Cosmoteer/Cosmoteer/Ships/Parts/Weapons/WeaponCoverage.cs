using Cosmoteer.Game.Multiplayer;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal readonly record struct WeaponCoverage
{
	/// <summary>
	/// The rest position used when none has been customized: the center of the coverage arc.
	/// </summary>
	public const float DEFAULT_REST_POSITION = 0.5f;

	[Serialize(Optional = true)]
	[PortableHash]
	public readonly float? Range;

	[Serialize(Optional = true)]
	[PortableHash]
	public readonly Arc? Arc;

	/// <summary>
	/// Where within the coverage arc a turret rests when it has nothing to aim at,
	/// from 0 (the arc's near edge, which is the left edge from the turret's point of view) to 1 (the arc's far/right edge).
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public readonly float? RestPosition;

	/// <summary>
	/// Initializes a new WeaponCoverage.
	/// </summary>
	public WeaponCoverage(float? range, Arc? arc, float? restPosition = null)
	{
		Range = range;
		Arc = arc;
		RestPosition = restPosition;
	}

	/// <summary>
	/// Generates the integrity hash for this weapon coverage.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Range.HasValue.GetIntegrityHash(iHash);
		Range?.GetIntegrityHash(iHash);
		Arc.HasValue.GetIntegrityHash(iHash);
		Arc?.GetIntegrityHash(iHash);
		RestPosition.HasValue.GetIntegrityHash(iHash);
		RestPosition?.GetIntegrityHash(iHash);
	}
}
