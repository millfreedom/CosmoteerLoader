using System;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Colliders;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

internal class PartHitArgs : EventArgs
{
	public ID<DamageType>? DamageType { get; init; }

	public int Damage { get; init; }

	public BaseCollider? HitCollider { get; init; }

	public IntRect? HitArea { get; init; }
}
